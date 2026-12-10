using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.Api.Controllers.Common;
using RestaurantManagement.Implementation.Dtos.Configuration;
using RestaurantManagement.Implementation.Interfaces.Configuration;
using RestaurantManagement.Infrustructure.Common.Constants;

namespace RestaurantManagement.Api.Controllers.Platform;

/// <summary>
/// Payment integrations the platform offers to restaurants. Each integration is a
/// seeded row; withdrawing one hides it from every restaurant without deleting
/// historical payments.
/// </summary>
[ApiController]
[Authorize(Roles = Roles.SuperAdmin)]
[Route("api/v1/platform/payments")]
public class PlatformPaymentsController : ApiControllerBase
{
    private readonly IPlatformPaymentService _payments;

    public PlatformPaymentsController(IPlatformPaymentService payments) => _payments = payments;

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
        => OkResponse(await _payments.GetProvidersAsync(ct));

    [HttpPatch("{code}")]
    public async Task<IActionResult> UpdateAvailability(
        [FromRoute] string code,
        [FromBody] UpdatePaymentProviderRequest request,
        CancellationToken ct)
        => OkResponse(
            await _payments.SetAvailabilityAsync(code, request.IsAvailable, ct),
            request.IsAvailable ? "Payment integration enabled." : "Payment integration disabled.");
}
