namespace ShopEase.Models;

/// <summary>Order.status values and the allowed status transitions
/// (used by Admin "Update Order Status" and its «extend» "Show Invalid Status Change Error").</summary>
public static class OrderStatus
{
    public const string Pending = "Pending";
    public const string Processing = "Processing";
    public const string Shipped = "Shipped";
    public const string Delivered = "Delivered";
    public const string Cancelled = "Cancelled";
    public const string ReturnRequested = "Return Requested";

    public static readonly string[] All =
        { Pending, Processing, Shipped, Delivered, Cancelled, ReturnRequested };

    /// <summary>The normal fulfilment path shown in the Track Order timeline.</summary>
    public static readonly string[] Timeline = { Pending, Processing, Shipped, Delivered };

    // Admin transitions only. Cancelled is a customer action (Cancel Order, pending only)
    // and Return Requested is a customer action (Request Return, delivered only).
    private static readonly Dictionary<string, string[]> AdminTransitions = new()
    {
        [Pending] = new[] { Processing },
        [Processing] = new[] { Shipped },
        [Shipped] = new[] { Delivered },
    };

    public static bool CanTransition(string from, string to) =>
        AdminTransitions.TryGetValue(from, out var next) && next.Contains(to);
}

public static class PaymentMethod
{
    public const string Card = "Online card";
    public const string CashOnDelivery = "Cash on delivery";
}
