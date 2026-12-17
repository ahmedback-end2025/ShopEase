using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using ShopEase.Services;

namespace ShopEase.Components;

/// <summary>The cart badge shown in the header on every page.</summary>
public class CartBadgeViewComponent : ViewComponent
{
    private readonly CartService _carts;
    public CartBadgeViewComponent(CartService carts) => _carts = carts;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var count = 0;
        var id = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (UserClaimsPrincipal.IsInRole("Customer") && int.TryParse(id, out var customerId))
            count = await _carts.CountAsync(customerId);
        return View(count);
    }
}
