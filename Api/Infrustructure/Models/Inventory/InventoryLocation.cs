using RestaurantManagement.Infrustructure.Models.Common;

namespace RestaurantManagement.Infrustructure.Models.Inventory;

/// <summary>
/// Physical stock location. Seeded with Main Store and Kitchen; a Bar location can
/// be added later without changing balances, since every balance is per location.
/// </summary>
public class InventoryLocation : BranchScopedEntity
{
    public Guid Id { get; set; }
    public string Code { get; set; } = default!;
    public string Name { get; set; } = default!;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<InventoryBalance> Balances { get; set; } = new List<InventoryBalance>();
}
