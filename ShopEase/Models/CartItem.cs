using System.ComponentModel.DataAnnotations;

namespace ShopEase.Models;

public class CartItem
{
    [Key] public int ItemID { get; set; }
    public int Quantity { get; set; }

    public int CartID { get; set; }
    public Cart Cart { get; set; } = null!;

    public int ProductID { get; set; }                    // CartItem 0..* --- 1 Product (refers to)
    public Product Product { get; set; } = null!;

    /// <summary>+ getSubtotal() : float</summary>
    public decimal GetSubtotal() => Product.Price * Quantity;

    /// <summary>+ saveQuantity(qty) : void</summary>
    public void SaveQuantity(int qty) => Quantity = qty;
}
