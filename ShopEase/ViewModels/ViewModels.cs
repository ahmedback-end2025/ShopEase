using System.ComponentModel.DataAnnotations;
using ShopEase.Models;
using ShopEase.Services;

namespace ShopEase.ViewModels;

public class CategoryCard
{
    public Category Category { get; set; } = null!;
    public int ProductCount { get; set; }
    /// <summary>Picture of the first product in the category (used by the category cards).</summary>
    public string? ImageUrl { get; set; }
}

public class HomeViewModel
{
    public List<CategoryCard> Categories { get; set; } = new();
    public List<Product> Featured { get; set; } = new();
    public List<Product> Latest { get; set; } = new();
    public List<PromoCode> Promos { get; set; } = new();
}

public class ProductListViewModel
{
    public List<CategoryCard> Categories { get; set; } = new();
    public List<Product> Products { get; set; } = new();
    public int? CategoryId { get; set; }
    public string? Keyword { get; set; }
    public string? CategoryName { get; set; }
    public int TotalProducts { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Full name is required."), StringLength(100)]
    [Display(Name = "Full name")] public string FullName { get; set; } = "";
    [Required(ErrorMessage = "Email is required."), EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = "";
    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

public class LoginViewModel
{
    [Required(ErrorMessage = "Email is required.")] public string Email { get; set; } = "";
    [Required(ErrorMessage = "Password is required.")] public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
    public int AttemptsRemaining { get; set; }
    public int MaxAttempts { get; set; }
    public bool Locked { get; set; }
    public int MinutesLocked { get; set; }
}

public class CartViewModel
{
    public Cart Cart { get; set; } = null!;
    public CartTotals Totals { get; set; } = CartTotals.Empty;
    public string? CouponCode { get; set; }
}

public class CheckoutViewModel
{
    [Required(ErrorMessage = "Delivery address is required."), StringLength(300)]
    [Display(Name = "Delivery address")] public string Address { get; set; } = "";
    [Required] public string PaymentMethod { get; set; } = Models.PaymentMethod.Card;
    [Display(Name = "Name on card")] public string? CardHolder { get; set; }
    [Display(Name = "Card number")] public string? CardNumber { get; set; }
    [Display(Name = "Promo code")] public string? PromoCode { get; set; }

    public Cart? Cart { get; set; }
    public CartTotals Totals { get; set; } = CartTotals.Empty;
}

public class ProductFormViewModel
{
    public int ProductID { get; set; }
    [Required(ErrorMessage = "Product name is required."), StringLength(150)] public string Name { get; set; } = "";
    [StringLength(2000)] public string? Description { get; set; }
    [Range(0.01, 1000000, ErrorMessage = "Price must be greater than zero.")] public decimal Price { get; set; }
    [Display(Name = "Image URL"), StringLength(500)] public string? ImageURL { get; set; }
    [Range(0, 1000000, ErrorMessage = "Stock quantity cannot be negative."), Display(Name = "Stock quantity")] public int StockQty { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Choose a category."), Display(Name = "Category")] public int CategoryID { get; set; }
    public List<Category> Categories { get; set; } = new();
}

public class CategoryFormViewModel
{
    public int CategoryID { get; set; }
    [Required(ErrorMessage = "Category name is required."), StringLength(80)] public string Name { get; set; } = "";
}

public class AdminDashboardViewModel
{
    public int Products { get; set; }
    public int Categories { get; set; }
    public int Orders { get; set; }
    public int PendingOrders { get; set; }
    public int OutOfStock { get; set; }
}
