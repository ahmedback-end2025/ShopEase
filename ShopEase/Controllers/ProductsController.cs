using Microsoft.AspNetCore.Mvc;
using ShopEase.Services;
using ShopEase.ViewModels;

namespace ShopEase.Controllers;

public class ProductsController : Controller
{
    private readonly CatalogService _catalog;
    public ProductsController(CatalogService catalog) => _catalog = catalog;

    /// <summary>Product list (images, prices) with the category filter sidebar; also the search results page.</summary>
    public async Task<IActionResult> Index(int? categoryId, string? keyword)
    {
        var categories = await _catalog.GetCategoryCardsAsync();
        var model = new ProductListViewModel
        {
            Categories = categories,
            CategoryId = categoryId,
            Keyword = keyword?.Trim(),
            TotalProducts = categories.Sum(c => c.ProductCount),
            CategoryName = categories.FirstOrDefault(c => c.Category.CategoryID == categoryId)?.Category.Name,
            Products = await _catalog.SearchProductsAsync(categoryId, keyword)
        };
        return View(model);
    }

    /// <summary>Product details page (gallery, specifications, price).</summary>
    public async Task<IActionResult> Details(int id)
    {
        var product = await _catalog.GetProductAsync(id);
        return product is null ? NotFound() : View(product);
    }
}
