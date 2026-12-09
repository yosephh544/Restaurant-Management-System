using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.Api.Controllers.Common;
using RestaurantManagement.Implementation.Dtos.Tenancy;
using RestaurantManagement.Implementation.Interfaces.Tenancy;
using RestaurantManagement.Infrustructure.Common.Constants;

namespace RestaurantManagement.Api.Controllers.Platform;

[ApiController]
[Authorize(Roles = Roles.SuperAdmin)]
[Route("api/v1/platform/restaurants/{restaurantId:guid}/branches")]
public class PlatformBranchesController : ApiControllerBase
{
    private readonly IPlatformService _platformService;

    public PlatformBranchesController(IPlatformService platformService)
    {
        _platformService = platformService;
    }

    [HttpGet]
    public async Task<IActionResult> GetBranches([FromRoute] Guid restaurantId, CancellationToken ct)
        => OkResponse(await _platformService.GetBranchesAsync(restaurantId, ct));

    /// <summary>Shifts defined for the branch, used when assigning staff defaults.</summary>
    [HttpGet("{branchId:guid}/shifts")]
    public async Task<IActionResult> GetBranchShifts(
        [FromRoute] Guid restaurantId,
        [FromRoute] Guid branchId,
        CancellationToken ct)
        => OkResponse(await _platformService.GetBranchShiftsAsync(restaurantId, branchId, ct));

    [HttpGet("{branchId:guid}")]
    public async Task<IActionResult> GetBranch(
        [FromRoute] Guid restaurantId,
        [FromRoute] Guid branchId,
        CancellationToken ct)
    {
        var branch = (await _platformService.GetBranchesAsync(restaurantId, ct))
            .FirstOrDefault(b => b.Id == branchId);
        return branch is null ? NotFoundResponse("Branch not found.") : OkResponse(branch);
    }

    [HttpPost]
    public async Task<IActionResult> CreateBranch(
        [FromRoute] Guid restaurantId,
        [FromBody] CreateBranchRequest request,
        CancellationToken ct)
        => CreatedResponse(await _platformService.CreateBranchAsync(restaurantId, request, ct), "Branch created successfully.");

    [HttpPut("{branchId:guid}")]
    public async Task<IActionResult> UpdateBranch(
        [FromRoute] Guid restaurantId,
        [FromRoute] Guid branchId,
        [FromBody] UpdateBranchRequest request,
        CancellationToken ct)
        => OkResponse(await _platformService.UpdateBranchAsync(restaurantId, branchId, request, ct),
            "Branch updated successfully.");

    /// <summary>Activates or suspends a branch; suspended branches cannot sign in or sell.</summary>
    [HttpPatch("{branchId:guid}/status")]
    public async Task<IActionResult> SetBranchStatus(
        [FromRoute] Guid restaurantId,
        [FromRoute] Guid branchId,
        [FromBody] SetActiveRequest request,
        CancellationToken ct)
        => OkResponse(await _platformService.SetBranchStatusAsync(restaurantId, branchId, request.IsActive, ct),
            request.IsActive ? "Branch activated." : "Branch suspended.");
}
