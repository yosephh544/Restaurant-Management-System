using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.Api.Controllers.Common;
using RestaurantManagement.Implementation.Dtos.Configuration;
using RestaurantManagement.Implementation.Interfaces.Configuration;
using RestaurantManagement.Implementation.Interfaces.Tenancy;
using RestaurantManagement.Infrustructure.Common.Constants;

namespace RestaurantManagement.Api.Controllers.Platform;

/// <summary>
/// Branch operations settings (tax, payment methods, numbering, inventory) managed
/// by the SuperAdmin for any restaurant branch.
/// </summary>
[ApiController]
[Authorize(Roles = Roles.SuperAdmin)]
[Route("api/v1/platform/restaurants/{restaurantId:guid}/branches/{branchId:guid}/settings")]
public class PlatformSettingsController : ApiControllerBase
{
    private readonly ISettingsService _settingsService;
    private readonly IPlatformService _platformService;

    public PlatformSettingsController(ISettingsService settingsService, IPlatformService platformService)
    {
        _settingsService = settingsService;
        _platformService = platformService;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
        => OkResponse(await _settingsService.GetAsync(includeSensitive: true, ct));

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateRestaurantSettingsRequest request, CancellationToken ct)
        => OkResponse(await _settingsService.UpdateAsync(request, ct), "Settings updated successfully.");

    [HttpPatch("inventory")]
    public async Task<IActionResult> UpdateInventory(
        [FromBody] UpdateInventorySettingsRequest request,
        CancellationToken ct)
        => OkResponse(await _settingsService.UpdateInventorySettingsAsync(request, ct),
            "Inventory settings updated successfully.");

    /// <summary>Copies this branch's tax, payment, tip and inventory settings to every other branch.</summary>
    [HttpPost("apply-to-all")]
    public async Task<IActionResult> ApplyToAllBranches(
        [FromRoute] Guid restaurantId,
        [FromRoute] Guid branchId,
        CancellationToken ct)
    {
        var updated = await _platformService.CopyBranchSettingsAsync(restaurantId, branchId, ct);
        return OkResponse(new { branchesUpdated = updated },
            updated == 0
                ? "This is the only branch; nothing to copy."
                : $"Settings applied to {updated} other branch(es).");
    }
}
