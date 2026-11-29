using RestaurantManagement.Infrustructure.Enums.Inventory;

namespace RestaurantManagement.Infrustructure.Models.Inventory;

/// <summary>
/// Global unit of measure (kg, g, L, ml, piece, bottle, packet...).
/// Conversion factors are configured per item because a bottle or packet can
/// hold different amounts depending on the ingredient.
/// </summary>
public class UnitOfMeasure
{
    public Guid Id { get; set; }
    public string Code { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string? NameAm { get; set; }
    public UnitKind Kind { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<InventoryItemUnit> ItemUnits { get; set; } = new List<InventoryItemUnit>();
}
