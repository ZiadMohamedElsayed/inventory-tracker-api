using System.Net.Http.Headers;
using System.Net.Http.Json;
using InventoryTrackerApi.Data;
using InventoryTrackerApi.Dtos;
using InventoryTrackerApi.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace InventoryTrackerApi.Tests;

/// <summary>
/// Boots the real API against a private SQLite in-memory database. Each
/// factory instance owns its connection, so every test gets an isolated
/// database without touching inventorytracker.db.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private const string TestJwtKey = "integration-test-signing-key-0123456789abcdef";

    private readonly SqliteConnection _connection;

    public ApiFactory()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        // Create the schema before the host starts, because Program seeds the
        // roles immediately after the application is built.
        var options = new DbContextOptionsBuilder<InventoryTrackerContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = new InventoryTrackerContext(options);
        context.Database.EnsureCreated();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = TestJwtKey,
                ["Jwt:Issuer"] = "InventoryTrackerApi",
                ["Jwt:Audience"] = "InventoryTrackerApi",
                ["Jwt:ExpiryMinutes"] = "60"
            });
        });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<InventoryTrackerContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<InventoryTrackerContext>>();
            services.RemoveAll<InventoryTrackerContext>();

            services.AddDbContext<InventoryTrackerContext>(options => options.UseSqlite(_connection));
        });
    }

    public async Task<HttpClient> CreateUserClientAsync(string? username = null)
    {
        username ??= $"user_{Guid.NewGuid():N}";
        await EnsureUserAsync(username, "User@1234", "User");
        return await LoginAsync(username, "User@1234");
    }

    public async Task<HttpClient> CreateAdminClientAsync(string? username = null)
    {
        username ??= $"admin_{Guid.NewGuid():N}";
        await EnsureUserAsync(username, "Admin@1234", "Admin");
        return await LoginAsync(username, "Admin@1234");
    }

    public async Task EnsureUserAsync(string username, string password, string role)
    {
        using var scope = Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = await userManager.FindByNameAsync(username);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = username,
                Email = $"{username}@example.com"
            };

            var created = await userManager.CreateAsync(user, password);
            Assert.True(created.Succeeded, Describe(created));
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var assigned = await userManager.AddToRoleAsync(user, role);
            Assert.True(assigned.Succeeded, Describe(assigned));
        }
    }

    public async Task<HttpClient> LoginAsync(string username, string password)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Username = username,
            Password = password
        });

        response.EnsureSuccessStatusCode();

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", auth!.Token);

        return client;
    }

    private static string Describe(IdentityResult result) =>
        string.Join("; ", result.Errors.Select(error => error.Description));

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
