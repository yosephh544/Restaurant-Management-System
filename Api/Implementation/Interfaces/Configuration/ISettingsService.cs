using RestaurantManagement.Implementation.Dtos.Configuration;

namespace RestaurantManagement.Implementation.Interfaces.Configuration;

public interface ISettingsService
{
    Task<RestaurantSettingsDto> GetAsync(bool includeSensitive = false, CancellationToken ct = default);
    Task<RestaurantSettingsDto> UpdateAsync(UpdateRestaurantSettingsRequest request, CancellationToken ct = default);

    /// <summary>SuperAdmin-only. Updates inventory configuration and writes an audit entry per changed key.</summary>
    Task<RestaurantSettingsDto> UpdateInventorySettingsAsync(UpdateInventorySettingsRequest request, CancellationToken ct = default);
}
