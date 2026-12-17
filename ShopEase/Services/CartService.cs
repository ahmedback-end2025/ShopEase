using Microsoft.EntityFrameworkCore;
using ShopEase.Data;
using ShopEase.Models;

namespace ShopEase.Services;

/// <summary>Shopping cart: Add Product to Cart, Update Cart (change quantity / remove item), Apply Coupon.</summary>
public class CartService
{
    public const string PromoSessionKey = "Cart.Promo";

    private readonly ShopEaseDbContext _db;
    private readonly IHttpContextAccessor _http;

    public CartService(ShopEaseDbContext db, IHttpContextAccessor http, IConfiguration config)
    {
        _db = db;
        _http = http;
        ShippingFee = config.GetValue("Store:ShippingFee", 50m);
    }

    private ISession Session => _http.HttpContext!.Session;

    /// <summary>Flat shipping fee shown in the cart and added at checkout.</summary>
    public decimal ShippingFee { get; }

    public async Task<Cart> GetOrCreateCartAsync(int customerId)
    {
        var cart = await _db.Carts.Include(c => c.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.CustomerID == customerId);
        if (cart is null)
        {
            cart = new Cart { CustomerID = customerId };
            _db.Carts.Add(cart);
            await _db.SaveChangesAsync();
        }
        return cart;
    }

    public async Task<int> CountAsync(int customerId) =>
        await _db.CartItems.Where(i => i.Cart.CustomerID == customerId).SumAsync(i => i.Quantity);

    /// <summary>Customer.addToCart(productID, qty)</summary>
    public async Task<CartResult> AddProductAsync(int customerId, int productId, int qty)
    {
        var cart = await GetOrCreateCartAsync(customerId);
        var product = await _db.Products.FirstOrDefaultAsync(p => p.ProductID == productId);
        if (product is null) return new CartResult(false, "This product no longer exists.", await CountAsync(customerId));
        if (product.CheckStock() <= 0) return new CartResult(false, $"“{product.Name}” is out of stock.", await CountAsync(customerId));

        if (!cart.AddProduct(product, qty))
        {
            var inCart = cart.Items.FirstOrDefault(i => i.ProductID == productId)?.Quantity ?? 0;
            var msg = inCart > 0
                ? $"Only {product.CheckStock()} in stock and you already have {inCart} in your cart."
                : $"Only {product.CheckStock()} in stock.";
            return new CartResult(false, msg, await CountAsync(customerId));
        }

        await _db.SaveChangesAsync();
        return new CartResult(true, $"“{product.Name}” was added to your cart.", await CountAsync(customerId));
    }

    /// <summary>Customer.updateCartItem(itemID, qty) — Change Quantity.</summary>
    public async Task<CartResult> UpdateItemAsync(int customerId, int itemId, int qty)
    {
        var cart = await GetOrCreateCartAsync(customerId);
        var item = cart.Items.FirstOrDefault(i => i.ItemID == itemId);
        if (item is null) return new CartResult(false, "That item is not in your cart.", await CountAsync(customerId));
        if (qty < 1) return new CartResult(false, "Quantity must be at least 1. Use Remove to delete the item.", await CountAsync(customerId));
        if (!cart.UpdateItem(itemId, qty))
            return new CartResult(false, $"Only {item.Product.CheckStock()} of this item in stock.", await CountAsync(customerId));

        await _db.SaveChangesAsync();
        return new CartResult(true, "Cart updated.", await CountAsync(customerId));
    }

    /// <summary>Remove Item.</summary>
    public async Task<CartResult> RemoveItemAsync(int customerId, int itemId)
    {
        var cart = await GetOrCreateCartAsync(customerId);
        var removed = cart.RemoveItem(itemId);
        if (removed is null) return new CartResult(false, "That item is not in your cart.", await CountAsync(customerId));

        _db.CartItems.Remove(removed);
        await _db.SaveChangesAsync();
        return new CartResult(true, "Item removed.", await CountAsync(customerId));
    }

    // ---------- coupon (kept in the session, validated again at checkout) ----------

    public async Task<PromoCode?> FindPromoAsync(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var normalized = code.Trim().ToUpperInvariant();
        return await _db.PromoCodes.FirstOrDefaultAsync(p => p.Code == normalized);
    }

    /// <summary>validateCoupon → applyDiscount, or showInvalidCouponMessage.</summary>
    public async Task<(bool ok, string message)> ApplyCouponAsync(string? code)
    {
        var promo = await FindPromoAsync(code);
        if (promo is null || !promo.IsValid())
        {
            Session.Remove(PromoSessionKey);
            return (false, "This coupon code is invalid or has expired.");
        }
        Session.SetString(PromoSessionKey, promo.Code);
        return (true, $"Coupon {promo.Code} applied.");
    }

    public void ClearCoupon() => Session.Remove(PromoSessionKey);

    public async Task<PromoCode?> GetAppliedPromoAsync()
    {
        var promo = await FindPromoAsync(Session.GetString(PromoSessionKey));
        if (promo is null || !promo.IsValid()) { ClearCoupon(); return null; }
        return promo;
    }

    public CartTotals BuildTotals(Cart cart, PromoCode? promo)
    {
        var subtotal = cart.Items.Sum(i => i.GetSubtotal());
        if (cart.Items.Count == 0) return CartTotals.Empty;
        var discount = promo?.CalculateDiscount(subtotal) ?? 0;
        var total = subtotal - discount + ShippingFee;
        return new CartTotals(subtotal, discount, ShippingFee, total, promo?.Code);
    }
}
