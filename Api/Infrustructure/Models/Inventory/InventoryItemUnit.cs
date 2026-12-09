using RestaurantManagement.Infrustructure.Models.Common;

namespace RestaurantManagement.Infrustructure.Models.Inventory;

/// <summary>
/// Item-specific conversion from a purchase/display unit to the item's base unit.
/// Example: 1 bottle = 750 ml for whisky, while 1 bottle = 330 ml for beer.
/// </summary>
public class InventoryItemUnit : RestaurantScopedEntity
{
    public Guid Id { get; set; }

    public Guid ItemId { get; set; }
    public InventoryItem Item { get; set; } = default!;

    public Guid UnitId { get; set; }
    public UnitOfMeasure Unit { get; set; } = default!;

    /// <summary>How many base units one of this unit contains. The base unit row is always 1.</summary>
    public decimal FactorToBase { get; set; }

    /// <summary>Preselected unit when recording purchases.</summary>
    public bool IsDefaultPurchase { get; set; }
}
