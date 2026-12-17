using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopEase.Services;

namespace ShopEase.Areas.Admin.Controllers;

/// <summary>Update Order Status (with «extend» Show Invalid Status Change Error).</summary>
[Area("Admin"), Authorize(Roles = "Admin")]
public class OrdersController : Controller
{
    private readonly AdminService _admin;
    public OrdersController(AdminService admin) => _admin = admin;

    public async Task<IActionResult> Index(int? highlight)
    {
        ViewData["Highlight"] = highlight;
        return View(await _admin.GetOrdersAsync());
    }

    [HttpPost]
    public async Task<IActionResult> UpdateStatus(int id, string newStatus)
    {
        var result = await _admin.UpdateOrderStatusAsync(id, newStatus);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index), new { highlight = id });
    }
}
