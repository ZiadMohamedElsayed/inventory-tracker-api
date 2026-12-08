using InventoryTrackerApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace InventoryTrackerApi.Data;

public class InventoryTrackerContext : IdentityDbContext<ApplicationUser>
{
    public InventoryTrackerContext(DbContextOptions<InventoryTrackerContext> options) : base(options) { }

    public DbSet<InventoryItem> InventoryItems { get; set; }
    public DbSet<Order> Orders { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Deleting an order must release its items back to inventory rather
        // than fail on the foreign key. This is enforced by the database so it
        // also applies to ExecuteDeleteAsync, which bypasses the change tracker.
        builder.Entity<InventoryItem>()
            .HasOne<Order>()
            .WithMany(o => o.Items)
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
