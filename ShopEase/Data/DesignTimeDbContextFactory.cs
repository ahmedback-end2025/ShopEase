using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ShopEase.Data;

/// <summary>
/// Used ONLY by the EF Core tools (Add-Migration / Update-Database / dotnet ef) so they never have to
/// start the whole web app. It reads the same appsettings / environment variables as the app.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ShopEaseDbContext>
{
    public ShopEaseDbContext CreateDbContext(string[] args)
    {
        var env = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
        var config = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{env}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var cs = config.GetConnectionString("Default")
                 ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");

        var options = new DbContextOptionsBuilder<ShopEaseDbContext>().UseSqlServer(cs).Options;
        return new ShopEaseDbContext(options);
    }
}
