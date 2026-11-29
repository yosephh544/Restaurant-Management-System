using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Implementation.Dtos.Billing;
using RestaurantManagement.Implementation.Interfaces.Common;
using RestaurantManagement.Implementation.Services.Billing;
using RestaurantManagement.Infrustructure.Data;
using RestaurantManagement.Infrustructure.Enums.Orders;
using RestaurantManagement.Infrustructure.Models.Menu;
using RestaurantManagement.Infrustructure.Models.Orders;
using Xunit;

namespace RestaurantManagement.Tests;

public sealed class OperationsReportTests
{
    private sealed class Actor : ICurrentUserService
    {
        public Guid? UserId => null;
        public string Role => "Manager";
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
    public async Task FindsPeakHourTopItemsAndNeverOrderedMenuItems()
    {
        var name = "OperationsReport_" + Guid.NewGuid().ToString("N");
        var waiterId = Guid.NewGuid();
        var burger = new MenuItem { Id = Guid.NewGuid(), Name = "Burger", IsAvailable = true };
        var pizza = new MenuItem { Id = Guid.NewGuid(), Name = "Pizza", IsAvailable = true };
        var shiro = new MenuItem { Id = Guid.NewGuid(), Name = "Shiro", IsAvailable = true };
        var day = new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc);

        await using (var db = Database(name))
        {
            db.MenuItems.AddRange(burger, pizza, shiro);

            Order Order(DateTime at, params (MenuItem Item, int Quantity)[] lines)
            {
                var order = new Order
                {
                    Id = Guid.NewGuid(),
                    OrderNumber = "O-" + Guid.NewGuid().ToString("N")[..8],
                    TableNumber = "T1",
                    WaiterId = waiterId,
                    OrderStatus = OrderStatus.Served,
                    PaymentStatus = PaymentStatus.Paid,
                    CreatedAt = at
                };
                order.OrderItems = lines.Select(line => new OrderItem
                {
                    Id = Guid.NewGuid(),
                    OrderId = order.Id,
                    MenuItemId = line.Item.Id,
                    MenuItem = line.Item,
                    Quantity = line.Quantity
                }).ToList();
                return order;
            }

            var cancelled = Order(day.AddHours(13), (pizza, 5));
            cancelled.OrderStatus = OrderStatus.CancelledByKitchen;

            db.Orders.AddRange(
                Order(day.AddHours(12).AddMinutes(10), (burger, 2)),
                Order(day.AddHours(12).AddMinutes(50), (burger, 1), (pizza, 1)),
                Order(day.AddHours(18), (pizza, 1)),
                cancelled);
            await db.SaveChangesAsync();
        }

        await using (var db = Database(name))
        {
            var service = new ReportService(db, new Actor());
            var report = await service.GetOperationsReportAsync(new ReportDateRangeRequest
            {
                From = day,
                To = day,
                TimezoneOffsetMinutes = 0
            });

            Assert.Equal(12, report.PeakHour);
            Assert.Equal(2, report.PeakHourOrders);
            Assert.Equal("2026-11-29", report.PeakDay);
            Assert.Equal(3, report.PeakDayOrders);
            Assert.Equal(5, report.ItemsSold);

            var top = Assert.Single(report.TopItems, item => item.Name == "Burger");
            Assert.Equal(3, top.Quantity);
            Assert.Equal(2, top.Orders);

            var never = Assert.Single(report.NeverOrderedItems);
            Assert.Equal("Shiro", never.Name);
            Assert.Equal(1, report.NeverOrderedCount);
        }
    }
}
