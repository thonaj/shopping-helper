using Microsoft.EntityFrameworkCore;
using ShoppingHelper.Api.Models;

namespace ShoppingHelper.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Store> Stores => Set<Store>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Price> Prices => Set<Price>();
    public DbSet<Category> Categories => Set<Category>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Store
        modelBuilder.Entity<Store>(entity =>
        {
            entity.HasIndex(s => s.Name).IsUnique();
        });

        // Category
        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasIndex(c => c.Name).IsUnique();
        });

        // Product
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasIndex(p => p.Name).IsUnique();
            entity.HasOne(p => p.Category)
                  .WithMany(c => c.Products)
                  .HasForeignKey(p => p.CategoryId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Price
        modelBuilder.Entity<Price>(entity =>
        {
            entity.HasIndex(p => new { p.StoreId, p.ProductId }).IsUnique();
            entity.HasOne(p => p.Store)
                  .WithMany(s => s.Prices)
                  .HasForeignKey(p => p.StoreId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(p => p.Product)
                  .WithMany(p => p.Prices)
                  .HasForeignKey(p => p.ProductId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
