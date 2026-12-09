using RestaurantManagement.Infrustructure.Models.Common;

namespace RestaurantManagement.Infrustructure.Models.Inventory;

/// <summary>
/// Registers a grocery, ingredient, beverage or supply tracked by the restaurant.
/// Quantities are always stored in the item's base unit; other units convert to it.
/// </summary>
public class InventoryItem : RestaurantScopedEntity
{
    public Guid Id { get; set; }

    public Guid CategoryId { get; set; }
    public InventoryCategory Category { get; set; } = default!;

    public string Name { get; set; } = default!;
    public string? NameAm { get; set; }

    /// <summary>Optional stock keeping unit; unique when supplied.</summary>
    public string? Sku { get; set; }

    public string? Notes { get; set; }

    /// <summary>Unit all balances, recipes and movements are stored in.</summary>
    public Guid BaseUnitId { get; set; }
    public UnitOfMeasure BaseUnit { get; set; } = default!;

    /// <summary>Reorder point in base units; zero disables low-stock alerts.</summary>
    public decimal MinQuantity { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<InventoryItemUnit> Units { get; set; } = new List<InventoryItemUnit>();
    public ICollection<InventoryBalance> Balances { get; set; } = new List<InventoryBalance>();
}
