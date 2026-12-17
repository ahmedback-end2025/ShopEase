using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopEase.Services;
using ShopEase.ViewModels;

namespace ShopEase.Areas.Admin.Controllers;

/// <summary>Manage Categories: Add Category, Edit Category, Delete Category.</summary>
[Area("Admin"), Authorize(Roles = "Admin")]
public class CategoriesController : Controller
{
    private readonly AdminService _admin;
    public CategoriesController(AdminService admin) => _admin = admin;

    public async Task<IActionResult> Index() => View(await _admin.GetCategoryCardsAsync());

    [HttpGet]
    public IActionResult Create() => View("Form", new CategoryFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _admin.AddCategoryAsync(model.Name);
            if (result.Success) { TempData["Success"] = result.Message; return RedirectToAction(nameof(Index)); }
            ModelState.AddModelError(nameof(model.Name), result.Message);
        }
        return View("Form", model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await _admin.GetCategoryAsync(id);
        return c is null ? NotFound() : View("Form", new CategoryFormViewModel { CategoryID = c.CategoryID, Name = c.Name });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(CategoryFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _admin.EditCategoryAsync(model.CategoryID, model.Name);
            if (result.Success) { TempData["Success"] = result.Message; return RedirectToAction(nameof(Index)); }
            ModelState.AddModelError(nameof(model.Name), result.Message);
        }
        return View("Form", model);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _admin.DeleteCategoryAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
