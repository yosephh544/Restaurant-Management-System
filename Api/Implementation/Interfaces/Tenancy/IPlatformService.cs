using RestaurantManagement.Implementation.Dtos.Shifts;
using RestaurantManagement.Implementation.Dtos.Tenancy;

namespace RestaurantManagement.Implementation.Interfaces.Tenancy;

/// <summary>Platform-wide restaurant, branch and branding administration for the SuperAdmin.</summary>
public interface IPlatformService
{
    Task<List<RestaurantSummaryDto>> GetRestaurantsAsync(CancellationToken ct = default);
    Task<RestaurantDetailDto> GetRestaurantAsync(Guid restaurantId, CancellationToken ct = default);
    Task<RestaurantDetailDto> CreateRestaurantAsync(CreateRestaurantRequest request, CancellationToken ct = default);
    Task<RestaurantDetailDto> UpdateRestaurantAsync(Guid restaurantId, UpdateRestaurantRequest request, CancellationToken ct = default);
    Task<RestaurantDetailDto> SetRestaurantStatusAsync(Guid restaurantId, bool isActive, CancellationToken ct = default);
    Task<RestaurantDetailDto> SetRestaurantModulesAsync(Guid restaurantId, UpdateRestaurantModulesRequest request, CancellationToken ct = default);
    Task<RestaurantDetailDto> SetBrandImageAsync(Guid restaurantId, RestaurantBrandImage image, string? url, CancellationToken ct = default);

    Task<RestaurantPhotoDto> AddPhotoAsync(Guid restaurantId, CreateRestaurantPhotoRequest request, CancellationToken ct = default);
    Task<string?> RemovePhotoAsync(Guid restaurantId, Guid photoId, CancellationToken ct = default);

    Task<List<BranchDto>> GetBranchesAsync(Guid restaurantId, CancellationToken ct = default);
    Task<List<ShiftResponse>> GetBranchShiftsAsync(Guid restaurantId, Guid branchId, CancellationToken ct = default);
    Task<BranchDto> CreateBranchAsync(Guid restaurantId, CreateBranchRequest request, CancellationToken ct = default);
    Task<BranchDto> UpdateBranchAsync(Guid restaurantId, Guid branchId, UpdateBranchRequest request, CancellationToken ct = default);
    Task<BranchDto> SetBranchStatusAsync(Guid restaurantId, Guid branchId, bool isActive, CancellationToken ct = default);

    /// <summary>Copies one branch's operational settings to every other branch of the restaurant.</summary>
    Task<int> CopyBranchSettingsAsync(Guid restaurantId, Guid sourceBranchId, CancellationToken ct = default);
}
