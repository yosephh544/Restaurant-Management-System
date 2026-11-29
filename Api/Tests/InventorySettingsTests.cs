using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Implementation.Dtos.Configuration;
using RestaurantManagement.Implementation.Interfaces.Common;
using RestaurantManagement.Implementation.Services.Configuration;
using RestaurantManagement.Infrustructure.Common.Exceptions;
using RestaurantManagement.Infrustructure.Data;
using RestaurantManagement.Infrustructure.Models.Configuration;
using RestaurantManagement.Infrustructure.Models.Identity;
using Xunit;

namespace RestaurantManagement.Tests;

public sealed class InventorySettingsTests
{
    private sealed class Actor(Guid userId) : ICurrentUserService
    {
        public Guid? UserId => userId;
        public string Role => "SuperAdmin";
        public string? Phone => null;
        public bool IsAuthenticated => true;
        public bool HasPermission(string permission) => true;
    }

    private static RestaurantDbContext Database(string name)
    {
        var options = new DbContextOptionsBuilder<RestaurantDbContext>()
            .UseInMemoryDatabase(name)
            .Options;
        return new RestaurantDbContext(options);
    }

    [Fact]
    public async Task UpdatesInventorySettingsAndAuditsEachChangedKey()
    {
        var name = "InventorySettings_" + Guid.NewGuid().ToString("N");
        var admin = new User { Id = Guid.NewGuid(), FullName = "Admin", Username = "superadmin" };

        await using var db = Database(name);
        db.Users.Add(admin);
        db.RestaurantSettings.Add(new RestaurantSettings { Id = Guid.NewGuid() });
        await db.SaveChangesAsync();

        var service = new SettingsService(db, new Actor(admin.Id));

        var updated = await service.UpdateInventorySettingsAsync(new UpdateInventorySettingsRequest
        {
            Enabled = true,
            BlockNegativeStock = true,
            ApprovalThreshold = 250m
        });

        Assert.True(updated.InventoryEnabled);
        Assert.True(updated.InventoryBlockNegativeStock);
        Assert.Equal(250m, updated.InventoryAdjustmentApprovalThreshold);

        var audits = await db.InventorySettingAudits.ToListAsync();
        Assert.Equal(3, audits.Count);
        Assert.Contains(audits, a =>
            a.SettingKey == "inventory.enabled" && a.OldValue == "False" && a.NewValue == "True");
        Assert.Contains(audits, a =>
            a.SettingKey == "inventory.blockNegativeStock" && a.OldValue == "False" && a.NewValue == "True");
        Assert.Contains(audits, a =>
            a.SettingKey == "inventory.adjustmentApprovalThreshold" && a.OldValue == "0" && a.NewValue == "250");
        Assert.All(audits, a =>
        {
            Assert.Equal(admin.Id, a.ChangedByUserId);
            Assert.Equal("superadmin", a.ChangedByUsername);
        });
    }

    [Fact]
    public async Task DoesNotAuditUnchangedValues()
    {
        var name = "InventorySettings_" + Guid.NewGuid().ToString("N");
        var admin = new User { Id = Guid.NewGuid(), FullName = "Admin", Username = "superadmin" };

        await using var db = Database(name);
        db.Users.Add(admin);
        db.RestaurantSettings.Add(new RestaurantSettings
        {
            Id = Guid.NewGuid(),
            InventoryEnabled = true,
            InventoryBlockNegativeStock = true,
            InventoryAdjustmentApprovalThreshold = 250m
        });
        await db.SaveChangesAsync();

        var service = new SettingsService(db, new Actor(admin.Id));

        await service.UpdateInventorySettingsAsync(new UpdateInventorySettingsRequest
        {
            Enabled = true,
            BlockNegativeStock = true,
            ApprovalThreshold = 250m
        });

        Assert.Empty(await db.InventorySettingAudits.ToListAsync());

        await service.UpdateInventorySettingsAsync(new UpdateInventorySettingsRequest
        {
            Enabled = true,
            BlockNegativeStock = true,
            ApprovalThreshold = 400m
        });

        var audit = Assert.Single(await db.InventorySettingAudits.ToListAsync());
        Assert.Equal("inventory.adjustmentApprovalThreshold", audit.SettingKey);
        Assert.Equal("400", audit.NewValue);
    }

    [Fact]
    public async Task RejectsNegativeApprovalThreshold()
    {
        var name = "InventorySettings_" + Guid.NewGuid().ToString("N");
        var admin = new User { Id = Guid.NewGuid(), FullName = "Admin", Username = "superadmin" };

        await using var db = Database(name);
        db.Users.Add(admin);
        db.RestaurantSettings.Add(new RestaurantSettings { Id = Guid.NewGuid() });
        await db.SaveChangesAsync();

        var service = new SettingsService(db, new Actor(admin.Id));

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.UpdateInventorySettingsAsync(new UpdateInventorySettingsRequest
            {
                ApprovalThreshold = -1m
            }));
    }
}
