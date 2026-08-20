using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Models;
using BEShoe.Services;
using ClosedXML.Excel;
using FluentAssertions;

namespace BEShoe.IntegrationTests.Features.Report;

public class ReportServiceTests
{
    [Fact]
    public async Task Dashboard_ByMonth_CountsStatusesAndRevenueFromCompletedOrdersOnly()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Context.Orders.AddRange(
            CreateOrder(new DateTime(2026, 8, 1), Status.Success, 2_000_000),
            CreateOrder(new DateTime(2026, 8, 2), Status.Success, 1_000_000),
            CreateOrder(new DateTime(2026, 8, 3), Status.InProgress, 5_000_000),
            CreateOrder(new DateTime(2026, 9, 1), Status.Success, 9_000_000));
        await database.Context.SaveChangesAsync();
        var service = new ReportService(database.Context);

        var result = await service.GetDashboardReportAsync(new RevenueReportRequestDto { Month = 8, Year = 2026 });

        result.TotalOrders.Should().Be(3);
        result.SuccessOrders.Should().Be(2);
        result.PendingOrders.Should().Be(1);
        result.TotalRevenue.Should().Be(3_000_000);
        result.AverageOrderValue.Should().Be(1_500_000);
        result.DailyRevenue.Should().HaveCount(31);
        result.DailyRevenue.Single(point => point.Label == "01").Revenue.Should().Be(2_000_000);
        result.StatusCounts.Single(item => item.Status == nameof(Status.InProgress)).Count.Should().Be(1);
    }

    [Fact]
    public async Task Dashboard_WithProductSales_ReturnsTopProductsAndRecentOrders()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database, price: 1_000_000);
        var order = CreateOrder(new DateTime(2026, 8, 15), Status.Success, 2_000_000);
        database.Context.Orders.Add(order);
        await database.Context.SaveChangesAsync();
        database.Context.OrderDetails.Add(new OrderDetail
        {
            Order_Id = order.Order_Id,
            ProductDetail_Id = catalog.ProductDetail.ProductDetail_Id,
            Quantity = 2,
            Price = 1_000_000
        });
        await database.Context.SaveChangesAsync();
        var service = new ReportService(database.Context);

        var result = await service.GetDashboardReportAsync(new RevenueReportRequestDto { Month = 8, Year = 2026 });

        result.TopProducts.Should().ContainSingle();
        result.TopProducts[0].ProductId.Should().Be(catalog.Product.Product_Id);
        result.TopProducts[0].QuantitySold.Should().Be(2);
        result.TopProducts[0].Revenue.Should().Be(2_000_000);
        result.RecentOrders.Should().ContainSingle(item => item.OrderId == order.Order_Id);
    }

    [Fact]
    public async Task ExportRevenue_CreatesReadableExcelContainingOnlyCompletedOrders()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Context.Orders.AddRange(
            CreateOrder(new DateTime(2026, 8, 10), Status.Success, 2_500_000),
            CreateOrder(new DateTime(2026, 8, 11), Status.Canceled, 9_000_000));
        await database.Context.SaveChangesAsync();
        var service = new ReportService(database.Context);

        var result = await service.GenerateRevenueReportAsync(new RevenueReportRequestDto { Month = 8, Year = 2026 });

        result.ContentType.Should().Be("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        result.FileName.Should().Contain("T8_2026").And.EndWith(".xlsx");
        result.FileContent.Should().NotBeEmpty();

        using var stream = new MemoryStream(result.FileContent);
        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheet("DoanhThu_T8_2026");
        worksheet.Cell(1, 1).GetString().Should().Be("Mã Đơn Hàng");
        worksheet.Cell(2, 6).GetValue<decimal>().Should().Be(2_500_000);
        worksheet.Cell(3, 5).GetString().Should().Be("TỔNG CỘNG:");
        worksheet.Cell(3, 6).GetValue<decimal>().Should().Be(2_500_000);
    }

    private static BEShoe.Models.Order CreateOrder(DateTime date, Status status, decimal totalPrice) => new()
    {
        OrderDate = date,
        Status = status,
        Fullname = "Report Customer",
        Email = "report@example.test",
        PhoneNumber = "0123456789",
        Address = "180 Cao Lo",
        ShippingFee = 30_000,
        Totalprice = totalPrice,
        Subtotal = totalPrice - 30_000
    };
}
