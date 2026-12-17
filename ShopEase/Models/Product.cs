using System.ComponentModel.DataAnnotations;

namespace ShopEase.Models;

public class Product
{
    [Key] public int ProductID { get; set; }
    [Required, MaxLength(150)] public string Name { get; set; } = "";
    public decimal Price { get; set; }
    [MaxLength(2000)] public string Description { get; set; } = "";
    [MaxLength(500)] public string ImageURL { get; set; } = "";
    public int StockQty { get; set; }

    public int CategoryID { get; set; }
    public Category Category { get; set; } = null!;

    public List<CartItem> CartItems { get; set; } = new();
    public List<OrderItem> OrderItems { get; set; } = new();

    /// <summary>+ getDetails() : Product</summary>
    public Product GetDetails() => this;

    /// <summary>+ checkStock() : int  (Add to Cart / Update Cart diagrams)</summary>
    public int CheckStock() => StockQty;

    /// <summary>+ checkStock(qty) : boolean  (Place Order diagram)</summary>
    public bool CheckStock(int qty) => qty > 0 && StockQty >= qty;

    /// <summary>+ reserve(qty) : boolean — deducts stock when an order is placed.</summary>
    public bool Reserve(int qty)
    {
        if (!CheckStock(qty)) return false;
        StockQty -= qty;
        return true;
    }

    /// <summary>+ release(qty) : void — restores stock when an order is cancelled.</summary>
    public void Release(int qty) => StockQty += qty;

    /// <summary>+ updateStock(newQty) : boolean</summary>
    public bool UpdateStock(int newQty)
    {
        if (newQty < 0) return false;
        StockQty = newQty;
        return true;
    }
}
