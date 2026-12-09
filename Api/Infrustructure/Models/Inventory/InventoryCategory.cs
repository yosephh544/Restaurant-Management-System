using RestaurantManagement.Infrustructure.Models.Common;

namespace RestaurantManagement.Infrustructure.Models.Inventory;

/// <summary>Grouping for stock items (e.g. produce, dry goods, beverages, packaging).</summary>
public class InventoryCategory : RestaurantScopedEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = default!;
    public string? NameAm { get; set; }
    public string? Description { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<InventoryItem> Items { get; set; } = new List<InventoryItem>();
}
