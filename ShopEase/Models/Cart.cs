using System.ComponentModel.DataAnnotations;

namespace ShopEase.Models;

public class Cart
{
    [Key] public int CartID { get; set; }
    public decimal TotalAmount { get; set; }

    public int CustomerID { get; set; }
    public Customer Customer { get; set; } = null!;

    public List<CartItem> Items { get; set; } = new();    // Cart 1 --- 0..* CartItem

    /// <summary>+ addProduct(productID, qty) : boolean — merges with an existing line and respects stock.</summary>
    public bool AddProduct(Product product, int qty)
    {
        if (qty <= 0 || product.CheckStock() <= 0) return false;

        var existing = Items.FirstOrDefault(i => i.ProductID == product.ProductID);
        var newQty = (existing?.Quantity ?? 0) + qty;
        if (newQty > product.CheckStock()) return false;

        if (existing is null)
            Items.Add(new CartItem { ProductID = product.ProductID, Product = product, Quantity = qty });
        else
            existing.SaveQuantity(newQty);

        CalculateTotal();
        return true;
    }

    /// <summary>+ updateItem(itemID, qty) : boolean — change quantity of a line (Update Cart).</summary>
    public bool UpdateItem(int itemId, int qty)
    {
        var item = Items.FirstOrDefault(i => i.ItemID == itemId);
        if (item is null || qty <= 0 || qty > item.Product.CheckStock()) return false;
        item.SaveQuantity(qty);
        CalculateTotal();
        return true;
    }

    /// <summary>Remove Item (Update Cart).</summary>
    public CartItem? RemoveItem(int itemId)
    {
        var item = Items.FirstOrDefault(i => i.ItemID == itemId);
        if (item is null) return null;
        Items.Remove(item);
        CalculateTotal();
        return item;
    }

    /// <summary>+ calculateTotal() : float</summary>
    public decimal CalculateTotal()
    {
        TotalAmount = Items.Sum(i => i.GetSubtotal());
        return TotalAmount;
    }
}
