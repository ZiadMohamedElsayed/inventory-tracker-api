using System.Net;
using System.Net.Http.Json;
using InventoryTrackerApi.Dtos;
using static InventoryTrackerApi.Tests.TestData;

namespace InventoryTrackerApi.Tests;

public class OrderEndpointsTests
{
    [Fact]
    public async Task CreateOrder_WithNewItems_CreatesOrderAndInventoryRows()
    {
        using var factory = new ApiFactory();
        using var client = await factory.CreateUserClientAsync();

        var response = await client.PostAsJsonAsync("/api/orders", NewOrder());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var order = await response.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.NotNull(order);
        Assert.True(order!.OrderId > 0);
        Assert.Equal(2, order.Items.Count);

        var inventory = await client.GetFromJsonAsync<PagedResult<InventoryItemResponse>>(
            "/api/inventory?page=1&pageSize=50");
        Assert.NotNull(inventory);
        Assert.Equal(2, inventory!.TotalCount);
        Assert.All(inventory.Items, item => Assert.Equal(order.OrderId, item.OrderId));
    }

    [Fact]
    public async Task CreateOrder_WithExistingItemId_ReturnsBadRequest()
    {
        using var factory = new ApiFactory();
        using var client = await factory.CreateUserClientAsync();

        var inventoryResponse = await client.PostAsJsonAsync("/api/inventory", new CreateInventoryItemRequest
        {
            Name = "Existing",
            Quantity = 1,
            Location = "Warehouse A"
        });
        var existing = await inventoryResponse.Content.ReadFromJsonAsync<InventoryItemResponse>();
        Assert.NotNull(existing);

        var order = NewOrder();
        order.Items[0].ItemId = existing!.ItemId;

        var response = await client.PostAsJsonAsync("/api/orders", order);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        // The rejected order must not create anything.
        var orders = await client.GetFromJsonAsync<PagedResult<OrderResponse>>(
            "/api/orders?page=1&pageSize=10");
        Assert.NotNull(orders);
        Assert.Equal(0, orders!.TotalCount);
    }

    [Fact]
    public async Task GetOrder_ReturnsOrderWithItems()
    {
        using var factory = new ApiFactory();
        using var client = await factory.CreateUserClientAsync();

        var created = await CreateOrderAsync(client, "Acme");

        var order = await client.GetFromJsonAsync<OrderResponse>($"/api/orders/{created.OrderId}");

        Assert.NotNull(order);
        Assert.Equal("Acme", order!.CustomerName);
        Assert.Equal(2, order.Items.Count);
        Assert.Contains(order.Items, item => item.Name == "Item A");
    }

    [Fact]
    public async Task GetOrder_WithUnknownId_ReturnsNotFound()
    {
        using var factory = new ApiFactory();
        using var client = await factory.CreateUserClientAsync();

        var response = await client.GetAsync("/api/orders/9999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ListOrders_ReturnsOrdersWithTheirItems()
    {
        using var factory = new ApiFactory();
        using var client = await factory.CreateUserClientAsync();

        await CreateOrderAsync(client, "First");
        await CreateOrderAsync(client, "Second");

        var result = await client.GetFromJsonAsync<PagedResult<OrderResponse>>(
            "/api/orders?page=1&pageSize=10");

        Assert.NotNull(result);
        Assert.Equal(2, result!.TotalCount);
        Assert.All(result.Items, order => Assert.Equal(2, order.Items.Count));
    }

    [Fact]
    public async Task DeleteOrder_AsRegularUser_ReturnsForbidden()
    {
        using var factory = new ApiFactory();
        using var client = await factory.CreateUserClientAsync();

        var order = await CreateOrderAsync(client);

        var response = await client.DeleteAsync($"/api/orders/{order.OrderId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var stillThere = await client.GetAsync($"/api/orders/{order.OrderId}");
        Assert.Equal(HttpStatusCode.OK, stillThere.StatusCode);
    }

    [Fact]
    public async Task DeleteOrder_AsAdmin_ReleasesItemsBackToInventory()
    {
        using var factory = new ApiFactory();
        using var client = await factory.CreateAdminClientAsync();

        var order = await CreateOrderAsync(client);
        var itemIds = order.Items.Select(item => item.ItemId).ToList();

        var deleted = await client.DeleteAsync($"/api/orders/{order.OrderId}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        // The order is gone...
        var orderResponse = await client.GetAsync($"/api/orders/{order.OrderId}");
        Assert.Equal(HttpStatusCode.NotFound, orderResponse.StatusCode);

        // ...but its items remain in inventory, detached from the order.
        foreach (var itemId in itemIds)
        {
            var item = await client.GetFromJsonAsync<InventoryItemResponse>(
                $"/api/inventory/{itemId}");
            Assert.NotNull(item);
            Assert.Null(item!.OrderId);
        }

        var inventory = await client.GetFromJsonAsync<PagedResult<InventoryItemResponse>>(
            "/api/inventory?page=1&pageSize=50");
        Assert.NotNull(inventory);
        Assert.Equal(itemIds.Count, inventory!.TotalCount);
    }

    private static async Task<OrderResponse> CreateOrderAsync(
        HttpClient client,
        string customerName = "John Doe")
    {
        var response = await client.PostAsJsonAsync("/api/orders", NewOrder(customerName));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var order = await response.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.NotNull(order);
        return order!;
    }
}
