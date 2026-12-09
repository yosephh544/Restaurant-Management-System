using RestaurantManagement.Infrustructure.Models.Common;

namespace RestaurantManagement.Infrustructure.Models.Inventory;

/// <summary>
/// Append-only record of changes to global inventory configuration.
/// Stores the previous and new value plus the administrator who made the change.
/// </summary>
public class InventorySettingAudit : BranchScopedEntity
{
    public Guid Id { get; set; }

    /// <summary>Configuration key, e.g. "inventory.enabled".</summary>
    public string SettingKey { get; set; } = default!;

    public string? OldValue { get; set; }
    public string? NewValue { get; set; }

    public Guid ChangedByUserId { get; set; }
    public string ChangedByUsername { get; set; } = default!;
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}
