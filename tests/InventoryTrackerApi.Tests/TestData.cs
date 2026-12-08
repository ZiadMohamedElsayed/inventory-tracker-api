using InventoryTrackerApi.Dtos;

namespace InventoryTrackerApi.Tests;

internal static class TestData
{
    public static string UniqueUsername(string prefix) => $"{prefix}_{Guid.NewGuid():N}";

    public static CreateOrderRequest NewOrder(string customerName = "John Doe") => new()
    {
        CustomerName = customerName,
        Items =
        {
            new NewOrderItem { Name = "Item A", Quantity = 1, Location = "Aisle 1" },
            new NewOrderItem { Name = "Item B", Quantity = 2, Location = "Aisle 2" }
        }
    };
}
