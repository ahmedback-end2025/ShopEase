using System.ComponentModel.DataAnnotations;

namespace ShopEase.Models;

public class OrderItem
{
    [Key] public int OrderItemID { get; set; }             // surrogate key (needed by the database)
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    public int OrderID { get; set; }
    public Order Order { get; set; } = null!;

    public int ProductID { get; set; }                     // OrderItem 0..* --- 1 Product (refers to)
    public Product Product { get; set; } = null!;

    /// <summary>+ getSubtotal() : float</summary>
    public decimal GetSubtotal() => UnitPrice * Quantity;
}
