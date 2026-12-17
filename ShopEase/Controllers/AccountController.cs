using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopEase.Helpers;
using ShopEase.Models;
using ShopEase.Services;
using ShopEase.ViewModels;

namespace ShopEase.Controllers;

public class AccountController : Controller
{
    private readonly LoginService _login;
    private readonly RegistrationService _registration;
    private readonly CartService _carts;

    public AccountController(LoginService login, RegistrationService registration, CartService carts)
    {
        _login = login; _registration = registration; _carts = carts;
    }

    // ---------------- Login (Customer and Admin) ----------------
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToHome();
        return View(NewLoginModel(returnUrl));
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(NewLoginModel(model.ReturnUrl, model.Email));

        var result = await _login.AuthenticateAsync(model.Email, model.Password);
        if (!result.Success)
        {
            ModelState.AddModelError("", result.Message);
            return View(NewLoginModel(model.ReturnUrl, model.Email));
        }

        await SignInAsync(result.User!);
        if (result.User is Admin) return Redirect("/Admin");      // displayAdminDashboard

        var added = await ApplyPendingAddAsync(result.User!.UserID);
        if (added is not null) TempData[added.Success ? "Success" : "Error"] = added.Message;
        return Url.IsLocalUrl(model.ReturnUrl) ? LocalRedirect(model.ReturnUrl!) : RedirectToAction("Index", "Home");
    }

    // ---------------- Register (Customer) ----------------
    [HttpGet]
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToHome();
        return View(new RegisterViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _registration.RegisterAsync(model.FullName, model.Email, model.Password);
        if (!result.Success)
        {
            foreach (var e in result.Errors) ModelState.AddModelError("", e);
            return View(model);
        }

        await SignInAsync(result.Customer!);                         // createSession(user) [auto-login]
        var added = await ApplyPendingAddAsync(result.Customer!.UserID);
        TempData["Success"] = added is { Success: true }
            ? $"Welcome, {result.Customer.Name}! Your account is ready and {added.Message}"
            : $"Welcome, {result.Customer.Name}! Your account is ready. We sent a confirmation link to your email.";
        return Url.IsLocalUrl(model.ReturnUrl) ? LocalRedirect(model.ReturnUrl!) : RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        HttpContext.Session.Clear();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult ConfirmEmail(string? token)
    {
        ViewData["Confirmed"] = !string.IsNullOrEmpty(token) && _registration.ConfirmEmail(token);
        return View();
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    // ---------------- helpers ----------------
    private LoginViewModel NewLoginModel(string? returnUrl, string email = "") => new()
    {
        Email = email,
        ReturnUrl = returnUrl,
        MaxAttempts = _login.MaxAttempts,
        AttemptsRemaining = _login.AttemptsRemaining,
        Locked = _login.IsLocked,
        MinutesLocked = _login.MinutesLocked()
    };

    private IActionResult RedirectToHome() =>
        User.IsInRole("Admin") ? Redirect("/Admin") : RedirectToAction("Index", "Home");

    private async Task SignInAsync(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserID.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user is Admin ? "Admin" : "Customer")
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = true });
    }

    /// <summary>Guest clicked "Add to cart" → logged in → now addProductToCart.</summary>
    private async Task<CartResult?> ApplyPendingAddAsync(int customerId)
    {
        var pending = PendingCart.Take(HttpContext.Session);
        return pending is null ? null : await _carts.AddProductAsync(customerId, pending.Value.productId, pending.Value.qty);
    }
}
