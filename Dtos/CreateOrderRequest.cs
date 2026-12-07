using System.ComponentModel.DataAnnotations;

namespace InventoryTrackerApi.Dtos;

public class CreateOrderRequest
{
    [Required, StringLength(200)]
    public string CustomerName { get; set; } = string.Empty;

    // Optional: defaults to UtcNow when omitted.
    public DateTime? DatePlaced { get; set; }

    // Only brand-new items are accepted here. ItemId must be omitted (or 0).
    [Required]
    public List<NewOrderItem> Items { get; set; } = new List<NewOrderItem>();
}

public class NewOrderItem
{
    // Present only so we can detect and reject references to existing inventory.
    public int ItemId { get; set; }

    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Range(0, int.MaxValue)]
    public int Quantity { get; set; }

    [Required, StringLength(200)]
    public string Location { get; set; } = string.Empty;
}
