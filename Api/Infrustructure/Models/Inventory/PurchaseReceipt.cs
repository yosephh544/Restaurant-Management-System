using RestaurantManagement.Infrustructure.Models.Common;

namespace RestaurantManagement.Infrustructure.Models.Inventory;

/// <summary>
/// A goods receipt booked into one inventory location. There are no suppliers yet,
/// so a receipt is simply the document that raised stock and set its cost.
/// Posted receipts are history: quantities are never edited afterwards.
/// </summary>
public class PurchaseReceipt : BranchScopedEntity
{
    public Guid Id { get; set; }

    /// <summary>Readable reference such as P-261122-003.</summary>
    public string Reference { get; set; } = default!;

    public Guid LocationId { get; set; }
    public InventoryLocation Location { get; set; } = default!;

    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;

    public string? Note { get; set; }

    public decimal TotalCost { get; set; }

    public Guid? CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<PurchaseReceiptLine> Lines { get; set; } = new List<PurchaseReceiptLine>();
}

public class PurchaseReceiptLine : BranchScopedEntity
{
    public Guid Id { get; set; }

    public Guid PurchaseReceiptId { get; set; }
    public PurchaseReceipt Receipt { get; set; } = default!;

    public Guid ItemId { get; set; }
    public InventoryItem Item { get; set; } = default!;

    /// <summary>Unit the goods were bought in (e.g. sack, crate, bottle).</summary>
    public Guid UnitId { get; set; }
    public UnitOfMeasure Unit { get; set; } = default!;

    public decimal Quantity { get; set; }
    public decimal FactorToBase { get; set; }

    /// <summary>Quantity converted to the item's base unit; cost averaged on this.</summary>
    public decimal QuantityInBase { get; set; }

    /// <summary>Cost of one purchase unit as entered.</summary>
    public decimal UnitCost { get; set; }

    /// <summary>Cost per base unit, snapshotted so history never recomputes from today's data.</summary>
    public decimal CostPerBaseUnit { get; set; }

    public decimal LineTotal { get; set; }
}
