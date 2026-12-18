using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopEase.Data;
using ShopEase.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddAntiforgery(options => options.HeaderName = "RequestVerificationToken");

// ---------- database (SQL Server) ----------
builder.Services.AddDbContext<ShopEaseDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// ---------- session (login attempts, applied coupon, "add after login") + cookie authentication ----------
builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.Name = "ShopEase.Auth";
    });
builder.Services.AddAuthorization();

// keep users logged in across container restarts when a keys folder is configured (Docker volume)
var keysPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(keysPath))
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keysPath)).SetApplicationName("ShopEase");

// ---------- application services ----------
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<PaymentGateway>();
builder.Services.AddScoped<LoginService>();
builder.Services.AddScoped<RegistrationService>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<AdminService>();

var app = builder.Build();
ShopEase.Helpers.ProductImages.Init(app.Environment.WebRootPath);

await InitializeDatabaseAsync(app);

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Home/Error");
app.UseStatusCodePagesWithReExecute("/Home/Status", "?code={0}");

if (app.Configuration.GetValue("Hosting:UseHttpsRedirection", true))
    app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(name: "areas", pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// Applies the EF Core migrations and seeds the demo data. In Docker the SQL Server container can take a
// little while to accept connections, so the first attempts are retried.
static async Task InitializeDatabaseAsync(WebApplication app)
{
    var log = app.Services.GetRequiredService<ILogger<Program>>();

    using (var check = app.Services.CreateScope())
    {
        var probe = check.ServiceProvider.GetRequiredService<ShopEaseDbContext>();
        if (!probe.Database.GetMigrations().Any())
            throw new InvalidOperationException(
                "No EF Core migration was found. Create the first one with:  Add-Migration InitialCreate  " +
                "(Visual Studio > Package Manager Console) or  dotnet ef migrations add InitialCreate, then run the app again.");
    }

    const int maxAttempts = 15;
    for (var attempt = 1; ; attempt++)
    {
        // a new scope = a new DbContext with an empty change tracker on every attempt
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopEaseDbContext>();
        try
        {
            await db.Database.MigrateAsync();
            await DbSeeder.SeedAsync(db, app.Configuration, log);
            log.LogInformation("Database is ready.");
            return;
        }
        catch (Exception ex) when (attempt < maxAttempts)
        {
            log.LogWarning("Database not ready yet (attempt {Attempt}/{Max}): {Message}", attempt, maxAttempts, ex.GetBaseException().Message);
            await Task.Delay(TimeSpan.FromSeconds(4));
        }
    }
}
