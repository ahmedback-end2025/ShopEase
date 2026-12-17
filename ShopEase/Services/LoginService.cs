using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using ShopEase.Data;
using ShopEase.Models;

namespace ShopEase.Services;

public enum LoginStatus { Success, InvalidInput, AccountNotFound, WrongPassword, Locked }

public record LoginResult(LoginStatus Status, User? User, string Message)
{
    public bool Success => Status == LoginStatus.Success;
}

/// <summary>LoginService (Class Diagram: Login). Failed attempts are counted per browser session.</summary>
public class LoginService
{
    private const string FailedKey = "Login.Failed";
    private const string LockedUntilKey = "Login.LockedUntil";

    private readonly ShopEaseDbContext _db;
    private readonly IHttpContextAccessor _http;
    private readonly int _lockMinutes;

    public LoginService(ShopEaseDbContext db, IHttpContextAccessor http, IConfiguration config)
    {
        _db = db;
        _http = http;
        MaxAttempts = config.GetValue("Login:MaxAttempts", 3);
        _lockMinutes = config.GetValue("Login:LockMinutes", 5);
    }

    private ISession Session => _http.HttpContext!.Session;

    /// <summary>- maxAttempts : int</summary>
    public int MaxAttempts { get; }

    /// <summary>- attemptsRemaining : int</summary>
    public int AttemptsRemaining => Math.Max(0, MaxAttempts - (Session.GetInt32(FailedKey) ?? 0));

    public bool IsLocked => MinutesLocked() > 0;

    public int MinutesLocked()
    {
        var raw = Session.GetString(LockedUntilKey);
        if (raw is null) return 0;
        if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var until)
            && until > DateTime.UtcNow)
            return (int)Math.Ceiling((until - DateTime.UtcNow).TotalMinutes);

        Session.Remove(LockedUntilKey);          // lock expired: start fresh
        Session.Remove(FailedKey);
        return 0;
    }

    /// <summary>+ canRetry() : boolean</summary>
    public bool CanRetry() => !IsLocked && AttemptsRemaining > 0;

    /// <summary>+ decreaseAttempts() : void</summary>
    public void DecreaseAttempts()
    {
        var failed = (Session.GetInt32(FailedKey) ?? 0) + 1;
        Session.SetInt32(FailedKey, failed);
        if (failed >= MaxAttempts)
            Session.SetString(LockedUntilKey, DateTime.UtcNow.AddMinutes(_lockMinutes).ToString("o"));
    }

    /// <summary>- validateInput(email, password) : boolean</summary>
    private static bool ValidateInput(string? email, string? password) =>
        !string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password)
        && new EmailAddressAttribute().IsValid(email.Trim());

    /// <summary>- verifyPassword(password, passwordHash) : boolean</summary>
    private static bool VerifyPassword(string password, string passwordHash)
    {
        try { return BCrypt.Net.BCrypt.Verify(password, passwordHash); }
        catch { return false; }
    }

    /// <summary>+ authenticate(email, password) : boolean — follows the Login sequence diagram.</summary>
    public async Task<LoginResult> AuthenticateAsync(string? email, string? password)
    {
        if (IsLocked)
            return new LoginResult(LoginStatus.Locked, null,
                $"Too many failed attempts. Try again in {MinutesLocked()} minute(s).");

        if (!ValidateInput(email, password))
            return new LoginResult(LoginStatus.InvalidInput, null, "Enter a valid email address and a password.");

        var normalized = email!.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == normalized);   // getUserByEmail

        if (user is null)
        {
            DecreaseAttempts();
            return new LoginResult(LoginStatus.AccountNotFound, null, "No account was found with this email.");
        }
        if (!VerifyPassword(password!, user.PasswordHash))
        {
            DecreaseAttempts();
            return new LoginResult(LoginStatus.WrongPassword, null, "Wrong password.");
        }

        Session.Remove(FailedKey);
        Session.Remove(LockedUntilKey);
        return new LoginResult(LoginStatus.Success, user, "Welcome back!");
    }
}
