using Microsoft.EntityFrameworkCore;
using ShopEase.Data;
using ShopEase.Models;
using ShopEase.ViewModels;

namespace ShopEase.Services;

/// <summary>Browse / search / view product (Customer: browseCategories, selectCategory, searchProducts, selectProduct).</summary>
public class CatalogService
{
    private readonly ShopEaseDbContext _db;
    public CatalogService(ShopEaseDbContext db) => _db = db;

    /// <summary>Categories with real-time product counts.</summary>
    public async Task<List<CategoryCard>> GetCategoryCardsAsync()
    {
        var categories = await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        var counts = await _db.Products.GroupBy(p => p.CategoryID)
            .Select(g => new { CategoryID = g.Key, Count = g.Count() }).ToListAsync();
        return categories.Select(c => new CategoryCard
        {
            Category = c,
            ProductCount = counts.FirstOrDefault(x => x.CategoryID == c.CategoryID)?.Count ?? 0
        }).ToList();
    }

    /// <summary>+ searchProducts(keyword, filters) — by category and/or keyword.</summary>
    public async Task<List<Product>> SearchProductsAsync(int? categoryId, string? keyword)
    {
        var query = _db.Products.AsNoTracking().Include(p => p.Category).AsQueryable();
        if (categoryId.HasValue) query = query.Where(p => p.CategoryID == categoryId.Value);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim();
            query = query.Where(p => p.Name.Contains(k) || p.Description.Contains(k));
        }
        return await query.OrderBy(p => p.Name).ToListAsync();
    }

    /// <summary>+ getDetails()</summary>
    public Task<Product?> GetProductAsync(int id) =>
        _db.Products.AsNoTracking().Include(p => p.Category).FirstOrDefaultAsync(p => p.ProductID == id);

    public Task<List<Product>> GetLatestAsync(int count) =>
        _db.Products.AsNoTracking().Include(p => p.Category).OrderByDescending(p => p.ProductID).Take(count).ToListAsync();

    public Task<List<Product>> GetFeaturedAsync(int count) =>
        _db.Products.AsNoTracking().Include(p => p.Category).Where(p => p.StockQty > 0)
            .OrderByDescending(p => p.Price).Take(count).ToListAsync();

    public Task<List<PromoCode>> GetActivePromosAsync() =>
        _db.PromoCodes.AsNoTracking().Where(p => p.IsActive && p.ExpiryDate >= DateTime.UtcNow.Date).OrderBy(p => p.Code).ToListAsync();
}
