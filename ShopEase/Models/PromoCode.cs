using System.ComponentModel.DataAnnotations;

namespace ShopEase.Models;

public class PromoCode
{
    [Key, MaxLength(40)] public string Code { get; set; } = "";
    public decimal DiscountPercent { get; set; }
    /// <summary>The Shopping Cart sequence/activity diagrams say "Apply Discount (percent or fixed amount)",
    /// while the Place Order class diagram only lists discountPercent. A code uses one of the two.</summary>
    public decimal DiscountAmount { get; set; }
    public DateTime ExpiryDate { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>+ isValid() : boolean</summary>
    public bool IsValid() => IsActive && ExpiryDate.Date >= DateTime.UtcNow.Date;

    /// <summary>+ calculateDiscount(amount) : float</summary>
    public decimal CalculateDiscount(decimal amount)
    {
        if (!IsValid() || amount <= 0) return 0;
        var discount = DiscountPercent > 0
            ? Math.Round(amount * DiscountPercent / 100m, 2)
            : DiscountAmount;
        return Math.Min(discount, amount);
    }
}
