using InventoryManagement.Api.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Api.Persistence
{
    public class InventoryManagementDbContext(DbContextOptions<InventoryManagementDbContext> options) : DbContext(options)
    {
        public DbSet<WarehouseRow> Warehouses { get; set; }
        public DbSet<StockItemRow> StockItems { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<WarehouseRow>(entity =>
            {
                entity.HasKey(w => w.Id);
                entity.Property(w => w.Name).IsRequired().HasMaxLength(200);

                entity.HasMany(w => w.StockItems)
                      .WithOne(s => s.Warehouse)
                      .HasForeignKey(s => s.WarehouseId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<StockItemRow>(entity =>
            {
                entity.HasKey(s => s.Id);
                entity.Property(s => s.SKU).IsRequired().HasMaxLength(100);
                entity.Property(s => s.Name).IsRequired().HasMaxLength(200);
                entity.Property(s => s.Description).HasMaxLength(1000);
                entity.Property(s => s.Price).HasPrecision(18, 2);
                entity.Property(s => s.Status).HasConversion<string>().HasMaxLength(50);
            });
        }
    }
}