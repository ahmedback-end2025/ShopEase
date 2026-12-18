using System.Globalization;
using ShopEase.Models;

namespace ShopEase.Helpers;

public static class ViewHelpers
{
    public static string Egp(this decimal value) => "EGP " + value.ToString("N2", CultureInfo.InvariantCulture);

    public static string Image(this Product p) =>
        string.IsNullOrWhiteSpace(p.ImageURL) ? "/img/placeholder.svg" : p.ImageURL;

    /// <summary>The "person wearing it" picture, when the product has one (see ProductImages).</summary>
    public static string? Variant(this Product p) => ProductImages.Variant(p.ImageURL);

    /// <summary>CSS class used for the coloured status pill.</summary>
    public static string StatusClass(string status) => status switch
    {
        OrderStatus.Pending => "pill pill-pending",
        OrderStatus.Processing => "pill pill-processing",
        OrderStatus.Shipped => "pill pill-shipped",
        OrderStatus.Delivered => "pill pill-delivered",
        OrderStatus.Cancelled => "pill pill-cancelled",
        _ => "pill pill-return"
    };

    /// <summary>"Return Requested" becomes "return-requested" (used as a CSS class).</summary>
    public static string StatusSlug(string status) => status.ToLowerInvariant().Replace(' ', '-');

    public static string CategoryIcon(string name)
    {
        var n = name.ToLowerInvariant();
        if (n.Contains("electr")) return "🔌";
        if (n.Contains("fashion") || n.Contains("cloth")) return "👕";
        if (n.Contains("home") || n.Contains("kitchen")) return "🏠";
        if (n.Contains("beauty")) return "💄";
        if (n.Contains("sport")) return "⚽";
        if (n.Contains("book")) return "📚";
        return "🛍️";
    }

    /// <summary>Splits a product description into a short intro and "Key: Value" specification rows.</summary>
    public static (string intro, List<(string key, string value)> specs) ParseDescription(string? description)
    {
        var intro = new List<string>();
        var specs = new List<(string, string)>();
        foreach (var raw in (description ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var line = raw.Trim();
            var i = line.IndexOf(':');
            if (i > 0 && i < 30 && i < line.Length - 1) specs.Add((line[..i].Trim(), line[(i + 1)..].Trim()));
            else intro.Add(line);
        }
        return (string.Join(" ", intro), specs);
    }

    public static string StockLabel(int stock) => stock switch
    {
        <= 0 => "Out of stock",
        <= 5 => $"Only {stock} left",
        _ => "In stock"
    };

    public static string StockClass(int stock) => stock switch
    {
        <= 0 => "stock stock-out",
        <= 5 => "stock stock-low",
        _ => "stock stock-ok"
    };
}
