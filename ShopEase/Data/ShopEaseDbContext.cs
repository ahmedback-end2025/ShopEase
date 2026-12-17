using Microsoft.EntityFrameworkCore;
using ShopEase.Models;

namespace ShopEase.Data;

public class ShopEaseDbContext : DbContext
{
    public ShopEaseDbContext(DbContextOptions<ShopEaseDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PromoCode> PromoCodes => Set<PromoCode>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // all money columns: decimal(18,2)
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        // User -> Customer / Admin  (one table, "Role" discriminator column)
        b.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.HasDiscriminator<string>("Role")
             .HasValue<Customer>("Customer")
             .HasValue<Admin>("Admin");
        });

        // Customer 1 --- 1 Cart
        b.Entity<Customer>()
            .HasOne(c => c.Cart).WithOne(c => c.Customer)
            .HasForeignKey<Cart>(c => c.CustomerID)
            .OnDelete(DeleteBehavior.Cascade);

        // Category 1 --- * Product
        b.Entity<Category>().HasIndex(c => c.Name).IsUnique();
        b.Entity<Category>()
            .HasMany(c => c.Products).WithOne(p => p.Category)
            .HasForeignKey(p => p.CategoryID)
            .OnDelete(DeleteBehavior.Restrict);

        // stock is a concurrency token: two customers can never both buy the last item
        b.Entity<Product>().Property(p => p.StockQty).IsConcurrencyToken();

        // Cart 1 --- 0..* CartItem, CartItem 0..* --- 1 Product
        b.Entity<Cart>()
            .HasMany(c => c.Items).WithOne(i => i.Cart)
            .HasForeignKey(i => i.CartID)
            .OnDelete(DeleteBehavior.Cascade);
        b.Entity<CartItem>()
            .HasOne(i => i.Product).WithMany(p => p.CartItems)
            .HasForeignKey(i => i.ProductID)
            .OnDelete(DeleteBehavior.Cascade);

        // Customer 1 --- 0..* Order
        b.Entity<Order>()
            .HasOne(o => o.Customer).WithMany(c => c.Orders)
            .HasForeignKey(o => o.CustomerID)
            .OnDelete(DeleteBehavior.Restrict);

        // Order 0..* --- 0..1 PromoCode
        b.Entity<PromoCode>().Property(p => p.Code).HasMaxLength(40);
        b.Entity<Order>()
            .HasOne(o => o.Promo).WithMany()
            .HasForeignKey(o => o.AppliedPromoCode)
            .OnDelete(DeleteBehavior.SetNull);

        // Order 1 --- 1..* OrderItem, OrderItem 0..* --- 1 Product
        b.Entity<Order>()
            .HasMany(o => o.Items).WithOne(i => i.Order)
            .HasForeignKey(i => i.OrderID)
            .OnDelete(DeleteBehavior.Cascade);
        b.Entity<OrderItem>()
            .HasOne(i => i.Product).WithMany(p => p.OrderItems)
            .HasForeignKey(i => i.ProductID)
            .OnDelete(DeleteBehavior.Restrict);

        // Order 1 --- 1 Payment
        b.Entity<Order>()
            .HasOne(o => o.Payment).WithOne(p => p.Order)
            .HasForeignKey<Payment>(p => p.OrderID)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
