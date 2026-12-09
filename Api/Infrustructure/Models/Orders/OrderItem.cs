using RestaurantManagement.Infrustructure.Enums.Orders;
using RestaurantManagement.Infrustructure.Models.Menu;

using RestaurantManagement.Infrustructure.Models.Common;

namespace RestaurantManagement.Infrustructure.Models.Orders;

/// <summary>
/// Individual line item within an order. Snapshots UnitPrice at order time so future
/// menu price edits never alter past bills. Tracks item-level kitchen preparation status.
/// </summary>
public class OrderItem : BranchScopedEntity
{
    public Guid Id { get; set; }

    public Guid OrderId { get; set; }

    public Guid MenuItemId { get; set; }

    public int Quantity { get; set; }

    /// <summary>Locked unit price at the moment of order placement; independent of future menu changes.</summary>
    public decimal UnitPrice { get; set; }

    /// <summary>Tax percentage snapshotted at order time, used to reverse tax on partial cancellations.</summary>
    public decimal TaxRate { get; set; }

    /// <summary>Free-text special instructions entered by waiter; highlighted in bold on Kitchen KDS.</summary>
    public string? CustomerNotes { get; set; }

    public OrderItemStatus ItemStatus { get; set; } = OrderItemStatus.Active;

    /// <summary>Preparation area that owns this line; fixed at order time based on the menu category.</summary>
    public PreparationStation PreparationStation { get; set; } = PreparationStation.Kitchen;

    /// <summary>
    /// True when the waiter added this line to an order that was already sent to the
    /// stations. Let the station board flag it until the line is marked ready.
    /// </summary>
    public bool IsAddOn { get; set; }

    /// <summary>When the station accepted this line (station ticket moved to PREPARING).</summary>
    public DateTime? PreparingAt { get; set; }

    /// <summary>When the station finished this line (line marked ready).</summary>
    public DateTime? ReadyAt { get; set; }

    /// <summary>When the waiter delivered this line to the table.</summary>
    public DateTime? ServedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public Order Order { get; set; } = default!;
    public MenuItem MenuItem { get; set; } = default!;
    public ICollection<OrderCancellation> Cancellations { get; set; } = new List<OrderCancellation>();
}
