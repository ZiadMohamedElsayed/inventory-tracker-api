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
public class OrdersController : ControllerBase
{
    private readonly InventoryTrackerContext _context;

    public OrdersController(InventoryTrackerContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<OrderResponse>>> GetOrders(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
    {
        (page, pageSize) = Pagination.Normalize(page, pageSize);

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

        return Ok(new PagedResult<OrderResponse>
        {
            Items = orders,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<OrderResponse>> GetOrder(int id, CancellationToken ct)
    {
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

        var order = new Order
        {
            CustomerName = request.CustomerName,
            DatePlaced = request.DatePlaced ?? DateTime.UtcNow,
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

        return CreatedAtAction(nameof(GetOrder), new { id = order.OrderId }, response);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteOrder(int id, CancellationToken ct)
    {
        // The database FK is ON DELETE SET NULL, so the order's items are
        // released back to inventory without loading them into memory.
        var deleted = await _context.Orders
            .Where(o => o.OrderId == id)
            .ExecuteDeleteAsync(ct);

        if (deleted == 0)
        {
            return NotFound();
        }

        return NoContent();
    }
}
