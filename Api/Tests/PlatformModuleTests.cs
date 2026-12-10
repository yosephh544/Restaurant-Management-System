using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Implementation.Dtos.Tenancy;
using RestaurantManagement.Implementation.Services.Tenancy;
using RestaurantManagement.Infrustructure.Data;
using RestaurantManagement.Infrustructure.Models.Tenancy;
using Xunit;

namespace RestaurantManagement.Tests;

public sealed class PlatformModuleTests
{
    private static RestaurantDbContext Database(string name)
        => new(new DbContextOptionsBuilder<RestaurantDbContext>()
            .UseInMemoryDatabase(name)
            .Options);

    [Fact]
    public async Task EnablingRestaurantModuleUpdatesTheRestaurantFlag()
    {
        var restaurantId = Guid.NewGuid();

        await using var db = Database("PlatformModules_" + Guid.NewGuid().ToString("N"));
        db.Restaurants.Add(new Restaurant
        {
            Id = restaurantId, Name = "Test", Slug = "test", IsActive = true, InventoryAllowed = false
        });
        await db.SaveChangesAsync();

        var service = new PlatformService(db);
        var detail = await service.SetRestaurantModulesAsync(restaurantId,
            new UpdateRestaurantModulesRequest { InventoryAllowed = true });

        Assert.True(detail.InventoryAllowed);
        Assert.True((await db.Restaurants.AsNoTracking().SingleAsync()).InventoryAllowed);
    }

    [Fact]
    public async Task DisablingRestaurantModuleUpdatesTheRestaurantFlag()
    {
        var restaurantId = Guid.NewGuid();

        await using var db = Database("PlatformModules_" + Guid.NewGuid().ToString("N"));
        db.Restaurants.Add(new Restaurant
        {
            Id = restaurantId, Name = "Test", Slug = "test", IsActive = true, InventoryAllowed = true
        });
        await db.SaveChangesAsync();

        var service = new PlatformService(db);
        var detail = await service.SetRestaurantModulesAsync(restaurantId,
            new UpdateRestaurantModulesRequest { InventoryAllowed = false });

        Assert.False(detail.InventoryAllowed);
        Assert.False((await db.Restaurants.AsNoTracking().SingleAsync()).InventoryAllowed);
    }
}
