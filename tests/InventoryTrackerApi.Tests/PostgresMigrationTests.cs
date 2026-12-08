using InventoryTrackerApi.Data;
using Microsoft.EntityFrameworkCore;

namespace InventoryTrackerApi.Tests;

/// <summary>
/// Verifies that the EF Core migrations apply cleanly to PostgreSQL. The test
/// is opt-in: it runs only when <c>TEST_POSTGRES_CONNECTION</c> is set (CI sets
/// it), so the normal suite still needs no external services.
/// </summary>
public class PostgresMigrationTests
{
    [Fact]
    public async Task Migrations_apply_to_postgres()
    {
        var connectionString = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return;
        }

        var options = new DbContextOptionsBuilder<InventoryTrackerContext>()
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .Options;

        await using var context = new InventoryTrackerContext(options);

        await context.Database.EnsureDeletedAsync();
        await context.Database.MigrateAsync();

        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
        Assert.True(await context.Database.CanConnectAsync());

        // These queries only succeed if the migration created the snake_case
        // tables the model expects (orders, inventory_items, AspNetUsers).
        Assert.Equal(0, await context.Orders.CountAsync());
        Assert.Equal(0, await context.InventoryItems.CountAsync());
        Assert.Equal(0, await context.Users.CountAsync());

        await context.Database.EnsureDeletedAsync();
    }
}
