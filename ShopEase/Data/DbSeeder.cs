using Microsoft.EntityFrameworkCore;
using ShopEase.Models;

namespace ShopEase.Data;

/// <summary>Demo data so the store is not empty on first run. Runs only when the Users table is empty.</summary>
public static class DbSeeder
{
    /// <summary>Creates the admin account from configuration, then the demo catalog on an empty database.</summary>
    public static async Task SeedAsync(ShopEaseDbContext db, IConfiguration config, ILogger log)
    {
        await EnsureAdminAsync(db, config, log);
        await RepairLegacyDemoDataAsync(db, log);
        await SeedDemoDataAsync(db, config);
    }

    /// <summary>The first admin cannot register through the site (registration always creates a Customer),
    /// so the admin account comes from configuration: Seed:AdminEmail / Seed:AdminPassword / Seed:AdminName.</summary>
    private static async Task EnsureAdminAsync(ShopEaseDbContext db, IConfiguration config, ILogger log)
    {
        var email = config["Seed:AdminEmail"]?.Trim().ToLowerInvariant();
        var password = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            log.LogWarning("Seed:AdminEmail / Seed:AdminPassword are not configured, so no admin account was created.");
            return;
        }

        var existing = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (existing is Admin) return;
        if (existing is not null)
        {
            log.LogWarning("{Email} is already registered as a Customer, so it cannot be made an admin automatically. " +
                           "Delete that user row (or use another email in Seed:AdminEmail) and restart.", email);
            return;
        }

