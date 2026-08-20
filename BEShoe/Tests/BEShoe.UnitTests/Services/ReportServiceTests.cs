using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.Models;
using BEShoe.Services;
using BEShoe.UnitTests.TestHelpers;
using FluentAssertions;

namespace BEShoe.UnitTests.Services;

public class ReportServiceTests
{
    [Fact]
    public async Task GetDashboardReportAsync_WhenFilteringByQuarter_ShouldUseQuarterDateRange()
    {
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        database.Context.Orders.AddRange(
            CreateOrder(new DateTime(2026, 1, 10), Status.Success, 1_000_000),
            CreateOrder(new DateTime(2026, 2, 15), Status.InProgress, 500_000),
            CreateOrder(new DateTime(2026, 3, 20), Status.Success, 2_000_000),
            CreateOrder(new DateTime(2026, 4, 1), Status.Success, 4_000_000));
        await database.Context.SaveChangesAsync();

        var service = new ReportService(database.Context);
        var result = await service.GetDashboardReportAsync(new RevenueReportRequestDto
        {
            Quarter = 1,
            Year = 2026
        });

        result.Quarter.Should().Be(1);
        result.Year.Should().Be(2026);
        result.TotalOrders.Should().Be(3);
        result.SuccessOrders.Should().Be(2);
        result.TotalRevenue.Should().Be(3_000_000);
        result.DailyRevenue.Select(point => point.Label).Should().Equal("T1", "T2", "T3");
        result.DailyRevenue.Select(point => point.Revenue).Should().Equal(1_000_000, 0, 2_000_000);
    }

    private static Order CreateOrder(DateTime orderDate, Status status, decimal totalPrice)
    {
        return new Order
        {
            OrderDate = orderDate,
            Status = status,
            Fullname = "Test Customer",
            Totalprice = totalPrice,
            Subtotal = totalPrice
        };
    }
}
