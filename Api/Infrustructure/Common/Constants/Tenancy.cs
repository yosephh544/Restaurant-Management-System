namespace RestaurantManagement.Infrustructure.Common.Constants;

/// <summary>JWT claim names that scope a signed-in staff session to a tenant.</summary>
public static class TenantClaimNames
{
    public const string RestaurantId = "restaurantId";
    public const string BranchId = "branchId";
}

/// <summary>Request headers the platform SuperAdmin uses to select a tenant or branch.</summary>
public static class TenantHeaders
{
    public const string RestaurantId = "X-Restaurant-Id";
    public const string BranchId = "X-Branch-Id";
}
