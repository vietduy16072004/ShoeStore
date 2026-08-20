using BEShoe.Enums;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Models;
using BEShoe.Services;
using FluentAssertions;

namespace BEShoe.IntegrationTests.Features.Shipment;

public class ShipmentServiceTests
{
    [Fact]
    public async Task GetAll_WhenMultipleShipmentsExist_ReturnsNewestFirstWithCustomerAndCarrier()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var customer = await TestDataFactory.CreateUserAsync(database);
        var first = await CreateShipmentAsync(database, customer, "TRACK-OLD");
        var newest = await CreateShipmentAsync(database, customer, "TRACK-NEW");
        var service = new ShipmentService(database.Context);

        var result = (await service.GetAllShipmentsAsync()).ToList();

        result.Should().HaveCount(2);
        result.Select(item => item.Shipment_Id).Should().Equal(newest.Shipment_Id, first.Shipment_Id);
        result[0].CustomerName.Should().Be(customer.Fullname);
        result[0].CarrierName.Should().Be("GHN Test");
    }

    [Fact]
    public async Task GetTracking_WhenShipmentExists_ReturnsShippingLogsNewestFirst()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var customer = await TestDataFactory.CreateUserAsync(database);
        var shipment = await CreateShipmentAsync(database, customer, "TRACK-001");
        database.Context.HistoryShippings.AddRange(
            new HistoryShipping
            {
                Shipment_Id = shipment.Shipment_Id,
                Status = "picked",
                Timestamp = new DateTime(2026, 8, 1, 8, 0, 0)
            },
            new HistoryShipping
            {
                Shipment_Id = shipment.Shipment_Id,
                Status = "delivering",
                Timestamp = new DateTime(2026, 8, 2, 9, 0, 0)
            });
        await database.Context.SaveChangesAsync();
        var service = new ShipmentService(database.Context);

        var result = await service.GetShipmentTrackingAsync(shipment.Shipment_Id);

        result.Success.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.ShippingLogs.Select(log => log.Status).Should().Equal("delivering", "picked");
    }

    [Fact]
    public async Task GetTracking_WhenShipmentDoesNotExist_ReturnsBusinessFailure()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new ShipmentService(database.Context);

        var result = await service.GetShipmentTrackingAsync(999_999);

        result.Success.Should().BeFalse();
        result.Data.Should().BeNull();
        result.Message.Should().Contain("Không tìm thấy");
    }

    private static async Task<BEShoe.Models.Shipment> CreateShipmentAsync(
        SqliteTestDatabase database,
        BEShoe.Models.User customer,
        string trackingCode)
    {
        var order = new BEShoe.Models.Order
        {
            User_Id = customer.User_Id,
            OrderDate = DateTime.Now,
            Fullname = customer.Fullname,
            Email = customer.Email,
            PhoneNumber = customer.Phone,
            Address = "180 Cao Lo",
            Totalprice = 1_030_000,
            ShippingFee = 30_000,
            Status = Status.Shipping
        };
        var carrier = new Carrier
        {
            CarrierName = "GHN Test",
            ApiBaseUrl = "https://example.test",
            Token = "token",
            ShopId = "shop",
            IsActive = true
        };
        database.Context.AddRange(order, carrier);
        await database.Context.SaveChangesAsync();

        var shipment = new BEShoe.Models.Shipment
        {
            Order_Id = order.Order_Id,
            Carrier_Id = carrier.Carrier_Id,
            TrackingCode = trackingCode,
            ExpectedDeliveryTime = DateTime.Now.AddDays(3),
            ActualShippingFee = 30_000
        };
        database.Context.Shipments.Add(shipment);
        await database.Context.SaveChangesAsync();
        return shipment;
    }
}
