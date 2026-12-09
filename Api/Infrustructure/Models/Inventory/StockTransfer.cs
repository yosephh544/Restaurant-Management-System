using RestaurantManagement.Infrustructure.Models.Common;

namespace RestaurantManagement.Infrustructure.Models.Inventory;

/// <summary>
/// Moves stock between two inventory locations (typically Main Store to Kitchen).
/// A transfer is posted immediately; source and destination movements are written
/// in the same transaction and the document is never edited afterwards.
/// </summary>
public class StockTransfer : BranchScopedEntity
{
    public Guid Id { get; set; }

    /// <summary>Readable reference such as T-261122-002.</summary>
    public string Reference { get; set; } = default!;

    public Guid FromLocationId { get; set; }
    public InventoryLocation FromLocation { get; set; } = default!;

    public Guid ToLocationId { get; set; }
    public InventoryLocation ToLocation { get; set; } = default!;

    public string? Note { get; set; }

    /// <summary>Value of the transferred stock at the source's average cost.</summary>
    public decimal TotalCost { get; set; }

    public Guid? CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<StockTransferLine> Lines { get; set; } = new List<StockTransferLine>();
}

public class StockTransferLine : BranchScopedEntity
{
    public Guid Id { get; set; }

    public Guid StockTransferId { get; set; }
    public StockTransfer Transfer { get; set; } = default!;

    public Guid ItemId { get; set; }
    public InventoryItem Item { get; set; } = default!;

    public Guid UnitId { get; set; }
    public UnitOfMeasure Unit { get; set; } = default!;

    public decimal Quantity { get; set; }
    public decimal FactorToBase { get; set; }
    public decimal QuantityInBase { get; set; }

    /// <summary>Source average cost at the moment of transfer.</summary>
    public decimal UnitCost { get; set; }
    public decimal CostPerBaseUnit { get; set; }
    public decimal LineTotal { get; set; }
}
