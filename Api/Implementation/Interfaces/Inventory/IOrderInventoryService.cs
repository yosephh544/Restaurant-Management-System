using RestaurantManagement.Infrustructure.Models.Orders;

namespace RestaurantManagement.Implementation.Interfaces.Inventory;

/// <summary>
/// Boundary through which the orders/stations module tells inventory that preparation
/// started. The inventory module owns recipe lookups, stock checks and movements.
/// </summary>
public interface IOrderInventoryService
{
    /// <summary>
    /// Stages ingredient consumption for order lines that just entered preparation.
    /// Changes join the caller's unit of work; the caller commits them with the ticket.
    /// </summary>
    Task StageConsumptionAsync(
        Order order,
        IReadOnlyCollection<OrderItem> startedItems,
        CancellationToken ct = default);
}
