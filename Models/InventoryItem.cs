using System.ComponentModel.DataAnnotations;

namespace InventoryTrackerApi.Models;

public class InventoryItem
{
    [Key]
    public int ItemId { get; set; }

    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Range(0, int.MaxValue)]
    public int Quantity { get; set; }

    [Required, StringLength(200)]
    public string Location { get; set; } = string.Empty;

    public int? OrderId { get; set; }

    public void DisplayInfo()
    {
        Console.WriteLine($"Item ID: {ItemId}");
        Console.WriteLine($"Name: {Name}");
        Console.WriteLine($"Quantity: {Quantity}");
        Console.WriteLine($"Location: {Location}");
    }
}
