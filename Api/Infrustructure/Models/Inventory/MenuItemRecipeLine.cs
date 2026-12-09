using RestaurantManagement.Infrustructure.Models.Menu;

using RestaurantManagement.Infrustructure.Models.Common;

namespace RestaurantManagement.Infrustructure.Models.Inventory;

/// <summary>
/// One ingredient of a menu item's recipe, expressed in the inventory item's base unit
/// per single menu item sold. Recipes are optional; menu items without lines consume nothing.
/// </summary>
public class MenuItemRecipeLine : RestaurantScopedEntity
{
    public Guid Id { get; set; }

    public Guid MenuItemId { get; set; }
    public MenuItem MenuItem { get; set; } = default!;

    public Guid InventoryItemId { get; set; }
    public InventoryItem InventoryItem { get; set; } = default!;

    /// <summary>Base units consumed per one menu item. Snapshotted into movements when used.</summary>
    public decimal QuantityInBase { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
