using Microsoft.EntityFrameworkCore;
using ShopEase.Data;
using ShopEase.Models;
using ShopEase.ViewModels;

namespace ShopEase.Services;

/// <summary>Admin operations: Manage Products and Inventory, Manage Categories, Update Order Status.</summary>
public class AdminService
{
    private const string DefaultImage = "/img/placeholder.svg";

    private readonly ShopEaseDbContext _db;
    private readonly EmailService _email;
    private readonly ILogger<AdminService> _log;

    public AdminService(ShopEaseDbContext db, EmailService email, ILogger<AdminService> log)
    {
        _db = db; _email = email; _log = log;
    }

    // ---------------- products and inventory ----------------

    public Task<List<Product>> GetProductsAsync() =>
        _db.Products.AsNoTracking().Include(p => p.Category).OrderBy(p => p.Name).ToListAsync();

    public Task<List<Category>> GetCategoriesAsync() =>
        _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    public Task<Product?> GetProductAsync(int id) => _db.Products.FirstOrDefaultAsync(p => p.ProductID == id);

    /// <summary>Admin.addProduct(name, price, categoryID, stockQty) — validate → save product and stock → rollback on failure.</summary>
    public async Task<ServiceResult> AddProductAsync(ProductFormViewModel m)
    {
        if (!await _db.Categories.AnyAsync(c => c.CategoryID == m.CategoryID))
            return new ServiceResult(false, "Choose a valid category.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var product = new Product
            {
                Name = m.Name.Trim(),
                Description = m.Description?.Trim() ?? "",
                Price = m.Price,
                ImageURL = string.IsNullOrWhiteSpace(m.ImageURL) ? DefaultImage : m.ImageURL.Trim(),
                CategoryID = m.CategoryID,
                StockQty = m.StockQty
            };
            _db.Products.Add(product);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return new ServiceResult(true, $"“{product.Name}” was added to the inventory.", product.ProductID);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();                       // rollbackTransaction → displayError
            _db.ChangeTracker.Clear();
            _log.LogError(ex, "Adding a product failed");
            return new ServiceResult(false, "The product could not be saved. Nothing was changed, please try again.");
        }
    }

    public async Task<ServiceResult> EditProductAsync(ProductFormViewModel m)
    {
        var product = await GetProductAsync(m.ProductID);
        if (product is null) return new ServiceResult(false, "Product not found.");
        if (!await _db.Categories.AnyAsync(c => c.CategoryID == m.CategoryID))
            return new ServiceResult(false, "Choose a valid category.");

        product.Name = m.Name.Trim();
        product.Description = m.Description?.Trim() ?? "";
        product.Price = m.Price;
        product.ImageURL = string.IsNullOrWhiteSpace(m.ImageURL) ? DefaultImage : m.ImageURL.Trim();
        product.CategoryID = m.CategoryID;
        await _db.SaveChangesAsync();
        return new ServiceResult(true, $"“{product.Name}” was updated.", product.ProductID);
    }

    /// <summary>Admin.updateProductStock(productID, newQty)</summary>
    public async Task<ServiceResult> UpdateProductStockAsync(int productId, int newQty)
    {
        var product = await GetProductAsync(productId);
        if (product is null) return new ServiceResult(false, "Product not found.");
        if (!product.UpdateStock(newQty)) return new ServiceResult(false, "Stock quantity cannot be negative.");
        await _db.SaveChangesAsync();
        return new ServiceResult(true, $"Stock of “{product.Name}” is now {product.StockQty}.", product.ProductID);
    }

    /// <summary>Admin.deleteProduct(productID) — products that appear in past orders cannot be deleted.</summary>
    public async Task<ServiceResult> DeleteProductAsync(int productId)
    {
        var product = await GetProductAsync(productId);
        if (product is null) return new ServiceResult(false, "Product not found.");
        if (await _db.OrderItems.AnyAsync(i => i.ProductID == productId))
            return new ServiceResult(false, $"“{product.Name}” appears in existing orders, so it cannot be deleted. Set its stock to 0 instead.");

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        return new ServiceResult(true, $"“{product.Name}” was deleted.");
    }

    // ---------------- categories ----------------

    public async Task<List<CategoryCard>> GetCategoryCardsAsync()
    {
        var categories = await GetCategoriesAsync();
        var counts = await _db.Products.GroupBy(p => p.CategoryID)
            .Select(g => new { CategoryID = g.Key, Count = g.Count() }).ToListAsync();
        return categories.Select(c => new CategoryCard
        {
            Category = c,
            ProductCount = counts.FirstOrDefault(x => x.CategoryID == c.CategoryID)?.Count ?? 0
        }).ToList();
    }

    public async Task<ServiceResult> AddCategoryAsync(string name)
    {
        name = name.Trim();
        if (await _db.Categories.AnyAsync(c => c.Name == name))
            return new ServiceResult(false, "A category with this name already exists.");
        var category = new Category { Name = name };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        return new ServiceResult(true, $"Category “{name}” was added.", category.CategoryID);
    }

    public async Task<ServiceResult> EditCategoryAsync(int id, string name)
    {
        name = name.Trim();
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.CategoryID == id);
        if (category is null) return new ServiceResult(false, "Category not found.");
        if (await _db.Categories.AnyAsync(c => c.Name == name && c.CategoryID != id))
            return new ServiceResult(false, "A category with this name already exists.");
        category.Name = name;
        await _db.SaveChangesAsync();
        return new ServiceResult(true, $"Category renamed to “{name}”.");
    }

    public Task<Category?> GetCategoryAsync(int id) => _db.Categories.FirstOrDefaultAsync(c => c.CategoryID == id);

    public async Task<ServiceResult> DeleteCategoryAsync(int id)
    {
        var category = await GetCategoryAsync(id);
        if (category is null) return new ServiceResult(false, "Category not found.");
        var count = await _db.Products.CountAsync(p => p.CategoryID == id);
        if (count > 0)
            return new ServiceResult(false, $"“{category.Name}” still has {count} product(s). Move or delete them first.");
        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        return new ServiceResult(true, $"Category “{category.Name}” was deleted.");
    }

    // ---------------- orders ----------------

    public Task<List<Order>> GetOrdersAsync() =>
        _db.Orders.AsNoTracking().Include(o => o.Customer).Include(o => o.Items).ThenInclude(i => i.Product)
            .OrderByDescending(o => o.OrderDate).ToListAsync();

    /// <summary>Admin.updateOrderStatus(orderID, newStatus) — invalid changes show the «extend» error.</summary>
    public async Task<ServiceResult> UpdateOrderStatusAsync(int orderId, string newStatus)
    {
        var order = await _db.Orders.Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.OrderID == orderId);
        if (order is null) return new ServiceResult(false, "Order not found.");

        var old = order.GetStatus();
        if (!order.UpdateStatus(newStatus))
            return new ServiceResult(false, $"Invalid status change: an order cannot move from “{old}” to “{newStatus}”.");

        await _db.SaveChangesAsync();
        try { await _email.SendOrderStatusNotification(order.OrderID, newStatus); }
        catch (Exception ex) { _log.LogWarning(ex, "Status email failed for order {Id}", orderId); }
        return new ServiceResult(true, $"Order #{order.OrderID} is now {newStatus}.");
    }

    public async Task<AdminDashboardViewModel> GetDashboardAsync() => new()
    {
        Products = await _db.Products.CountAsync(),
        Categories = await _db.Categories.CountAsync(),
        Orders = await _db.Orders.CountAsync(),
        PendingOrders = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Pending),
        OutOfStock = await _db.Products.CountAsync(p => p.StockQty == 0)
    };
}
