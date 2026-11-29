namespace RestaurantManagement.Infrustructure.Enums.Inventory;

/// <summary>Stable codes stored on inventory locations; clients never send display names.</summary>
public enum InventoryLocationCode
{
    Main = 1,
    Kitchen = 2
}

public static class InventoryLocationCodeExtensions
{
    public static string ToCode(this InventoryLocationCode code) => code switch
    {
        InventoryLocationCode.Main => "MAIN",
        InventoryLocationCode.Kitchen => "KITCHEN",
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, null)
    };
}
