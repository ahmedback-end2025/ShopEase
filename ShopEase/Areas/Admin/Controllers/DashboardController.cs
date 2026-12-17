using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopEase.Services;

namespace ShopEase.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly AdminService _admin;
    public DashboardController(AdminService admin) => _admin = admin;

    /// <summary>displayAdminDashboard</summary>
    public async Task<IActionResult> Index() => View(await _admin.GetDashboardAsync());
}
