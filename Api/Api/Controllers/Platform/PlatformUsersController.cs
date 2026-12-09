using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.Api.Controllers.Common;
using RestaurantManagement.Implementation.Dtos.Authorization;
using RestaurantManagement.Implementation.Interfaces.Authorization;
using RestaurantManagement.Infrustructure.Common.Constants;

namespace RestaurantManagement.Api.Controllers.Platform;

/// <summary>
/// SuperAdmin staff administration for a selected restaurant. The tenant middleware
/// scopes every query to the restaurant in the route.
/// </summary>
[ApiController]
[Authorize(Roles = Roles.SuperAdmin)]
[Route("api/v1/platform/restaurants/{restaurantId:guid}/users")]
public class PlatformUsersController : ApiControllerBase
{
    private readonly IUserService _userService;

    public PlatformUsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> GetUsers(
        [FromRoute] Guid restaurantId,
        [FromQuery] UserListRequest request,
        CancellationToken ct)
        => PagedOkResponse(await _userService.GetUsersAsync(request, ct));

    [HttpGet("{userId:guid}")]
    public async Task<IActionResult> GetUser(
        [FromRoute] Guid restaurantId,
        [FromRoute] Guid userId,
        CancellationToken ct)
        => OkResponse(await _userService.GetUserByIdAsync(userId, ct));

    /// <summary>Creates staff for the restaurant. Send BranchId (or the active branch header) when shifts apply.</summary>
    [HttpPost]
    public async Task<IActionResult> CreateUser(
        [FromRoute] Guid restaurantId,
        [FromBody] CreateUserRequest request,
        CancellationToken ct)
        => CreatedResponse(await _userService.CreateUserAsync(request, ct), "Staff account created successfully.");

    [HttpPatch("{userId:guid}")]
    public async Task<IActionResult> UpdateUser(
        [FromRoute] Guid restaurantId,
        [FromRoute] Guid userId,
        [FromBody] UpdateUserRequest request,
        CancellationToken ct)
        => OkResponse(await _userService.UpdateUserAsync(userId, request, ct), "Staff account updated successfully.");

    [HttpPatch("{userId:guid}/status")]
    public async Task<IActionResult> UpdateUserStatus(
        [FromRoute] Guid restaurantId,
        [FromRoute] Guid userId,
        [FromBody] UpdateUserStatusRequest request,
        CancellationToken ct)
        => OkResponse(await _userService.UpdateUserStatusAsync(userId, request, ct),
            request.IsActive ? "Staff account activated." : "Staff account deactivated.");
}
