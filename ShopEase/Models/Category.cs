using System.ComponentModel.DataAnnotations;

namespace ShopEase.Models;

public class Category
{
    [Key] public int CategoryID { get; set; }
    [Required, MaxLength(80)] public string Name { get; set; } = "";

    public List<Product> Products { get; set; } = new();  // Category 1 --- * Product

    /// <summary>+ getProducts()</summary>
    public IEnumerable<Product> GetProducts() => Products.OrderBy(p => p.Name);
}
