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

    private static async Task SeedDemoDataAsync(ShopEaseDbContext db, IConfiguration config)
    {
        if (await db.Categories.AnyAsync() || await db.Products.AnyAsync()) return;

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

        Category Cat(string name) => new() { Name = name };
        var electronics = Cat("Electronics");
        var fashion = Cat("Fashion");
        var home = Cat("Home & Kitchen");
        var beauty = Cat("Beauty");
        var sports = Cat("Sports & Outdoors");
        var books = Cat("Books");
        db.Categories.AddRange(electronics, fashion, home, beauty, sports, books);

        Product P(string name, decimal price, int stock, string slug, Category c, string desc) => new()
        {
            Name = name, Price = price, StockQty = stock, Category = c,
            ImageURL = $"/img/products/{slug}.svg", Description = desc
        };

        db.Products.AddRange(
            P("Wireless Noise-Cancelling Headphones", 2499, 15, "headphones", electronics,
              "Over-ear headphones with active noise cancelling and a soft-touch headband.\nBattery life: 30 hours\nConnectivity: Bluetooth 5.3\nWeight: 250 g\nWarranty: 2 years"),
            P("Smart Watch Series 5", 3199, 8, "smartwatch", electronics,
              "Track workouts, sleep and notifications from your wrist.\nDisplay: 1.4\" AMOLED\nBattery life: 7 days\nWater resistance: 5 ATM\nWarranty: 1 year"),
            P("Portable Bluetooth Speaker", 899, 25, "speaker", electronics,
              "Pocket-sized speaker with deep bass and a splash-proof body.\nPlaytime: 12 hours\nConnectivity: Bluetooth 5.0\nWater resistance: IPX6"),

            P("Classic Denim Jacket", 1250, 12, "denim-jacket", fashion,
              "A mid-weight denim jacket that goes with everything.\nMaterial: 100% cotton\nFit: Regular\nCare: Machine wash cold"),
            P("Canvas Backpack", 690, 30, "backpack", fashion,
              "Roomy daily backpack with a padded laptop sleeve.\nMaterial: Waxed canvas\nCapacity: 22 L\nLaptop sleeve: up to 15\""),
            P("Aviator Sunglasses", 520, 0, "sunglasses", fashion,
              "Lightweight metal frame with UV400 polarised lenses.\nLens: Polarised\nProtection: UV400\nFrame: Metal"),

            P("Ceramic Coffee Mug Set", 320, 40, "mugs", home,
              "Set of four hand-glazed mugs, dishwasher safe.\nPieces: 4\nCapacity: 350 ml each\nMaterial: Stoneware"),
            P("Non-Stick Frying Pan", 540, 18, "frying-pan", home,
              "Even heating, easy to clean, works on every hob.\nDiameter: 28 cm\nCoating: Ceramic non-stick\nInduction: Yes"),
            P("Aroma Table Lamp", 760, 3, "lamp", home,
              "Warm ambient light with a dimmable touch base.\nBulb: LED, 8 W\nHeight: 38 cm\nCable: 1.5 m"),

            P("Hydrating Face Cream", 380, 22, "face-cream", beauty,
              "Daily moisturiser with hyaluronic acid and vitamin E.\nVolume: 50 ml\nSkin type: All\nFragrance: Free"),
            P("Rose Eau de Parfum", 1450, 10, "perfume", beauty,
              "Fresh rose with a warm amber base.\nVolume: 75 ml\nConcentration: Eau de Parfum\nLongevity: 6-8 hours"),
            P("Bamboo Hair Brush", 140, 50, "hair-brush", beauty,
              "Gentle on the scalp and made from sustainable bamboo.\nMaterial: Bamboo and nylon\nLength: 22 cm"),

            P("Non-Slip Yoga Mat", 410, 35, "yoga-mat", sports,
              "Cushioned mat with a grippy surface and carry strap.\nThickness: 6 mm\nLength: 183 cm\nMaterial: TPE"),
            P("Adjustable Dumbbell Set", 1800, 6, "dumbbells", sports,
              "Two dumbbells that adjust from 2 kg to 20 kg each.\nWeight range: 2-20 kg\nGrip: Knurled steel\nCase: Included"),
            P("Insulated Water Bottle", 260, 60, "water-bottle", sports,
              "Keeps drinks cold for 24 hours or hot for 12.\nCapacity: 750 ml\nMaterial: Stainless steel\nLid: Leak-proof"),

            P("The Pragmatic Programmer", 650, 14, "book-pragmatic", books,
              "Classic advice for working developers.\nPages: 352\nLanguage: English\nFormat: Paperback"),
            P("Clean Architecture", 590, 9, "book-architecture", books,
              "A craftsman's guide to software structure and design.\nPages: 432\nLanguage: English\nFormat: Paperback"),
            P("Designing Data-Intensive Applications", 900, 5, "book-data", books,
              "The big ideas behind reliable, scalable systems.\nPages: 616\nLanguage: English\nFormat: Paperback")
        );

        db.PromoCodes.AddRange(
            new PromoCode { Code = "WELCOME10", DiscountPercent = 10, ExpiryDate = DateTime.UtcNow.AddYears(1), IsActive = true },
            new PromoCode { Code = "SAVE50", DiscountAmount = 50, ExpiryDate = DateTime.UtcNow.AddMonths(6), IsActive = true });

        await db.SaveChangesAsync();
    }
}
