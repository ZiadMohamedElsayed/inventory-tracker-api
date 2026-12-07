using InventoryTrackerApi.Data;
using InventoryTrackerApi.Dtos;
using InventoryTrackerApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace InventoryTrackerApi.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class InventoryController : ControllerBase
{
    private readonly InventoryTrackerContext _context;

    public InventoryController(InventoryTrackerContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<InventoryItemResponse>>> GetInventoryItems(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
    {
        (page, pageSize) = Pagination.Normalize(page, pageSize);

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

        return Ok(new PagedResult<InventoryItemResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<InventoryItemResponse>> GetInventoryItem(int id, CancellationToken ct)
    {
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

        return NoContent();
    }
}
