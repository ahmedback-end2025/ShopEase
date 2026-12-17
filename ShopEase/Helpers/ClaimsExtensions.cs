using System.Security.Claims;

namespace ShopEase.Helpers;

public static class ClaimsExtensions
{
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
}

/// <summary>Remembers "add this product" while a guest logs in or registers (Shopping Cart sequence: not logged in → login → addProductToCart).</summary>
public static class PendingCart
{
    private const string ProductKey = "Pending.ProductId";
    private const string QtyKey = "Pending.Qty";

    public static void Set(ISession session, int productId, int qty)
    {
        session.SetInt32(ProductKey, productId);
        session.SetInt32(QtyKey, Math.Max(1, qty));
    }

    public static (int productId, int qty)? Take(ISession session)
    {
        var id = session.GetInt32(ProductKey);
        if (id is null) return null;
        var qty = session.GetInt32(QtyKey) ?? 1;
        session.Remove(ProductKey);
        session.Remove(QtyKey);
        return (id.Value, qty);
    }
}
