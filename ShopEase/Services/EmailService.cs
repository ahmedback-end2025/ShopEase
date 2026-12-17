using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ShopEase.Data;

namespace ShopEase.Services;

/// <summary>EmailService (Class Diagrams: Register, Admin / Place Order sequence).
/// With no SMTP host configured, every email is written to App_Data/outbox as an .html file and logged,
/// so the whole project works locally and in Docker without a mail server.</summary>
public class EmailService
{
    private readonly ShopEaseDbContext _db;
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<EmailService> _log;

    public EmailService(ShopEaseDbContext db, IConfiguration config, IWebHostEnvironment env,
                        IHttpContextAccessor http, ILogger<EmailService> log)
    {
        _db = db; _config = config; _env = env; _http = http; _log = log;
    }

    /// <summary>+ sendConfirmation(email) : void — registration confirmation link.</summary>
    public async Task SendConfirmation(string email)
    {
        var req = _http.HttpContext?.Request;
        var baseUrl = req is null ? "" : $"{req.Scheme}://{req.Host}";
        var link = $"{baseUrl}/Account/ConfirmEmail?token={Uri.EscapeDataString(MakeToken(email))}";
        var body = Wrap("Confirm your email",
            $"<p>Welcome to ShopEase! Please confirm your email address to finish setting up your account.</p>" +
            $"<p><a href=\"{link}\" style=\"background:#FFB000;color:#2A1B3D;padding:12px 20px;border-radius:10px;text-decoration:none;font-weight:600\">Confirm email</a></p>" +
            $"<p style=\"color:#6B5F7B;font-size:13px\">The link is valid for 2 days.</p>");
        await DeliverAsync(email, "Confirm your ShopEase email", body);
    }

    /// <summary>+ sendConfirmationEmail(orderID) — order confirmation (Place Order sequence).</summary>
    public async Task SendConfirmationEmail(int orderId)
    {
        var order = await _db.Orders.Include(o => o.Customer).Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.OrderID == orderId);
        if (order is null) return;

        var rows = string.Join("", order.Items.Select(i =>
            $"<tr><td style=\"padding:6px 0\">{WebUtility.HtmlEncode(i.Product.Name)} × {i.Quantity}</td>" +
            $"<td style=\"text-align:right\">EGP {i.GetSubtotal():N2}</td></tr>"));
        var body = Wrap($"Thanks for your order #{order.OrderID}",
            $"<p>Hi {WebUtility.HtmlEncode(order.Customer.Name)}, we have received your order and it is now <strong>{order.Status}</strong>.</p>" +
            $"<table style=\"width:100%;border-collapse:collapse\">{rows}" +
            $"<tr><td style=\"padding-top:10px;border-top:1px solid #e5def0\"><strong>Total</strong></td>" +
            $"<td style=\"padding-top:10px;border-top:1px solid #e5def0;text-align:right\"><strong>EGP {order.TotalAmount:N2}</strong></td></tr></table>" +
            $"<p style=\"color:#6B5F7B;font-size:13px\">Delivery address: {WebUtility.HtmlEncode(order.Address)}</p>");
        await DeliverAsync(order.Customer.Email, $"ShopEase order #{order.OrderID} confirmed", body);
    }

    /// <summary>+ sendOrderStatusNotification(orderID, status) : void</summary>
    public async Task SendOrderStatusNotification(int orderId, string status)
    {
        var order = await _db.Orders.Include(o => o.Customer).FirstOrDefaultAsync(o => o.OrderID == orderId);
        if (order is null) return;
        var body = Wrap($"Order #{order.OrderID} update",
            $"<p>Hi {WebUtility.HtmlEncode(order.Customer.Name)}, the status of your order is now <strong>{WebUtility.HtmlEncode(status)}</strong>.</p>");
        await DeliverAsync(order.Customer.Email, $"ShopEase order #{order.OrderID}: {status}", body);
    }

    // ----- confirmation token (signed, expires after 2 days, nothing stored in the database) -----
    public string MakeToken(string email)
    {
        var expires = DateTimeOffset.UtcNow.AddDays(2).ToUnixTimeSeconds();
        var payload = $"{email}|{expires}";
        return Base64Url(Encoding.UTF8.GetBytes(payload)) + "." + Base64Url(Sign(payload));
    }

    public bool ValidateConfirmationToken(string token, out string email)
    {
        email = "";
        try
        {
            var parts = token.Split('.');
            if (parts.Length != 2) return false;
            var payload = Encoding.UTF8.GetString(FromBase64Url(parts[0]));
            if (!CryptographicOperations.FixedTimeEquals(Sign(payload), FromBase64Url(parts[1]))) return false;
            var fields = payload.Split('|');
            if (fields.Length != 2 || DateTimeOffset.UtcNow.ToUnixTimeSeconds() > long.Parse(fields[1])) return false;
            email = fields[0];
            return true;
        }
        catch { return false; }
    }

    private byte[] Sign(string payload)
    {
        var key = _config["Email:ConfirmationKey"] ?? "change-me-in-production";
        using var h = new HMACSHA256(Encoding.UTF8.GetBytes(key));
        return h.ComputeHash(Encoding.UTF8.GetBytes(payload));
    }

    private static string Base64Url(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    private static byte[] FromBase64Url(string s)
    {
        s = s.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
    }

    // ----- delivery -----
    private async Task DeliverAsync(string to, string subject, string html)
    {
        var host = _config["Email:Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host))
        {
            var dir = Path.Combine(_env.ContentRootPath, "App_Data", "outbox");
            Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid().ToString("N")[..6]}.html");
            await File.WriteAllTextAsync(file, $"<!-- To: {to} | Subject: {subject} -->\n{html}");
            _log.LogInformation("Email to {To} ({Subject}) saved to {File}", to, subject, file);
            return;
        }

        using var client = new SmtpClient(host, _config.GetValue("Email:Smtp:Port", 587))
        {
            EnableSsl = _config.GetValue("Email:Smtp:EnableSsl", true),
            Credentials = new NetworkCredential(_config["Email:Smtp:User"], _config["Email:Smtp:Password"])
        };
        using var msg = new MailMessage(_config["Email:From"] ?? "no-reply@shopease.local", to, subject, html) { IsBodyHtml = true };
        await client.SendMailAsync(msg);
    }

    private static string Wrap(string title, string inner) =>
        "<div style=\"font-family:Segoe UI,Arial,sans-serif;max-width:520px;margin:auto;padding:24px;color:#2A1B3D\">" +
        "<h2 style=\"margin:0 0 12px\">" + title + "</h2>" + inner +
        "<p style=\"margin-top:24px;color:#6B5F7B;font-size:12px\">ShopEase</p></div>";
}
