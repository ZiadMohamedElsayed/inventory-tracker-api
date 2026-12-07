using InventoryTrackerApi.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryTrackerApi.Data;

public class InventoryTrackerContext : DbContext
{
    public InventoryTrackerContext(DbContextOptions<InventoryTrackerContext> options) : base(options) { }

    public DbSet<InventoryItem> InventoryItems { get; set; }
    public DbSet<Order> Orders { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>()
            .HasMany(o => o.Items)
            .WithOne()
            .HasForeignKey(i => i.OrderId)
            // Deleting an order releases its stock items instead of deleting them
            // or leaving rows that point at a missing order.
            .OnDelete(DeleteBehavior.SetNull);
    }
}
