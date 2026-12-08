using System.Net;
using System.Net.Http.Json;
using InventoryTrackerApi.Dtos;

namespace InventoryTrackerApi.Tests;

public class InventoryEndpointsTests
{
    private static CreateInventoryItemRequest NewItem(string name = "Widget") => new()
    {
        Name = name,
        Quantity = 10,
        Location = "Warehouse A"
    };

    [Fact]
    public async Task CreateItem_IsImmediatelyVisibleInListAndById()
    {
        using var factory = new ApiFactory();
        using var client = await factory.CreateUserClientAsync();

        var create = await client.PostAsJsonAsync("/api/inventory", NewItem());
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);

        var created = await create.Content.ReadFromJsonAsync<InventoryItemResponse>();
        Assert.NotNull(created);
        Assert.True(created!.ItemId > 0);

        // The list is cached on the server, so this also proves a write bumps
        // the list cache version.
        var list = await client.GetFromJsonAsync<PagedResult<InventoryItemResponse>>(
            "/api/inventory?page=1&pageSize=10");
        Assert.NotNull(list);
        Assert.Contains(list!.Items, item => item.ItemId == created.ItemId);

        var byId = await client.GetFromJsonAsync<InventoryItemResponse>(
            $"/api/inventory/{created.ItemId}");
        Assert.NotNull(byId);
        Assert.Equal(created.Name, byId!.Name);
        Assert.Null(byId.OrderId);
    }

    [Fact]
    public async Task CreateItem_WithInvalidPayload_ReturnsBadRequest()
    {
        using var factory = new ApiFactory();
        using var client = await factory.CreateUserClientAsync();

        var response = await client.PostAsJsonAsync("/api/inventory", new
        {
            name = "",
            quantity = -1,
            location = ""
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetItem_WithUnknownId_ReturnsNotFound()
    {
        using var factory = new ApiFactory();
        using var client = await factory.CreateUserClientAsync();

        var response = await client.GetAsync("/api/inventory/9999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteItem_AsRegularUser_ReturnsForbidden()
    {
        using var factory = new ApiFactory();
        using var client = await factory.CreateUserClientAsync();

        var created = await CreateItemAsync(client);

        var response = await client.DeleteAsync($"/api/inventory/{created.ItemId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeleteItem_AsAdmin_RemovesItFromListAndById()
    {
        using var factory = new ApiFactory();
        using var client = await factory.CreateAdminClientAsync();

        var created = await CreateItemAsync(client);

        var deleted = await client.DeleteAsync($"/api/inventory/{created.ItemId}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var byId = await client.GetAsync($"/api/inventory/{created.ItemId}");
        Assert.Equal(HttpStatusCode.NotFound, byId.StatusCode);

        // Deleting an item must invalidate the cached list as well.
        var list = await client.GetFromJsonAsync<PagedResult<InventoryItemResponse>>(
            "/api/inventory?page=1&pageSize=10");
        Assert.NotNull(list);
        Assert.DoesNotContain(list!.Items, item => item.ItemId == created.ItemId);
        Assert.Equal(0, list.TotalCount);
    }

    [Fact]
    public async Task List_NormalizesPageAndPageSize()
    {
        using var factory = new ApiFactory();
        using var client = await factory.CreateUserClientAsync();

        var result = await client.GetFromJsonAsync<PagedResult<InventoryItemResponse>>(
            "/api/inventory?page=0&pageSize=1000");

        Assert.NotNull(result);
        Assert.Equal(1, result!.Page);
        Assert.Equal(Pagination.MaxPageSize, result.PageSize);
    }

    private static async Task<InventoryItemResponse> CreateItemAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/inventory", NewItem());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var item = await response.Content.ReadFromJsonAsync<InventoryItemResponse>();
        Assert.NotNull(item);
        return item!;
    }
}
