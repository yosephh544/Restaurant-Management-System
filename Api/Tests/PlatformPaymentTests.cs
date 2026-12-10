using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Implementation.Services.Configuration;
using RestaurantManagement.Infrustructure.Common.Exceptions;
using RestaurantManagement.Infrustructure.Data;
using RestaurantManagement.Infrustructure.Enums;
using RestaurantManagement.Infrustructure.Models.Configuration;
using Xunit;

namespace RestaurantManagement.Tests;

public sealed class PlatformPaymentTests
{
    private static RestaurantDbContext Database(string name)
        => new(new DbContextOptionsBuilder<RestaurantDbContext>()
            .UseInMemoryDatabase(name)
            .Options);

    private static async Task<RestaurantDbContext> SeededAsync()
    {
        var db = Database("PlatformPayments_" + Guid.NewGuid().ToString("N"));
        db.PaymentProviderSettings.AddRange(
            new PaymentProviderSetting
            {
                Id = Guid.NewGuid(), Code = WireFormat.BankCbe, Name = "Commercial Bank of Ethiopia",
                Kind = "BANK", ProbeUrl = "https://mbreciept.cbe.com.et/{reference}", SortOrder = 20
            },
            new PaymentProviderSetting
            {
                Id = Guid.NewGuid(), Code = WireFormat.BankTelebirr, Name = "Telebirr",
                Kind = "WALLET", ProbeUrl = "https://transactioninfo.ethiotelecom.et/receipt/{reference}", SortOrder = 10
            });
        await db.SaveChangesAsync();
        return db;
    }

    [Fact]
    public async Task ListsProvidersInDisplayOrder()
    {
        await using var db = await SeededAsync();
        var service = new PlatformPaymentService(db);

        var providers = await service.GetProvidersAsync();

        Assert.Equal(new[] { WireFormat.BankTelebirr, WireFormat.BankCbe }, providers.Select(p => p.Code));
        Assert.All(providers, provider => Assert.True(provider.IsAvailable));
    }

    [Fact]
    public async Task DisablingAProviderPersistsTheChoice()
    {
        await using var db = await SeededAsync();
        var service = new PlatformPaymentService(db);

        var updated = await service.SetAvailabilityAsync(WireFormat.BankTelebirr, false);

        Assert.False(updated.IsAvailable);
        var stored = await db.PaymentProviderSettings.AsNoTracking()
            .SingleAsync(p => p.Code == WireFormat.BankTelebirr);
        Assert.False(stored.IsAvailable);
    }

    [Fact]
    public async Task UnknownProviderIsReportedAsNotFound()
    {
        await using var db = await SeededAsync();
        var service = new PlatformPaymentService(db);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.SetAvailabilityAsync(WireFormat.BankArifPay, false));
    }
}
