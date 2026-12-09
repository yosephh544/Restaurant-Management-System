using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Implementation.Dtos.Shifts;
using RestaurantManagement.Implementation.Dtos.Tenancy;
using RestaurantManagement.Implementation.Interfaces.Tenancy;
using RestaurantManagement.Infrustructure.Common.Exceptions;
using RestaurantManagement.Infrustructure.Data;
using RestaurantManagement.Infrustructure.Models.Tenancy;

namespace RestaurantManagement.Implementation.Services.Tenancy;

public class PlatformService : IPlatformService
{
    private readonly RestaurantDbContext _dbContext;

    public PlatformService(RestaurantDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<RestaurantSummaryDto>> GetRestaurantsAsync(CancellationToken ct = default)
    {
        return await _dbContext.Restaurants
            .IgnoreQueryFilters()
            .AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => new RestaurantSummaryDto
            {
                Id = r.Id,
                Name = r.Name,
                Slug = r.Slug,
                LogoUrl = r.LogoUrl,
                CoverImageUrl = r.CoverImageUrl,
                City = r.City,
                Country = r.Country,
                IsActive = r.IsActive,
                BranchCount = r.Branches.Count,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync(ct);
    }

    public async Task<RestaurantDetailDto> GetRestaurantAsync(Guid restaurantId, CancellationToken ct = default)
    {
        var restaurant = await LoadRestaurantAsync(restaurantId, ct);
        return Map(restaurant);
    }

    public async Task<RestaurantDetailDto> CreateRestaurantAsync(CreateRestaurantRequest request, CancellationToken ct = default)
    {
        var name = RequireText(request.Name, "Name");
        var slug = await EnsureUniqueSlugAsync(request.Slug, name, null, ct);

        var restaurant = new Restaurant
        {
            Id = Guid.NewGuid(),
            Name = name,
            Slug = slug,
            Description = Clean(request.Description),
            Phone = Clean(request.Phone),
            Email = Clean(request.Email),
            Website = CleanUrl(request.Website, "Website"),
            Address = Clean(request.Address),
            City = Clean(request.City),
            Country = Clean(request.Country),
            LogoUrl = CleanUrl(request.LogoUrl, "LogoUrl"),
            CoverImageUrl = CleanUrl(request.CoverImageUrl, "CoverImageUrl"),
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Restaurants.Add(restaurant);
        await _dbContext.SaveChangesAsync(ct);
        return Map(restaurant);
    }

    public async Task<RestaurantDetailDto> UpdateRestaurantAsync(
        Guid restaurantId,
        UpdateRestaurantRequest request,
        CancellationToken ct = default)
    {
        var restaurant = await LoadRestaurantAsync(restaurantId, ct);

        if (request.Name is not null)
            restaurant.Name = RequireText(request.Name, "Name");

        if (request.Slug is not null)
            restaurant.Slug = await EnsureUniqueSlugAsync(request.Slug, restaurant.Name, restaurant.Id, ct);

        if (request.Description is not null) restaurant.Description = Clean(request.Description);
        if (request.Phone is not null) restaurant.Phone = Clean(request.Phone);
        if (request.Email is not null) restaurant.Email = Clean(request.Email);
        if (request.Website is not null) restaurant.Website = CleanUrl(request.Website, "Website");
        if (request.Address is not null) restaurant.Address = Clean(request.Address);
        if (request.City is not null) restaurant.City = Clean(request.City);
        if (request.Country is not null) restaurant.Country = Clean(request.Country);
        if (request.LogoUrl is not null) restaurant.LogoUrl = CleanUrl(request.LogoUrl, "LogoUrl");
        if (request.CoverImageUrl is not null) restaurant.CoverImageUrl = CleanUrl(request.CoverImageUrl, "CoverImageUrl");
        if (request.IsActive.HasValue) restaurant.IsActive = request.IsActive.Value;

        restaurant.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(ct);
        return Map(restaurant);
    }

    public async Task<RestaurantDetailDto> SetRestaurantStatusAsync(
        Guid restaurantId,
        bool isActive,
        CancellationToken ct = default)
    {
        var restaurant = await LoadRestaurantAsync(restaurantId, ct);
        restaurant.IsActive = isActive;
        restaurant.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(ct);
        return Map(restaurant);
    }

    public async Task<RestaurantDetailDto> SetBrandImageAsync(
        Guid restaurantId,
        RestaurantBrandImage image,
        string? url,
        CancellationToken ct = default)
    {
        var restaurant = await LoadRestaurantAsync(restaurantId, ct);
        var cleaned = CleanUrl(url, image == RestaurantBrandImage.Logo ? "LogoUrl" : "CoverImageUrl");

        if (image == RestaurantBrandImage.Logo)
            restaurant.LogoUrl = cleaned;
        else
            restaurant.CoverImageUrl = cleaned;

        restaurant.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(ct);
        return Map(restaurant);
    }

    public async Task<RestaurantPhotoDto> AddPhotoAsync(
        Guid restaurantId,
        CreateRestaurantPhotoRequest request,
        CancellationToken ct = default)
    {
        await EnsureRestaurantExistsAsync(restaurantId, ct);

        var photo = new RestaurantPhoto
        {
            Id = Guid.NewGuid(),
            RestaurantId = restaurantId,
            Url = CleanUrl(request.Url, "Url")
                ?? throw new ValidationException("Url", "Provide a photo URL."),
            Caption = Clean(request.Caption),
            SortOrder = request.SortOrder,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.RestaurantPhotos.Add(photo);
        await _dbContext.SaveChangesAsync(ct);
        return Map(photo);
    }

    public async Task<string?> RemovePhotoAsync(Guid restaurantId, Guid photoId, CancellationToken ct = default)
    {
        var photo = await _dbContext.RestaurantPhotos
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Id == photoId && p.RestaurantId == restaurantId, ct)
            ?? throw new NotFoundException("Restaurant photo", photoId);

        var url = photo.Url;
        _dbContext.RestaurantPhotos.Remove(photo);
        await _dbContext.SaveChangesAsync(ct);
        return url;
    }

    public async Task<List<BranchDto>> GetBranchesAsync(Guid restaurantId, CancellationToken ct = default)
    {
        await EnsureRestaurantExistsAsync(restaurantId, ct);

        var branches = await _dbContext.Branches
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(b => b.RestaurantId == restaurantId)
            .OrderBy(b => b.Name)
            .ToListAsync(ct);

        return branches.Select(Map).ToList();
    }

    public async Task<List<ShiftResponse>> GetBranchShiftsAsync(
        Guid restaurantId,
        Guid branchId,
        CancellationToken ct = default)
    {
        await LoadBranchAsync(restaurantId, branchId, ct);

        var shifts = await _dbContext.Shifts
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => s.BranchId == branchId)
            .OrderBy(s => s.StartMinutes)
            .ThenBy(s => s.Name)
            .ToListAsync(ct);

        return shifts
            .Select(s => new ShiftResponse
            {
                Id = s.Id,
                Name = s.Name,
                StartMinutes = s.StartMinutes,
                EndMinutes = s.EndMinutes,
                IsActive = s.IsActive
            })
            .ToList();
    }

    public async Task<BranchDto> CreateBranchAsync(
        Guid restaurantId,
        CreateBranchRequest request,
        CancellationToken ct = default)
    {
        await EnsureRestaurantExistsAsync(restaurantId, ct);
        var code = await EnsureUniqueCodeAsync(restaurantId, request.Code, null, ct);

        var branch = new Branch
        {
            Id = Guid.NewGuid(),
            RestaurantId = restaurantId,
            Name = RequireText(request.Name, "Name"),
            Code = code,
            Phone = Clean(request.Phone),
            Address = Clean(request.Address),
            City = Clean(request.City),
            MapUrl = CleanUrl(request.MapUrl, "MapUrl"),
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Branches.Add(branch);
        await _dbContext.SaveChangesAsync(ct);
        return Map(branch);
    }

    public async Task<BranchDto> UpdateBranchAsync(
        Guid restaurantId,
        Guid branchId,
        UpdateBranchRequest request,
        CancellationToken ct = default)
    {
        var branch = await LoadBranchAsync(restaurantId, branchId, ct);

        if (request.Name is not null)
            branch.Name = RequireText(request.Name, "Name");

        if (request.Code is not null)
            branch.Code = await EnsureUniqueCodeAsync(restaurantId, request.Code, branch.Id, ct);

        if (request.Phone is not null) branch.Phone = Clean(request.Phone);
        if (request.Address is not null) branch.Address = Clean(request.Address);
        if (request.City is not null) branch.City = Clean(request.City);
        if (request.MapUrl is not null) branch.MapUrl = CleanUrl(request.MapUrl, "MapUrl");
        if (request.IsActive.HasValue) branch.IsActive = request.IsActive.Value;

        branch.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(ct);
        return Map(branch);
    }

    public async Task<BranchDto> SetBranchStatusAsync(
        Guid restaurantId,
        Guid branchId,
        bool isActive,
        CancellationToken ct = default)
    {
        var branch = await LoadBranchAsync(restaurantId, branchId, ct);
        branch.IsActive = isActive;
        branch.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(ct);
        return Map(branch);
    }

    private async Task<Restaurant> LoadRestaurantAsync(Guid restaurantId, CancellationToken ct)
    {
        return await _dbContext.Restaurants
            .IgnoreQueryFilters()
            .Include(r => r.Branches)
            .Include(r => r.Photos)
            .FirstOrDefaultAsync(r => r.Id == restaurantId, ct)
            ?? throw new NotFoundException("Restaurant", restaurantId);
    }

    private async Task<Branch> LoadBranchAsync(Guid restaurantId, Guid branchId, CancellationToken ct)
    {
        return await _dbContext.Branches
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(b => b.Id == branchId && b.RestaurantId == restaurantId, ct)
            ?? throw new NotFoundException("Branch", branchId);
    }

    private async Task EnsureRestaurantExistsAsync(Guid restaurantId, CancellationToken ct)
    {
        if (!await _dbContext.Restaurants.IgnoreQueryFilters().AnyAsync(r => r.Id == restaurantId, ct))
            throw new NotFoundException("Restaurant", restaurantId);
    }

    private async Task<string> EnsureUniqueSlugAsync(
        string? requestedSlug,
        string name,
        Guid? excludeRestaurantId,
        CancellationToken ct)
    {
        var baseSlug = Slugify(string.IsNullOrWhiteSpace(requestedSlug) ? name : requestedSlug);
        var candidate = baseSlug;
        var suffix = 2;

        while (await _dbContext.Restaurants
                   .IgnoreQueryFilters()
                   .AnyAsync(r => r.Slug == candidate && (!excludeRestaurantId.HasValue || r.Id != excludeRestaurantId), ct))
        {
            candidate = $"{baseSlug}-{suffix++}";
        }

        return candidate;
    }

    private async Task<string> EnsureUniqueCodeAsync(
        Guid restaurantId,
        string requestedCode,
        Guid? excludeBranchId,
        CancellationToken ct)
    {
        var code = RequireText(requestedCode, "Code").ToUpperInvariant();

        var exists = await _dbContext.Branches
            .IgnoreQueryFilters()
            .AnyAsync(b => b.RestaurantId == restaurantId && b.Code == code &&
                           (!excludeBranchId.HasValue || b.Id != excludeBranchId), ct);

        if (exists)
            throw new ConflictException("Branch", "Code", code);

        return code;
    }

    private static string RequireText(string? value, string field)
    {
        var text = value?.Trim();
        if (string.IsNullOrWhiteSpace(text))
            throw new ValidationException(field, $"{field} is required.");
        return text;
    }

    private static string? Clean(string? value)
    {
        if (value is null) return null;
        var trimmed = value.Trim();
        return trimmed.Length == 0 ? null : trimmed;
    }

    private static string? CleanUrl(string? value, string field)
    {
        var url = Clean(value);
        if (url is null) return null;

        if (url.StartsWith('/'))
            return url;

        if (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            return url;

        throw new ValidationException(field, "Use an http(s) URL or a site-relative path.");
    }

    private static string Slugify(string value)
    {
        var slug = Regex.Replace(value.Trim().ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
        return slug.Length == 0 ? "restaurant" : slug;
    }

    private static RestaurantDetailDto Map(Restaurant restaurant) => new()
    {
        Id = restaurant.Id,
        Name = restaurant.Name,
        Slug = restaurant.Slug,
        Description = restaurant.Description,
        Phone = restaurant.Phone,
        Email = restaurant.Email,
        Website = restaurant.Website,
        Address = restaurant.Address,
        City = restaurant.City,
        Country = restaurant.Country,
        LogoUrl = restaurant.LogoUrl,
        CoverImageUrl = restaurant.CoverImageUrl,
        IsActive = restaurant.IsActive,
        CreatedAt = restaurant.CreatedAt,
        UpdatedAt = restaurant.UpdatedAt,
        BranchCount = restaurant.Branches.Count,
        Branches = restaurant.Branches
            .OrderBy(b => b.Name)
            .Select(Map)
            .ToList(),
        Photos = restaurant.Photos
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.CreatedAt)
            .Select(Map)
            .ToList()
    };

    private static BranchDto Map(Branch branch) => new()
    {
        Id = branch.Id,
        RestaurantId = branch.RestaurantId,
        Name = branch.Name,
        Code = branch.Code,
        Phone = branch.Phone,
        Address = branch.Address,
        City = branch.City,
        MapUrl = branch.MapUrl,
        IsActive = branch.IsActive,
        CreatedAt = branch.CreatedAt,
        UpdatedAt = branch.UpdatedAt
    };

    private static RestaurantPhotoDto Map(RestaurantPhoto photo) => new()
    {
        Id = photo.Id,
        RestaurantId = photo.RestaurantId,
        Url = photo.Url,
        Caption = photo.Caption,
        SortOrder = photo.SortOrder,
        CreatedAt = photo.CreatedAt
    };
}
