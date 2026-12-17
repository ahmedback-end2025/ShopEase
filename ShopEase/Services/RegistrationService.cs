using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using ShopEase.Data;
using ShopEase.Models;

namespace ShopEase.Services;

public record RegisterResult(bool Success, List<string> Errors, Customer? Customer);

/// <summary>RegistrationService (Class Diagram: Register).</summary>
public class RegistrationService
{
    private readonly ShopEaseDbContext _db;
    private readonly EmailService _email;
    private readonly ILogger<RegistrationService> _log;

    public RegistrationService(ShopEaseDbContext db, EmailService email, ILogger<RegistrationService> log)
    {
        _db = db; _email = email; _log = log;
    }

    /// <summary>+ validateInput(name, email, password) : boolean (required fields, email format, password rules)</summary>
    public bool ValidateInput(string? name, string? email, string? password, out List<string> errors)
    {
        errors = new List<string>();
        if (string.IsNullOrWhiteSpace(name)) errors.Add("Full name is required.");
        else if (name.Trim().Length > 100) errors.Add("Full name must be 100 characters or fewer.");

        if (string.IsNullOrWhiteSpace(email)) errors.Add("Email is required.");
        else if (!new EmailAddressAttribute().IsValid(email.Trim())) errors.Add("Enter a valid email address.");

        if (string.IsNullOrEmpty(password)) errors.Add("Password is required.");
        else if (password.Length < 8 || !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            errors.Add("Password must be at least 8 characters and contain a letter and a digit.");

        return errors.Count == 0;
    }

    /// <summary>+ emailExists(email) : boolean</summary>
    public Task<bool> EmailExists(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return _db.Users.AnyAsync(u => u.Email == normalized);
    }

    /// <summary>+ hash(password) : String (BCrypt)</summary>
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password);

    /// <summary>Register sequence: validate → check email → hash → save user (role = Customer) → confirmation email.</summary>
    public async Task<RegisterResult> RegisterAsync(string? name, string? email, string? password)
    {
        if (!ValidateInput(name, email, password, out var errors))
            return new RegisterResult(false, errors, null);

        if (await EmailExists(email!))
            return new RegisterResult(false, new List<string> { "This email is already registered. Try logging in instead." }, null);

        var customer = Customer.Register(name!, email!, Hash(password!));
        _db.Users.Add(customer);
        await _db.SaveChangesAsync();

        try { await _email.SendConfirmation(customer.Email); }
        catch (Exception ex) { _log.LogWarning(ex, "Could not send the confirmation email to {Email}", customer.Email); }

        return new RegisterResult(true, new List<string>(), customer);
    }

    /// <summary>+ confirmEmail() : boolean — validates the link sent by sendConfirmation.</summary>
    public bool ConfirmEmail(string token) => _email.ValidateConfirmationToken(token, out _);
}
