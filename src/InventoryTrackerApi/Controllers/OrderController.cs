using InventoryTrackerApi.Data;
using InventoryTrackerApi.Dtos;
using InventoryTrackerApi.Models;
using InventoryTrackerApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;

namespace InventoryTrackerApi.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private static readonly TimeSpan CacheSlidingExpiration = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan CacheAbsoluteExpiration = TimeSpan.FromMinutes(15);

    private readonly InventoryTrackerContext _context;
    private readonly IMemoryCache _cache;

    public OrdersController(InventoryTrackerContext context, IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    private static MemoryCacheEntryOptions CreateCacheOptions() =>
        new MemoryCacheEntryOptions()
            .SetSlidingExpiration(CacheSlidingExpiration)
            .SetAbsoluteExpiration(CacheAbsoluteExpiration);

    [HttpGet]
    public async Task<ActionResult<PagedResult<OrderResponse>>> GetOrders(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
    {
        (page, pageSize) = Pagination.Normalize(page, pageSize);

        var cacheKey = CacheKeys.OrderList(
            page, pageSize, _cache.GetVersion(CacheKeys.OrderListVersion));

        if (_cache.TryGetValue(cacheKey, out PagedResult<OrderResponse>? cachedResult))
        {
            return Ok(cachedResult);
        }

        var query = _context.Orders.AsNoTracking();

        var totalCount = await query.CountAsync(ct);
        var orders = await query
            .OrderBy(o => o.OrderId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OrderResponse
            {
                OrderId = o.OrderId,
                CustomerName = o.CustomerName,
                DatePlaced = o.DatePlaced,
                Items = o.Items.Select(i => new OrderItemResponse
                {
                    ItemId = i.ItemId,
                    Name = i.Name,
                    Quantity = i.Quantity,
                    Location = i.Location
                }).ToList()
            })
            .ToListAsync(ct);

        var result = new PagedResult<OrderResponse>
        {
            Items = orders,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        _cache.Set(cacheKey, result, CreateCacheOptions());

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<OrderResponse>> GetOrder(int id, CancellationToken ct)
    {
        var cacheKey = CacheKeys.Order(id);
        if (_cache.TryGetValue(cacheKey, out OrderResponse? cachedOrder))
        {
            return Ok(cachedOrder);
        }

        var order = await _context.Orders
            .AsNoTracking()
            .Where(o => o.OrderId == id)
            .Select(o => new OrderResponse
            {
                OrderId = o.OrderId,
                CustomerName = o.CustomerName,
                DatePlaced = o.DatePlaced,
                Items = o.Items.Select(i => new OrderItemResponse
                {
                    ItemId = i.ItemId,
                    Name = i.Name,
                    Quantity = i.Quantity,
                    Location = i.Location
                }).ToList()
            })
            .FirstOrDefaultAsync(ct);

        if (order == null)
        {
            return NotFound();
        }

        _cache.Set(cacheKey, order, CreateCacheOptions());

        return Ok(order);
    }

    [HttpPost]
    public async Task<ActionResult<OrderResponse>> CreateOrder(
        [FromBody] CreateOrderRequest request,
        CancellationToken ct)
    {
        // Orders may only create new inventory rows. Any supplied ItemId means
        // the client is trying to reuse existing inventory, which is rejected.
        var suppliedIds = request.Items
            .Where(i => i.ItemId != 0)
            .Select(i => i.ItemId)
            .Distinct()
            .ToList();

        if (suppliedIds.Count > 0)
        {
            return BadRequest(new
            {
                message = "Orders can only be created with new items. " +
                          $"ItemId must be omitted; received ids: {string.Join(", ", suppliedIds)}."
            });
        }

        // PostgreSQL stores this as `timestamp with time zone` and Npgsql
        // refuses a DateTime with Kind=Unspecified, so require an explicit
        // offset (or no value, which defaults to UtcNow).
        if (request.DatePlaced is { Kind: DateTimeKind.Unspecified })
        {
            return BadRequest(new
            {
                message = "datePlaced must include a timezone offset, " +
                          "for example 2026-12-08T10:00:00Z."
            });
        }

        var order = new Order
        {
            CustomerName = request.CustomerName,
            DatePlaced = request.DatePlaced?.ToUniversalTime() ?? DateTime.UtcNow,
            Items = request.Items.Select(i => new InventoryItem
            {
                Name = i.Name,
                Quantity = i.Quantity,
                Location = i.Location
            }).ToList()
        };

        _context.Orders.Add(order);
        await _context.SaveChangesAsync(ct);

        var response = new OrderResponse
        {
            OrderId = order.OrderId,
            CustomerName = order.CustomerName,
            DatePlaced = order.DatePlaced,
            Items = order.Items.Select(i => new OrderItemResponse
            {
                ItemId = i.ItemId,
                Name = i.Name,
                Quantity = i.Quantity,
                Location = i.Location
            }).ToList()
        };

        _cache.Set(CacheKeys.Order(order.OrderId), response, CreateCacheOptions());
        _cache.BumpVersion(CacheKeys.OrderListVersion);

        // Creating an order also inserts new inventory rows, so the inventory
        // list is stale as well.
        _cache.BumpVersion(CacheKeys.InventoryListVersion);

        return CreatedAtAction(nameof(GetOrder), new { id = order.OrderId }, response);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteOrder(int id, CancellationToken ct)
    {
        // Deleting an order releases its items back to inventory (the FK is
        // ON DELETE SET NULL), so collect the affected ids first and evict their
        // cached entries afterwards.
        var itemIds = await _context.InventoryItems
            .Where(i => i.OrderId == id)
            .Select(i => i.ItemId)
            .ToListAsync(ct);

        var deleted = await _context.Orders
            .Where(o => o.OrderId == id)
            .ExecuteDeleteAsync(ct);

        if (deleted == 0)
        {
            return NotFound();
        }

        _cache.Remove(CacheKeys.Order(id));
        foreach (var itemId in itemIds)
        {
            _cache.Remove(CacheKeys.InventoryItem(itemId));
        }

        _cache.BumpVersion(CacheKeys.OrderListVersion);
        _cache.BumpVersion(CacheKeys.InventoryListVersion);

        return NoContent();
    }
}
