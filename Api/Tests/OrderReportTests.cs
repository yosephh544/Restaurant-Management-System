using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Implementation.Dtos.Billing;
using RestaurantManagement.Implementation.Interfaces.Common;
using RestaurantManagement.Implementation.Services.Billing;
using RestaurantManagement.Infrustructure.Data;
using RestaurantManagement.Infrustructure.Enums.Orders;
using RestaurantManagement.Infrustructure.Models.Identity;
using RestaurantManagement.Infrustructure.Models.Menu;
using RestaurantManagement.Infrustructure.Models.Orders;
using Xunit;

namespace RestaurantManagement.Tests;

public sealed class OrderReportTests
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
    public async Task FiltersOrdersBySingleOrMultipleMenuItems()
    {
        var name = "OrderReport_" + Guid.NewGuid().ToString("N");
        var waiter = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Abebe",
            Username = "abebe"
        };
        var waiterId = waiter.Id;
        var burger = new MenuItem { Id = Guid.NewGuid(), Name = "Burger" };
        var pizza = new MenuItem { Id = Guid.NewGuid(), Name = "Pizza" };
        var water = new MenuItem { Id = Guid.NewGuid(), Name = "Water" };
        var day = new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc);

        await using (var db = Database(name))
        {
            db.Users.Add(waiter);
            db.MenuItems.AddRange(burger, pizza, water);

            Order Order(DateTime at, decimal total, params (MenuItem Item, int Quantity)[] lines)
            {
                var order = new Order
                {
                    Id = Guid.NewGuid(),
                    OrderNumber = "O-" + Guid.NewGuid().ToString("N")[..8],
                    TableNumber = "T1",
                    WaiterId = waiterId,
                    OrderStatus = OrderStatus.Served,
                    PaymentStatus = PaymentStatus.Paid,
                    GrandTotal = total,
                    CreatedAt = at
                };
                order.OrderItems = lines.Select(line => new OrderItem
                {
                    Id = Guid.NewGuid(),
                    OrderId = order.Id,
                    MenuItemId = line.Item.Id,
                    MenuItem = line.Item,
                    Quantity = line.Quantity,
                    UnitPrice = 100m
                }).ToList();
                return order;
            }

            var burgerAndPizza = Order(day.AddHours(12), 300m, (burger, 2), (pizza, 1));
            var pizzaOnly = Order(day.AddHours(13), 300m, (pizza, 3));
            var waterOnly = Order(day.AddHours(14), 100m, (water, 1));

            db.Orders.AddRange(burgerAndPizza, pizzaOnly, waterOnly);
            await db.SaveChangesAsync();
        }

        await using (var db = Database(name))
        {
            var service = new ReportService(db, new Actor());

            var unfiltered = await service.GetOrderReportAsync(new ReportDateRangeRequest
            {
                From = day,
                To = day
            });
            Assert.Equal(3, unfiltered.TotalOrders);

            var single = await service.GetOrderReportAsync(new ReportDateRangeRequest
            {
                From = day,
                To = day,
                MenuItemIds = new List<Guid> { pizza.Id }
            });
            Assert.Equal(2, single.TotalOrders);
            Assert.All(single.Orders, row => Assert.Single(row.MatchedItems));
            Assert.Contains(single.Orders, row =>
                row.MatchedItems.Any(item => item.MenuItemId == pizza.Id && item.Quantity == 3));

            var multiple = await service.GetOrderReportAsync(new ReportDateRangeRequest
            {
                From = day,
                To = day,
                MenuItemIds = new List<Guid> { burger.Id, water.Id }
            });
            Assert.Equal(2, multiple.TotalOrders);
            var burgerOrder = multiple.Orders.Single(row => row.MatchedItems.Any(item => item.MenuItemId == burger.Id));
            Assert.Single(burgerOrder.MatchedItems);
            Assert.Equal(burger.Id, burgerOrder.MatchedItems[0].MenuItemId);
            Assert.Equal(2, burgerOrder.MatchedItems[0].Quantity);
            Assert.Contains(multiple.Orders, row => row.MatchedItems.Any(item => item.MenuItemId == water.Id));

            var all = await service.GetOrderReportAsync(new ReportDateRangeRequest
            {
                From = day,
                To = day
            });
            Assert.Equal(3, all.TotalOrders);
            Assert.All(all.Orders, row => Assert.Empty(row.MatchedItems));
        }
    }
}
