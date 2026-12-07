using System.ComponentModel.DataAnnotations;

namespace InventoryTrackerApi.Models;

public class Order
{
    public int OrderId { get; set; }

    [Required, StringLength(200)]
    public string CustomerName { get; set; } = string.Empty;

    public DateTime DatePlaced { get; set; } = DateTime.UtcNow;

    public List<InventoryItem> Items { get; set; } = new List<InventoryItem>();

    public void AddItem(InventoryItem item)
    {
        Items.Add(item);
    }

    public void RemoveItem(InventoryItem item)
    {
        Items.Remove(item);
    }

    public void GetOrderSummary()
    {
        Console.WriteLine($"Order ID: {OrderId}");
        Console.WriteLine($"Customer Name: {CustomerName}");
        Console.WriteLine($"Date Placed: {DatePlaced}");
        Console.WriteLine("Items in Order:");
        foreach (var item in Items)
        {
            item.DisplayInfo();
        }
    }
}