        db.Users.Add(new Admin
        {
            Name = config["Seed:AdminName"] ?? "Store Admin",
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            EmployeeCode = "EMP-001"
        });
        await db.SaveChangesAsync();
        log.LogInformation("Admin account {Email} created.", email);
    }

    private static readonly string[] LegacyCategoryNames =
        { "Electronics", "Fashion", "Home & Kitchen", "Beauty", "Sports & Outdoors", "Books" };

    /// <summary>An earlier version of this project seeded demo products whose pictures were .svg files in /img/products.
    /// Those files no longer exist, so a database created back then would show no product pictures at all.
    /// This removes those demo products (the ones never ordered) and their now-empty demo categories so the new
    /// catalog with real photos is seeded. Products that already appear in orders are kept with the placeholder image.</summary>
    private static async Task RepairLegacyDemoDataAsync(ShopEaseDbContext db, ILogger log)
    {
        var legacy = await db.Products
            .Where(p => p.ImageURL.StartsWith("/img/products/") && p.ImageURL.EndsWith(".svg"))
            .ToListAsync();
        if (legacy.Count == 0) return;

        var ordered = await db.OrderItems.Select(i => i.ProductID).Distinct().ToListAsync();
        foreach (var p in legacy)
        {
            if (ordered.Contains(p.ProductID)) p.ImageURL = "/img/placeholder.svg";
            else db.Products.Remove(p);
        }
        await db.SaveChangesAsync();

        var usedCategoryIds = await db.Products.Select(p => p.CategoryID).Distinct().ToListAsync();
        var emptyLegacy = await db.Categories
            .Where(c => LegacyCategoryNames.Contains(c.Name) && !usedCategoryIds.Contains(c.CategoryID))
            .ToListAsync();
        if (emptyLegacy.Count > 0)
        {
            db.Categories.RemoveRange(emptyLegacy);
            await db.SaveChangesAsync();
        }
        log.LogInformation("Replaced {Count} old demo products (their pictures no longer exist) with the new catalog.", legacy.Count);
    }

    private static async Task SeedDemoDataAsync(ShopEaseDbContext db, IConfiguration config)
    {
        if (await db.Products.AnyAsync()) return;

        var demoEmail = config["Seed:DemoCustomerEmail"]?.Trim().ToLowerInvariant();
        var demoPassword = config["Seed:DemoCustomerPassword"];
        if (!string.IsNullOrWhiteSpace(demoEmail) && !string.IsNullOrEmpty(demoPassword)
            && !await db.Users.AnyAsync(u => u.Email == demoEmail))
        {
            db.Users.Add(new Customer
            {
                Name = "Demo Customer",
                Email = demoEmail,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(demoPassword),
                ShippingAddress = "12 Nile Street, Cairo"
            });
        }

        var newCategories = new List<Category>();
        async Task<Category> Cat(string name)
        {
            var existing = await db.Categories.FirstOrDefaultAsync(c => c.Name == name);
            if (existing is not null) return existing;
            var created = new Category { Name = name };
            newCategories.Add(created);
            return created;
        }
        var coats = await Cat("Jackets & Coats");
        var tops = await Cat("Tops & Hoodies");
        var bags = await Cat("Bags");
        var footwear = await Cat("Footwear");
        var accessories = await Cat("Accessories");
        var home = await Cat("Home");
        db.Categories.AddRange(newCategories);

        // image = file name (without extension) in wwwroot/img/products. When a "<name>-variant.webp" file exists
        // it is shown on hover / as the second gallery picture (see ProductImages) — no extra database column.
        Product P(string name, decimal price, int stock, string image, Category c, string desc) => new()
        {
            Name = name, Price = price, StockQty = stock, Category = c,
            ImageURL = $"/img/products/{image}.webp", Description = desc
        };

        db.Products.AddRange(
            P("Light Grey Linen Blazer", 3200, 12, "product-m-1", coats,
              "A relaxed, unstructured blazer for warm days.\nMaterial: Linen blend\nFit: Regular\nLining: Half lined\nCare: Dry clean"),
            P("Mustard Wool Overcoat", 5400, 7, "product-m-2", coats,
              "A statement overcoat in warm mustard wool.\nMaterial: 80% wool, 20% polyamide\nFit: Regular\nLength: Mid-thigh\nCare: Dry clean"),
            P("Charcoal Slim Blazer", 3600, 15, "product-m-3", coats,
              "A sharp, slim-cut blazer that works with a tee or a shirt.\nMaterial: Wool blend\nFit: Slim\nLining: Fully lined\nCare: Dry clean"),
            P("Tan Utility Coat", 4800, 9, "product-m-4", coats,
              "Roomy utility coat with a button front and a soft collar.\nMaterial: Cotton twill\nFit: Relaxed\nPockets: 4\nCare: Machine wash cold"),
            P("Beige Wool Coat", 5200, 5, "product-m-5", coats,
              "A timeless single-breasted coat in soft beige.\nMaterial: Wool blend\nFit: Regular\nLining: Satin\nCare: Dry clean"),
            P("Suede Shearling Jacket", 6900, 4, "product-m-6", coats,
              "Warm suede jacket with a fluffy shearling collar.\nMaterial: Suede with faux shearling\nFit: Regular\nClosure: Button front\nCare: Specialist clean"),
            P("Brown Corduroy Blazer", 3900, 10, "product-m-7", coats,
              "Soft corduroy blazer with contrast collar.\nMaterial: Cotton corduroy\nFit: Regular\nLining: Half lined\nCare: Dry clean"),
            P("Houndstooth Blazer", 4300, 8, "product-m-8", coats,
              "Classic houndstooth pattern, tailored through the waist.\nMaterial: Wool blend\nFit: Tailored\nLining: Fully lined\nCare: Dry clean"),
            P("Classic Denim Jacket", 2100, 18, "product-7", coats,
              "A light-wash denim jacket that goes with everything.\nMaterial: 100% cotton denim\nFit: Regular\nWash: Light\nCare: Machine wash cold"),

            P("Navy Polo Shirt", 650, 40, "product-10", tops,
              "Breathable piqué polo with a two-button placket.\nMaterial: Cotton piqué\nFit: Regular\nColor: Navy\nCare: Machine wash"),
            P("Grey Pullover Hoodie", 1100, 25, "product-4", tops,
              "Heavyweight fleece hoodie with a roomy hood and kangaroo pocket.\nMaterial: Cotton fleece\nFit: Relaxed\nColor: Heather grey\nCare: Machine wash cold"),

            P("Orange Leather Tote Backpack", 2400, 6, "product-1", bags,
              "A tote that turns into a backpack with removable straps.\nMaterial: Faux leather\nCapacity: 18 L\nCarry: Hand, shoulder or back\nColor: Orange"),
            P("Urban Travel Backpack", 1500, 20, "product-6", bags,
              "Water-resistant backpack with a padded laptop compartment.\nMaterial: Polyester\nCapacity: 25 L\nLaptop sleeve: up to 15.6\"\nColor: Graphite"),
            P("Canvas Tote Bag", 480, 45, "product-9", bags,
              "Sturdy canvas tote with a contrast base.\nMaterial: Cotton canvas\nCapacity: 15 L\nHandle drop: 28 cm\nColor: Natural and black"),
            P("Tan Leather Handbag", 3100, 3, "product-details-1", bags,
              "Structured handbag with a detachable strap.\nMaterial: Grained leather\nCompartments: 2 main, 1 zip\nStrap: Detachable\nColor: Tan"),

            P("Grey Running Sneakers", 1800, 14, "product-11", footwear,
              "Lightweight trainers with a cushioned sole.\nUpper: Breathable mesh\nSole: Rubber with foam midsole\nUse: Running and daily wear\nColor: Grey and yellow"),
            P("White Mesh Sneakers", 1900, 11, "product-12", footwear,
              "Airy knit upper with a bouncy air-cushion heel.\nUpper: Knit mesh\nSole: Air cushion\nUse: Daily wear\nColor: White"),
            P("Black High-Top Sneakers", 1400, 0, "product-8", footwear,
              "Classic high-tops in black leather with a white toe cap.\nUpper: Leather\nSole: Vulcanised rubber\nClosure: Lace-up\nColor: Black"),

            P("Round Tinted Sunglasses", 700, 30, "product-3", accessories,
              "Round frames with gradient tinted lenses.\nLens: Gradient tint\nProtection: UV400\nFrame: Acetate\nColor: Tortoise"),

            P("Wooden Lounge Chair", 4500, 5, "product-2", home,
              "Mid-century style lounge chair with a cushioned seat.\nFrame: Solid wood\nSeat: Foam cushion\nHeight: 82 cm\nColor: Walnut and cream")
        );

        var promos = new[]
        {
            new PromoCode { Code = "WELCOME10", DiscountPercent = 10, ExpiryDate = DateTime.UtcNow.AddYears(1), IsActive = true },
            new PromoCode { Code = "SAVE50", DiscountAmount = 50, ExpiryDate = DateTime.UtcNow.AddMonths(6), IsActive = true }
        };
        foreach (var promo in promos)
            if (!await db.PromoCodes.AnyAsync(x => x.Code == promo.Code))   // already there from an earlier run: skip it
                db.PromoCodes.Add(promo);

        await db.SaveChangesAsync();
    }
}
