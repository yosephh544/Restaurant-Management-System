using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.Api.Controllers.Common;
using RestaurantManagement.Implementation.Dtos.Configuration;
using RestaurantManagement.Implementation.Interfaces.Configuration;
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

    public PlatformSettingsController(ISettingsService settingsService)
    {
        _settingsService = settingsService;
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
}
