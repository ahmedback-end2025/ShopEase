using Microsoft.AspNetCore.Mvc;
using ShopEase.Services;

namespace ShopEase.Controllers;

public class CategoriesController : Controller
{
    private readonly CatalogService _catalog;
    public CategoriesController(CatalogService catalog) => _catalog = catalog;

    /// <summary>Categories page: category cards with real-time product counts.</summary>
    public async Task<IActionResult> Index() => View(await _catalog.GetCategoryCardsAsync());
}
