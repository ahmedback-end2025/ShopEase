using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShopEase.Models;

public class Order
{
    [Key] public int OrderID { get; set; }
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    [Required, MaxLength(30)] public string Status { get; set; } = OrderStatus.Pending;
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    [Required, MaxLength(300)] public string Address { get; set; } = "";

    public int CustomerID { get; set; }
    public Customer Customer { get; set; } = null!;

    public string? AppliedPromoCode { get; set; }          // Order 0..* --- 0..1 PromoCode (applies)
    public PromoCode? Promo { get; set; }

    public List<OrderItem> Items { get; set; } = new();    // Order 1 --- 1..* OrderItem
    public Payment? Payment { get; set; }                  // Order 1 --- 1 Payment (paid by)

    [NotMapped] public decimal ItemsSubtotal => Items.Sum(i => i.GetSubtotal());
    /// <summary>Shipping fee is not stored separately (not in the class diagram): it is what is left of the total.</summary>
    [NotMapped] public decimal ShippingFee => TotalAmount - (ItemsSubtotal - DiscountAmount);

    /// <summary>+ calculateTotal() : float</summary>
    public decimal CalculateTotal(decimal shippingFee = 0)
    {
        TotalAmount = Math.Max(0, ItemsSubtotal - DiscountAmount) + shippingFee;
        return TotalAmount;
    }

    /// <summary>+ getStatus() : String</summary>
    public string GetStatus() => Status;

    /// <summary>+ updateStatus(newStatus) : boolean — Admin flow; false = invalid status change.</summary>
    public bool UpdateStatus(string newStatus)
    {
        if (!OrderStatus.CanTransition(Status, newStatus)) return false;
        Status = newStatus;
        return true;
    }

    /// <summary>+ cancel() : boolean — only Pending orders; restores product stock.</summary>
    public bool Cancel()
    {
        if (Status != OrderStatus.Pending) return false;
        foreach (var item in Items) item.Product.Release(item.Quantity);
        Status = OrderStatus.Cancelled;
        return true;
    }

    /// <summary>Request Return («extend» of Cancel Order) — only Delivered orders.</summary>
    public bool RequestReturn()
    {
        if (Status != OrderStatus.Delivered) return false;
        Status = OrderStatus.ReturnRequested;
        return true;
    }
}
