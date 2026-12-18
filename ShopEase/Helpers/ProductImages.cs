using System.Collections.Concurrent;

namespace ShopEase.Helpers;

/// <summary>The theme shows a second picture (a person wearing the item) when you hover a product.
/// The Product class has a single ImageURL, so that picture is found by naming convention:
/// for /img/products/product-4.webp it is /img/products/product-4-variant.webp, if that file exists.</summary>
public static class ProductImages
{
    private static string? _webRoot;
    private static readonly ConcurrentDictionary<string, string?> Cache = new();

    public static void Init(string? webRootPath) => _webRoot = webRootPath;

    public static string? Variant(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl) || _webRoot is null || !imageUrl.StartsWith('/')) return null;
        return Cache.GetOrAdd(imageUrl, url =>
        {
            var ext = Path.GetExtension(url);
            if (string.IsNullOrEmpty(ext)) return null;
            var variant = url[..^ext.Length] + "-variant" + ext;
            var path = Path.Combine(_webRoot, variant.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            return File.Exists(path) ? variant : null;
        });
    }
}
