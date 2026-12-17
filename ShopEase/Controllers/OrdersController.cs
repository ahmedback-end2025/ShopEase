using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopEase.Data;
using ShopEase.Helpers;
using ShopEase.Models;
using ShopEase.Services;
using ShopEase.ViewModels;

namespace ShopEase.Controllers;

public class OrdersController : Controller
{
    private readonly OrderService _orders;
    private readonly CartService _carts;
    private readonly CatalogService _catalog;
    private readonly ShopEaseDbContext _db;

    public OrdersController(OrderService orders, CartService carts, CatalogService catalog, ShopEaseDbContext db)
    {
        _orders = orders; _carts = carts; _catalog = catalog; _db = db;
    }

    /// <summary>"Place Order" on a product page: check stock → check login → go to checkout.</summary>
    [HttpPost]
    public async Task<IActionResult> BuyNow(int productId, int quantity = 1)
    {
        var product = await _catalog.GetProductAsync(productId);
        if (product is null) return NotFound();
        if (product.CheckStock() <= 0)                                          // outOfStockMessage
        {
            TempData["Error"] = $"“{product.Name}” is out of stock.";
            return RedirectToAction("Details", "Products", new { id = productId });
        }
        if (User.Identity?.IsAuthenticated != true)                              // loginRequired → loginOrRegister
        {
            PendingCart.Set(HttpContext.Session, productId, quantity);
            TempData["Info"] = "Log in or create an account to place your order.";
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Checkout", "Orders") });
        }
        if (!User.IsInRole("Customer"))
        {
            TempData["Error"] = "Admin accounts cannot shop. Log in with a customer account.";
            return RedirectToAction("Details", "Products", new { id = productId });
        }

        var result = await _carts.AddProductAsync(User.GetUserId(), productId, quantity);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction("Details", "Products", new { id = productId });
        }
        return RedirectToAction(nameof(Checkout));
    }

    // ---------------- checkout ----------------
    [HttpGet, Authorize(Roles = "Customer")]
    public async Task<IActionResult> Checkout()
    {
        var cart = await _carts.GetOrCreateCartAsync(User.GetUserId());
        if (cart.Items.Count == 0)
        {
            TempData["Info"] = "Your cart is empty. Add something first.";
            return RedirectToAction("Index", "Cart");
        }
        var customer = await _db.Customers.AsNoTracking().FirstAsync(c => c.UserID == User.GetUserId());
        var promo = await _carts.GetAppliedPromoAsync();
        return View(new CheckoutViewModel
        {
            Address = customer.ShippingAddress ?? "",
            PromoCode = promo?.Code,
            Cart = cart,
            Totals = _carts.BuildTotals(cart, promo)
        });
    }

    /// <summary>confirmOrder()</summary>
    [HttpPost, Authorize(Roles = "Customer")]
    public async Task<IActionResult> Checkout(CheckoutViewModel model)
    {
        if (model.PaymentMethod == PaymentMethod.Card)
        {
            if (string.IsNullOrWhiteSpace(model.CardHolder)) ModelState.AddModelError(nameof(model.CardHolder), "Enter the name on the card.");
            if (string.IsNullOrWhiteSpace(model.CardNumber)) ModelState.AddModelError(nameof(model.CardNumber), "Enter the card number.");
        }
        else if (model.PaymentMethod != PaymentMethod.CashOnDelivery)
            ModelState.AddModelError(nameof(model.PaymentMethod), "Choose a payment method.");

        if (ModelState.IsValid)
        {
            var result = await _orders.PlaceOrderAsync(User.GetUserId(), model.Address, model.PaymentMethod,
                                                       model.CardHolder, model.CardNumber, model.PromoCode);
            switch (result.Status)
            {
                case PlaceOrderStatus.Success:
                    return RedirectToAction(nameof(Confirmation), new { id = result.OrderId });
                case PlaceOrderStatus.StockUnavailable:
                    TempData["Error"] = result.Message;
                    return RedirectToAction("Index", "Cart");
                case PlaceOrderStatus.EmptyCart:
                    TempData["Info"] = result.Message;
                    return RedirectToAction("Index", "Cart");
                case PlaceOrderStatus.InvalidPromo:
                    ModelState.AddModelError(nameof(model.PromoCode), result.Message);
                    break;
                default:                                                         // payment declined / failed
                    ModelState.AddModelError("", result.Message);
                    break;
            }
        }

        var cart = await _carts.GetOrCreateCartAsync(User.GetUserId());
        var promo = await _carts.GetAppliedPromoAsync();
        model.Cart = cart;
        model.Totals = _carts.BuildTotals(cart, promo);
        return View(model);
    }

    /// <summary>enterPromoCode(code) on the checkout page (called with fetch).</summary>
    [HttpPost, Authorize(Roles = "Customer")]
    public async Task<IActionResult> ApplyPromo(string? code)
    {
        var (ok, message) = await _carts.ApplyCouponAsync(code);
        var cart = await _carts.GetOrCreateCartAsync(User.GetUserId());
        var totals = _carts.BuildTotals(cart, await _carts.GetAppliedPromoAsync());
        return Json(new
        {
            success = ok,
            message,
            subtotal = totals.Subtotal.Egp(),
            discount = totals.Discount.Egp(),
            hasDiscount = totals.Discount > 0,
            shipping = totals.Shipping.Egp(),
            total = totals.Total.Egp(),
            coupon = totals.PromoCode
        });
    }

    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Confirmation(int id)
    {
        var order = await _orders.GetOrderAsync(User.GetUserId(), id);
        return order is null ? NotFound() : View(order);
    }

    // ---------------- my account and orders / track / cancel / return ----------------
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Index() => View(await _orders.GetCustomerOrdersAsync(User.GetUserId()));

    /// <summary>Track Order</summary>
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Details(int id)
    {
        var order = await _orders.GetOrderAsync(User.GetUserId(), id);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost, Authorize(Roles = "Customer")]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _orders.CancelOrderAsync(User.GetUserId(), id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, Authorize(Roles = "Customer")]
    public async Task<IActionResult> RequestReturn(int id)
    {
        var result = await _orders.RequestReturnAsync(User.GetUserId(), id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }
}
