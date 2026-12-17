using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ShopEase.Services;
using ShopEase.ViewModels;

namespace ShopEase.Controllers;

public class HomeController : Controller
{
    private readonly CatalogService _catalog;
    public HomeController(CatalogService catalog) => _catalog = catalog;

    /// <summary>Home page: banners, featured categories, search bar, cart badge.</summary>
    public async Task<IActionResult> Index()
    {
        var model = new HomeViewModel
        {
            Categories = await _catalog.GetCategoryCardsAsync(),
            Featured = await _catalog.GetFeaturedAsync(3),
            Latest = await _catalog.GetLatestAsync(8),
            Promos = await _catalog.GetActivePromosAsync()
        };
        return View(model);
    }

    [Route("Home/Status")]
    public IActionResult Status(int code = 500)
    {
        Response.StatusCode = code;
        ViewData["Code"] = code;
        return View("Status");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        ViewData["Code"] = 500;
        return View("Status");
    }
}
