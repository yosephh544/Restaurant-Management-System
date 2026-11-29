using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Infrustructure.Common.Responses;
using RestaurantManagement.Infrustructure.Data;

namespace RestaurantManagement.Api.Authorization;

/// <summary>
/// Blocks every inventory endpoint while the module is switched off for this
/// deployment, so hidden menus cannot be reached by calling the API directly.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireInventoryEnabledAttribute : TypeFilterAttribute
{
    public RequireInventoryEnabledAttribute() : base(typeof(InventoryEnabledFilter)) { }
}

public sealed class InventoryEnabledFilter : IAsyncActionFilter
{
    private readonly RestaurantDbContext _db;

    public InventoryEnabledFilter(RestaurantDbContext db) => _db = db;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var enabled = await _db.RestaurantSettings
            .AsNoTracking()
            .Select(s => s.InventoryEnabled)
            .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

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
