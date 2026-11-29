using System.ComponentModel.DataAnnotations;
using RestaurantManagement.Infrustructure.Enums.Inventory;

namespace RestaurantManagement.Implementation.Dtos.Inventory;

public class InventoryCategoryDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? NameAm { get; init; }
    public string? Description { get; init; }
    public int SortOrder { get; init; }
    public bool IsActive { get; init; }
    public int ItemCount { get; init; }
}

public class SaveInventoryCategoryRequest
{
    [Required, MaxLength(80)]
    public string Name { get; set; } = default!;

    [MaxLength(80)]
    public string? NameAm { get; set; }

    [MaxLength(300)]
    public string? Description { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;
}

public class InventoryUnitDto
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? NameAm { get; init; }
    public string Kind { get; init; } = string.Empty;
    public int DisplayOrder { get; init; }
    public bool IsActive { get; init; }
}

public class CreateInventoryUnitRequest
{
    [Required, MaxLength(20)]
    public string Code { get; set; } = default!;

    [Required, MaxLength(60)]
    public string Name { get; set; } = default!;

    [MaxLength(60)]
    public string? NameAm { get; set; }

    public UnitKind Kind { get; set; } = UnitKind.Count;

    public int DisplayOrder { get; set; }
}

public class InventoryLocationDto
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
}

public class InventoryItemUnitDto
{
    public Guid UnitId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Kind { get; init; } = string.Empty;
    public decimal FactorToBase { get; init; }
    public bool IsDefaultPurchase { get; init; }
}

public class InventoryItemDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? NameAm { get; init; }
    public string? Sku { get; init; }
    public string? Notes { get; init; }
    public Guid CategoryId { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public Guid BaseUnitId { get; init; }
    public string BaseUnitCode { get; init; } = string.Empty;
    public string BaseUnitName { get; init; } = string.Empty;
    public decimal MinQuantity { get; init; }
    public bool IsActive { get; init; }
    public List<InventoryItemUnitDto> Units { get; init; } = new();
}

public class InventoryItemUnitInput
{
    public Guid UnitId { get; set; }

    /// <summary>Base units contained in one of this unit (e.g. 750 for a 750 ml bottle).</summary>
    public decimal FactorToBase { get; set; }

    public bool IsDefaultPurchase { get; set; }
}

public class SaveInventoryItemRequest
{
    [Required, MaxLength(120)]
    public string Name { get; set; } = default!;

    [MaxLength(120)]
    public string? NameAm { get; set; }

    [MaxLength(40)]
    public string? Sku { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public Guid CategoryId { get; set; }

    public Guid BaseUnitId { get; set; }

    /// <summary>Reorder point in base units. Zero disables low-stock alerts.</summary>
    public decimal MinQuantity { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Additional purchase/display units. The base unit is added automatically.</summary>
    public List<InventoryItemUnitInput> Units { get; set; } = new();
}

public class InventoryItemsQuery
{
    public string? Search { get; set; }
    public Guid? CategoryId { get; set; }
    public bool IncludeInactive { get; set; }
}
