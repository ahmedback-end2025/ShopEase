using System.ComponentModel.DataAnnotations;

namespace ShopEase.Models;

/// <summary>Abstract User (Class Diagram: Login). Customer and Admin inherit from it.</summary>
public abstract class User
{
    [Key] public int UserID { get; set; }
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [Required, MaxLength(200)] public string Email { get; set; } = "";
    [Required] public string PasswordHash { get; set; } = "";

    /// <summary>+ login(email, password) : boolean</summary>
    public bool Login(string email, string password) =>
        string.Equals(Email, email?.Trim(), StringComparison.OrdinalIgnoreCase)
        && BCrypt.Net.BCrypt.Verify(password, PasswordHash);
}
