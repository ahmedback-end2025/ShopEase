using System.ComponentModel.DataAnnotations;

namespace ShopEase.Models;

public class Customer : User
{
    [MaxLength(300)] public string? ShippingAddress { get; set; }

    public Cart? Cart { get; set; }                       // Customer 1 --- 1 Cart (owns)
    public List<Order> Orders { get; set; } = new();      // Customer 1 --- 0..* Order (places)

    /// <summary>+ register(name, email, password) : boolean  — creates the Customer (role = Customer).</summary>
    public static Customer Register(string name, string email, string passwordHash) => new()
    {
        Name = name.Trim(),
        Email = email.Trim().ToLowerInvariant(),
        PasswordHash = passwordHash
    };
}
