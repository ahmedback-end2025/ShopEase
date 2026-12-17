using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopEase.Helpers;
using ShopEase.Services;
using ShopEase.ViewModels;

namespace ShopEase.Controllers;

public class CartController : Controller
{
    private readonly CartService _carts;
    public CartController(CartService carts) => _carts = carts;

    private bool IsAjax => Request.Headers["X-Requested-With"] == "XMLHttpRequest";

    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Index()
    {
        var cart = await _carts.GetOrCreateCartAsync(User.GetUserId());
        var promo = await _carts.GetAppliedPromoAsync();
        return View(new CartViewModel { Cart = cart, Totals = _carts.BuildTotals(cart, promo), CouponCode = promo?.Code });
    }

    /// <summary>addToCart(productID, qty) — a guest is sent to login/registration first and the product is added afterwards.</summary>
    [HttpPost]
    public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null)
    {
        var back = Url.IsLocalUrl(returnUrl) ? returnUrl! : "/Products";

        if (User.Identity?.IsAuthenticated != true)
        {
            PendingCart.Set(HttpContext.Session, productId, quantity);
            var loginUrl = Url.Action("Login", "Account", new { returnUrl = back })!;
            if (IsAjax)
                return Json(new { success = false, requiresLogin = true, loginUrl, message = "Log in or create an account to add items to your cart." });
            TempData["Info"] = "Log in or create an account to add items to your cart.";
            return Redirect(loginUrl);
        }
        if (!User.IsInRole("Customer"))
        {
            const string msg = "Admin accounts cannot shop. Log in with a customer account.";
            if (IsAjax) return Json(new { success = false, requiresLogin = false, message = msg });
            TempData["Error"] = msg;
            return LocalRedirect(back);
        }

        var result = await _carts.AddProductAsync(User.GetUserId(), productId, quantity);
        if (IsAjax)
            return Json(new { success = result.Success, requiresLogin = false, message = result.Message, cartCount = result.CartCount });
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return LocalRedirect(back);
    }

    /// <summary>Change Quantity</summary>
    [HttpPost, Authorize(Roles = "Customer")]
    public async Task<IActionResult> Update(int itemId, int quantity)
    {
        var result = await _carts.UpdateItemAsync(User.GetUserId(), itemId, quantity);
        return await CartJsonAsync(result, itemId);
    }

    /// <summary>Remove Item</summary>
    [HttpPost, Authorize(Roles = "Customer")]
    public async Task<IActionResult> Remove(int itemId)
    {
        var result = await _carts.RemoveItemAsync(User.GetUserId(), itemId);
        return await CartJsonAsync(result, itemId);
    }

    /// <summary>Apply Coupon</summary>
    [HttpPost, Authorize(Roles = "Customer")]
    public async Task<IActionResult> ApplyCoupon(string? code)
    {
        var (ok, message) = await _carts.ApplyCouponAsync(code);
        var result = new CartResult(ok, message, await _carts.CountAsync(User.GetUserId()));
        return await CartJsonAsync(result, null);
    }

    [HttpPost, Authorize(Roles = "Customer")]
    public async Task<IActionResult> RemoveCoupon()
    {
        _carts.ClearCoupon();
        var result = new CartResult(true, "Coupon removed.", await _carts.CountAsync(User.GetUserId()));
        return await CartJsonAsync(result, null);
    }

    private async Task<IActionResult> CartJsonAsync(CartResult result, int? itemId)
    {
        var cart = await _carts.GetOrCreateCartAsync(User.GetUserId());
        var promo = await _carts.GetAppliedPromoAsync();
        var totals = _carts.BuildTotals(cart, promo);
        var item = itemId is null ? null : cart.Items.FirstOrDefault(i => i.ItemID == itemId);
        return Json(new
        {
            success = result.Success,
            message = result.Message,
            cartCount = result.CartCount,
            empty = cart.Items.Count == 0,
            itemId,
            quantity = item?.Quantity,
            itemSubtotal = item?.GetSubtotal().Egp(),
            subtotal = totals.Subtotal.Egp(),
            discount = totals.Discount.Egp(),
            hasDiscount = totals.Discount > 0,
            shipping = totals.Shipping.Egp(),
            total = totals.Total.Egp(),
            coupon = totals.PromoCode
        });
    }
}
