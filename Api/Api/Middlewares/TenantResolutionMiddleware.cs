using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Infrustructure.Common.Constants;
using RestaurantManagement.Infrustructure.Common.Exceptions;
using RestaurantManagement.Infrustructure.Common.Tenancy;
using RestaurantManagement.Infrustructure.Data;

namespace RestaurantManagement.Api.Middlewares;

/// <summary>
/// Resolves the restaurant and branch a request is allowed to touch and stores it
/// in the scoped <see cref="TenantContext"/> used by EF query filters.
/// Staff come from signed JWT claims; the SuperAdmin selects a tenant through
/// validated headers on platform routes.
/// </summary>
public sealed class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        TenantContext tenant,
        RestaurantDbContext dbContext)
    {
        tenant.Clear();
        tenant.BypassFilters = false;

        if (context.User.Identity?.IsAuthenticated == true)
        {
            var isSuperAdmin = IsSuperAdmin(context.User);
            if (isSuperAdmin)
                await ResolveSuperAdminAsync(context, tenant, dbContext);
            else
                await ResolveStaffAsync(context, tenant, dbContext);
        }

        await _next(context);
    }

    private static async Task ResolveSuperAdminAsync(
        HttpContext context,
        TenantContext tenant,
        RestaurantDbContext dbContext)
    {
        // Platform routes must reach suspended tenants too, otherwise the SuperAdmin
        // could never inspect or re-activate them.
        var isPlatformRoute = context.Request.Path.StartsWithSegments("/api/v1/platform");

        var restaurantId = ReadGuidHeader(context, TenantHeaders.RestaurantId)
            ?? ReadRouteGuid(context, "restaurantId")
            ?? ReadGuidClaim(context.User, TenantClaimNames.RestaurantId);
        var branchId = ReadGuidHeader(context, TenantHeaders.BranchId)
            ?? ReadRouteGuid(context, "branchId")
            ?? ReadGuidClaim(context.User, TenantClaimNames.BranchId);

        if (branchId is { } selectedBranch)
        {
            var branch = await dbContext.Branches
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(b => b.Id == selectedBranch)
                .Select(b => new { b.RestaurantId, b.IsActive })
                .FirstOrDefaultAsync(context.RequestAborted);

            // SuperAdmin platform routes must reach suspended branches too,
            // otherwise a suspended branch could never be re-activated.
            if (branch is null)
                throw new ValidationException(TenantHeaders.BranchId,
                    "The selected branch does not exist.");

            if (restaurantId.HasValue && restaurantId.Value != branch.RestaurantId)
                throw new ValidationException(TenantHeaders.BranchId,
                    "The selected branch does not belong to the selected restaurant.");

            restaurantId = branch.RestaurantId;
        }

        if (restaurantId is { } selectedRestaurant)
        {
            var allowed = await dbContext.Restaurants
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(r => r.Id == selectedRestaurant && (isPlatformRoute || r.IsActive), context.RequestAborted);

            if (!allowed)
                throw new ValidationException(TenantHeaders.RestaurantId,
                    "The selected restaurant does not exist or is inactive.");
        }

        tenant.Set(restaurantId ?? Guid.Empty, branchId ?? Guid.Empty, true);
    }

    private static async Task ResolveStaffAsync(
        HttpContext context,
        TenantContext tenant,
        RestaurantDbContext dbContext)
    {
        var restaurantId = ReadGuidClaim(context.User, TenantClaimNames.RestaurantId);
        var branchId = ReadGuidClaim(context.User, TenantClaimNames.BranchId);

        // Access tokens issued before tenancy shipped carry no tenant claims.
        if (restaurantId is null)
            (restaurantId, branchId) = await ResolveFromDatabaseAsync(context, dbContext, branchId);

        tenant.Set(restaurantId ?? Guid.Empty, branchId ?? Guid.Empty, false);
    }

    private static async Task<(Guid? RestaurantId, Guid? BranchId)> ResolveFromDatabaseAsync(
        HttpContext context,
        RestaurantDbContext dbContext,
        Guid? branchId)
    {
        var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)
            ?? context.User.FindFirst("userId");

        if (userIdClaim is null || !Guid.TryParse(userIdClaim.Value, out var userId))
            return (null, branchId);

        var ids = await dbContext.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.RestaurantId, u.BranchId })
            .FirstOrDefaultAsync(context.RequestAborted);

        return (ids?.RestaurantId, branchId ?? ids?.BranchId);
    }

    private static bool IsSuperAdmin(ClaimsPrincipal user)
    {
        var role = user.FindFirst(ClaimTypes.Role)?.Value
            ?? user.FindFirst("role")?.Value;
        return string.Equals(role, Roles.SuperAdmin, StringComparison.Ordinal);
    }

    private static Guid? ReadGuidHeader(HttpContext context, string name)
    {
        var raw = context.Request.Headers[name].ToString().Trim();
        if (raw.Length == 0)
            return null;

        if (!Guid.TryParse(raw, out var value))
            throw new ValidationException(name, "Provide a valid GUID.");

        return value;
    }

    private static Guid? ReadRouteGuid(HttpContext context, string name)
    {
        if (!context.Request.RouteValues.TryGetValue(name, out var raw))
            return null;

        return Guid.TryParse(raw?.ToString(), out var value) && value != Guid.Empty ? value : null;
    }

    private static Guid? ReadGuidClaim(ClaimsPrincipal user, string name)
    {
        var raw = user.FindFirst(name)?.Value;
        return Guid.TryParse(raw, out var value) && value != Guid.Empty ? value : null;
    }
}
