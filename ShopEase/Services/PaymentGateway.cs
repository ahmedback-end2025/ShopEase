namespace ShopEase.Services;

public record PaymentResult(bool Approved, string Message);

/// <summary>:PaymentGateway (external system in the Place Order diagrams).
/// This is a built-in simulator so the project runs without a real provider:
/// a card is approved when its number is valid (Luhn) — except the test number 4000 0000 0000 0002, which is declined.</summary>
public class PaymentGateway
{
    public const string DeclinedTestCard = "4000000000000002";

    /// <summary>authorizeCardPayment(amount, cardDetails)</summary>
    public PaymentResult AuthorizeCardPayment(decimal amount, string cardHolder, string cardNumber)
    {
        var digits = new string((cardNumber ?? "").Where(char.IsDigit).ToArray());
        if (string.IsNullOrWhiteSpace(cardHolder) || digits.Length is < 13 or > 19 || !Luhn(digits))
            return new PaymentResult(false, "The card number is not valid.");
        if (digits == DeclinedTestCard)
            return new PaymentResult(false, "The card was declined by the payment gateway.");
        if (amount <= 0)
            return new PaymentResult(false, "Nothing to charge.");
        return new PaymentResult(true, "Approved");
    }

    private static bool Luhn(string digits)
    {
        var sum = 0;
        var alt = false;
        for (var i = digits.Length - 1; i >= 0; i--)
        {
            var n = digits[i] - '0';
            if (alt) { n *= 2; if (n > 9) n -= 9; }
            sum += n;
            alt = !alt;
        }
        return sum % 10 == 0;
    }
}
