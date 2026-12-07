using System.ComponentModel.DataAnnotations;

namespace InventoryTrackerApi.Dtos;

public class CreateInventoryItemRequest
{
    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Range(0, int.MaxValue)]
    public int Quantity { get; set; }

    [Required, StringLength(200)]
    public string Location { get; set; } = string.Empty;
}
