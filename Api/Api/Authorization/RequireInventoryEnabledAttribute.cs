using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Infrustructure.Common.Responses;
using RestaurantManagement.Infrustructure.Common.Tenancy;
using RestaurantManagement.Infrustructure.Data;

namespace RestaurantManagement.Api.Authorization;

/// <summary>
/// Blocks every inventory endpoint while the platform administrator has withdrawn
/// the module for the restaurant, so hidden menus cannot be reached by calling the
/// API directly.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireInventoryEnabledAttribute : TypeFilterAttribute
{
    public RequireInventoryEnabledAttribute() : base(typeof(InventoryEnabledFilter)) { }
}

public sealed class InventoryEnabledFilter : IAsyncActionFilter
{
    private readonly RestaurantDbContext _db;
    private readonly ITenantContext _tenant;

    public InventoryEnabledFilter(RestaurantDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var ct = context.HttpContext.RequestAborted;

        // Restaurant.InventoryAllowed is the single switch for the whole tenant; it
        // is resolved from the signed branch so stale or missing settings rows can
        // never hide the module.
        var enabled = _tenant.BranchId != Guid.Empty && await _db.Branches
            .IgnoreQueryFilters()
            .Where(b => b.Id == _tenant.BranchId)
            .Join(
                _db.Restaurants.IgnoreQueryFilters(),
                branch => branch.RestaurantId,
                restaurant => restaurant.Id,
                (_, restaurant) => restaurant.InventoryAllowed)
            .FirstOrDefaultAsync(ct);

        if (!enabled)
        {
            context.Result = new ConflictObjectResult(
                ApiResponse<object?>.Fail(
                    "The inventory module is disabled for this restaurant.",
                    "INVENTORY_DISABLED"));
            return;
        }

        await next();
    }
}
