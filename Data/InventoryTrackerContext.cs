using InventoryTrackerApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace InventoryTrackerApi.Data;

public class InventoryTrackerContext : IdentityDbContext<ApplicationUser>
{
    public InventoryTrackerContext(DbContextOptions<InventoryTrackerContext> options) : base(options) { }

    public DbSet<InventoryItem> InventoryItems { get; set; }
    public DbSet<Order> Orders { get; set; }
}
