using System.ComponentModel.DataAnnotations;

namespace ShopEase.Models;

public class Payment
{
    [Key] public int PaymentID { get; set; }
    public decimal Amount { get; set; }
    [Required, MaxLength(30)] public string Method { get; set; } = PaymentMethod.CashOnDelivery;
    [MaxLength(100)] public string? CardHolder { get; set; }
    [MaxLength(4)] public string? CardLast4 { get; set; }  // the full card number is never stored
    [Required, MaxLength(30)] public string Status { get; set; } = "Pending";

    public int OrderID { get; set; }
    public Order Order { get; set; } = null!;

    /// <summary>+ process() : boolean — records the result of the payment (gateway result for cards,
    /// always accepted for cash on delivery).</summary>
    public bool Process(bool approved)
    {
        Status = !approved ? "Declined"
               : Method == PaymentMethod.Card ? "Authorized"
               : "Cash on delivery";
        return approved;
    }
}
