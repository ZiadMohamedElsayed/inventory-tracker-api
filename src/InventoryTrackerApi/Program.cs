using InventoryTrackerApi.Data;
using InventoryTrackerApi.Models;
using InventoryTrackerApi.Services;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddScoped<ITokenService, TokenService>();

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});

builder.Services.AddDbContext<InventoryTrackerContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("InventoryTrackerApi"))
    .UseSnakeCaseNamingConvention());

builder.Services.AddIdentityCore<ApplicationUser>()
    .AddRoles<IdentityRole>()
    .AddSignInManager()
    .AddEntityFrameworkStores<InventoryTrackerContext>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT key is not configured."))),
        ClockSkew = TimeSpan.FromSeconds(30)
    };
});
builder.Services.AddAuthorization();

builder.Services.AddMemoryCache();

var app = builder.Build();

// Containers enable this so a fresh database gets the schema on first start.
// Local development keeps using `dotnet ef database update`.
if (builder.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using (var scope = app.Services.CreateScope())
    {
        var context = scope.ServiceProvider.GetRequiredService<InventoryTrackerContext>();
        await context.Database.MigrateAsync();
    }
}

using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    foreach (var role in new[] { "Admin", "User" })
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            var result = await roleManager.CreateAsync(new IdentityRole(role));
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"Could not create role '{role}': " +
                    string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }
    
    // Optionally bootstrap an admin account from configuration. This creates
    // the user if it does not exist, so it works on a fresh database without
    // requiring a registration followed by a restart. Disabled by default.
    if (builder.Configuration.GetValue<bool>("Seed:Admin:Enabled"))
    {
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var userName = builder.Configuration["Seed:Admin:UserName"] ?? "admin";
        var password = builder.Configuration["Seed:Admin:Password"]
            ?? throw new InvalidOperationException(
                "Seed:Admin:Password is required when Seed:Admin:Enabled is true.");
        var email = builder.Configuration["Seed:Admin:Email"] ?? $"{userName}@example.com";

        var admin = await userManager.FindByNameAsync(userName);
        if (admin is null)
        {
            admin = new ApplicationUser { UserName = userName, Email = email };
            var created = await userManager.CreateAsync(admin, password);
            if (!created.Succeeded)
                throw new InvalidOperationException(
                    $"Could not create admin user '{userName}': " +
                    string.Join("; ", created.Errors.Select(e => e.Description)));
        }

        if (!await userManager.IsInRoleAsync(admin, "Admin"))
            await userManager.AddToRoleAsync(admin, "Admin");
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();

app.UseResponseCompression();
app.UseHttpsRedirection();

app.MapControllers();

app.Run();

// Exposes the implicit top-level Program class to the integration test project.
public partial class Program { }
