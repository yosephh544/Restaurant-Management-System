using RestaurantManagement.Implementation.Dtos.Configuration;

namespace RestaurantManagement.Implementation.Interfaces.Configuration;

/// <summary>
/// Platform-level payment integration registry. The SuperAdmin decides which
/// integrations restaurants may offer at the counter.
/// </summary>
public interface IPlatformPaymentService
{
    Task<List<PaymentProviderDto>> GetProvidersAsync(CancellationToken ct = default);
    Task<PaymentProviderDto> SetAvailabilityAsync(string code, bool isAvailable, CancellationToken ct = default);
}
