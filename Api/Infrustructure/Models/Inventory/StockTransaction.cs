using RestaurantManagement.Infrustructure.Enums.Inventory;

using RestaurantManagement.Infrustructure.Models.Common;

namespace RestaurantManagement.Infrustructure.Models.Inventory;

/// <summary>
/// Immutable stock movement ledger. Every balance change is paired with a row here.
/// Rows are never updated or deleted, preserving full movement history.
/// </summary>
public class StockTransaction : BranchScopedEntity
{
    public Guid Id { get; set; }

    public Guid ItemId { get; set; }
    public InventoryItem Item { get; set; } = default!;

    public Guid LocationId { get; set; }
    public InventoryLocation Location { get; set; } = default!;

    public StockTransactionType Type { get; set; }

    /// <summary>Signed change in base units (positive in, negative out).</summary>
    public decimal QuantityDelta { get; set; }

    /// <summary>Unit cost per base unit at the moment of posting.</summary>
    public decimal UnitCost { get; set; }

    /// <summary>Source document (e.g. Purchase, Transfer, OrderItem, Waste).</summary>
    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }

    public string? Note { get; set; }

    public Guid? CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
