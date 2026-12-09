namespace RestaurantManagement.Infrustructure.Common.Tenancy;

/// <summary>
/// Request-scoped tenant information resolved from the signed token, or from
/// validated platform headers for the SuperAdmin. Empty ids mean "no tenant".
/// </summary>
public interface ITenantContext
{
    Guid RestaurantId { get; }
    Guid BranchId { get; }
    bool IsSuperAdmin { get; }
    bool HasTenant { get; }

    /// <summary>Only seeding and platform-wide administration set this.</summary>
    bool BypassFilters { get; }
}

/// <summary>Mutable implementation populated by tenant middleware and startup seeding.</summary>
public sealed class TenantContext : ITenantContext
{
    public Guid RestaurantId { get; private set; }
    public Guid BranchId { get; private set; }
    public bool IsSuperAdmin { get; private set; }
    public bool BypassFilters { get; set; }

    public bool HasTenant => RestaurantId != Guid.Empty;

    public void Set(Guid restaurantId, Guid branchId, bool isSuperAdmin)
    {
        RestaurantId = restaurantId;
        BranchId = branchId;
        IsSuperAdmin = isSuperAdmin;
    }

    public void Clear()
    {
        RestaurantId = Guid.Empty;
        BranchId = Guid.Empty;
        IsSuperAdmin = false;
    }
}
