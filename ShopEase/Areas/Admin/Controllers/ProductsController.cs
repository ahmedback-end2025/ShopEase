using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopEase.Services;
using ShopEase.ViewModels;

namespace ShopEase.Areas.Admin.Controllers;

/// <summary>Manage Products and Inventory: Add Product, Edit Product, Delete Product, Update Stock Quantity.</summary>
[Area("Admin"), Authorize(Roles = "Admin")]
public class ProductsController : Controller
{
    private readonly AdminService _admin;
    public ProductsController(AdminService admin) => _admin = admin;

    /// <summary>openProductsAndInventory()</summary>
    public async Task<IActionResult> Index(int? highlight)
    {
        ViewData["Highlight"] = highlight;
        return View(await _admin.GetProductsAsync());
    }

    /// <summary>selectAddNewProduct()</summary>
    [HttpGet]
    public async Task<IActionResult> Create() =>
        View("Form", new ProductFormViewModel { Categories = await _admin.GetCategoriesAsync() });

    [HttpPost]
    public async Task<IActionResult> Create(ProductFormViewModel model)
    {
        if (ModelState.IsValid)                                    // validateProductData
        {
            var result = await _admin.AddProductAsync(model);
            if (result.Success)                                    // displayProductAddedConfirmation → viewNewProductInInventory
            {
                TempData["Success"] = result.Message;
                return RedirectToAction(nameof(Index), new { highlight = result.Id });
            }
            ModelState.AddModelError("", result.Message);          // displayError
        }
        model.Categories = await _admin.GetCategoriesAsync();      // displayValidationErrors
        return View("Form", model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var p = await _admin.GetProductAsync(id);
        if (p is null) return NotFound();
        return View("Form", new ProductFormViewModel
        {
            ProductID = p.ProductID, Name = p.Name, Description = p.Description, Price = p.Price,
            ImageURL = p.ImageURL, StockQty = p.StockQty, CategoryID = p.CategoryID,
            Categories = await _admin.GetCategoriesAsync()
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(ProductFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _admin.EditProductAsync(model);
            if (result.Success)
            {
                TempData["Success"] = result.Message;
                return RedirectToAction(nameof(Index), new { highlight = result.Id });
            }
            ModelState.AddModelError("", result.Message);
        }
        model.Categories = await _admin.GetCategoriesAsync();
        return View("Form", model);
    }

    [HttpPost]
    public async Task<IActionResult> UpdateStock(int id, int newQty)
    {
        var result = await _admin.UpdateProductStockAsync(id, newQty);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index), new { highlight = id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _admin.DeleteProductAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
