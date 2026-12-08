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
public class InventoryController : ControllerBase
{
    private static readonly TimeSpan CacheSlidingExpiration = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan CacheAbsoluteExpiration = TimeSpan.FromMinutes(15);

    private readonly InventoryTrackerContext _context;
    private readonly IMemoryCache _cache;

    public InventoryController(InventoryTrackerContext context, IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    private static MemoryCacheEntryOptions CreateCacheOptions() =>
        new MemoryCacheEntryOptions()
            .SetSlidingExpiration(CacheSlidingExpiration)
            .SetAbsoluteExpiration(CacheAbsoluteExpiration);

    [HttpGet]
    public async Task<ActionResult<PagedResult<InventoryItemResponse>>> GetInventoryItems(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
    {
        (page, pageSize) = Pagination.Normalize(page, pageSize);

        var cacheKey = CacheKeys.InventoryList(
            page, pageSize, _cache.GetVersion(CacheKeys.InventoryListVersion));

        if (_cache.TryGetValue(cacheKey, out PagedResult<InventoryItemResponse>? cachedResult))
        {
            return Ok(cachedResult);
        }

        var query = _context.InventoryItems.AsNoTracking();

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderBy(i => i.ItemId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(i => new InventoryItemResponse
            {
                ItemId = i.ItemId,
                Name = i.Name,
                Quantity = i.Quantity,
                Location = i.Location,
                OrderId = i.OrderId
            })
            .ToListAsync(ct);

        var result = new PagedResult<InventoryItemResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        _cache.Set(cacheKey, result, CreateCacheOptions());

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<InventoryItemResponse>> GetInventoryItem(int id, CancellationToken ct)
    {
        var cacheKey = CacheKeys.InventoryItem(id);
        if (_cache.TryGetValue(cacheKey, out InventoryItemResponse? cachedItem))
        {
            return Ok(cachedItem);
        }

        var item = await _context.InventoryItems
            .AsNoTracking()
            .Where(i => i.ItemId == id)
            .Select(i => new InventoryItemResponse
            {
                ItemId = i.ItemId,
                Name = i.Name,
                Quantity = i.Quantity,
                Location = i.Location,
                OrderId = i.OrderId
            })
            .FirstOrDefaultAsync(ct);

        if (item == null)
        {
            return NotFound();
        }

        _cache.Set(cacheKey, item, CreateCacheOptions());

        return Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<InventoryItemResponse>> AddInventoryItem(
        [FromBody] CreateInventoryItemRequest request,
        CancellationToken ct)
    {
        var item = new InventoryItem
        {
            Name = request.Name,
            Quantity = request.Quantity,
            Location = request.Location
        };

        _context.InventoryItems.Add(item);
        await _context.SaveChangesAsync(ct);

        var response = new InventoryItemResponse
        {
            ItemId = item.ItemId,
            Name = item.Name,
            Quantity = item.Quantity,
            Location = item.Location,
            OrderId = item.OrderId
        };

        _cache.Set(CacheKeys.InventoryItem(item.ItemId), response, CreateCacheOptions());
        _cache.BumpVersion(CacheKeys.InventoryListVersion);

        return CreatedAtAction(nameof(GetInventoryItem), new { id = item.ItemId }, response);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteInventoryItem(int id, CancellationToken ct)
    {
        var deleted = await _context.InventoryItems
            .Where(i => i.ItemId == id)
            .ExecuteDeleteAsync(ct);

        if (deleted == 0)
        {
            return NotFound();
        }

        _cache.Remove(CacheKeys.InventoryItem(id));
        _cache.BumpVersion(CacheKeys.InventoryListVersion);

        return NoContent();
    }
}
