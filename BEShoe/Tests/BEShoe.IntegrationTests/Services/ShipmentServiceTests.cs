using BEShoe.Enums;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Models;
using BEShoe.Services;
using FluentAssertions;

namespace BEShoe.IntegrationTests.Services;

public class ShipmentServiceTests
{
    [Fact]
    public async Task GetUserShipmentTrackingAsync_WhenShipmentBelongsToUser_ShouldReturnTracking()
    {
        // Arrange
        await using var database = await SqliteTestDatabase.CreateAsync();
        var owner = await TestDataFactory.CreateUserAsync(database);
        var shipment = await CreateShipmentAsync(database, owner);
        var service = new ShipmentService(database.Context);

        // Act
        var result = await service.GetUserShipmentTrackingAsync(shipment.Shipment_Id, owner.User_Id);

        // Assert
        result.Success.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.Shipment_Id.Should().Be(shipment.Shipment_Id);
        result.Data.Order_Id.Should().Be(shipment.Order_Id);
        result.Data.TrackingCode.Should().Be(shipment.TrackingCode);
    }

    [Fact]
    public async Task GetUserShipmentTrackingAsync_WhenShipmentBelongsToAnotherUser_ShouldNotExposeTracking()
    {
        // Arrange
        await using var database = await SqliteTestDatabase.CreateAsync();
        var owner = await TestDataFactory.CreateUserAsync(database);
        var anotherUser = await TestDataFactory.CreateUserAsync(database);
        var shipment = await CreateShipmentAsync(database, owner);
        var service = new ShipmentService(database.Context);

        // Act
        var result = await service.GetUserShipmentTrackingAsync(shipment.Shipment_Id, anotherUser.User_Id);

        // Assert
        result.Success.Should().BeFalse();
        result.Data.Should().BeNull();
    }

    private static async Task<Shipment> CreateShipmentAsync(SqliteTestDatabase database, User owner)
    {
        var order = new Order
        {
            User_Id = owner.User_Id,
            OrderDate = DateTime.Now,
            Fullname = owner.Fullname,
            Email = owner.Email,
            PhoneNumber = owner.Phone,
            Address = "1 Test Street",
            Totalprice = 1_000_000m,
            ShippingFee = 30_000m,
            Status = Status.Shipping
        };
        var carrier = new Carrier
        {
            CarrierName = "Test Carrier",
            ApiBaseUrl = "https://example.test/",
            Token = "test-token",
            ShopId = "test-shop",
            IsActive = true
        };

        database.Context.AddRange(order, carrier);
        await database.Context.SaveChangesAsync();

        var shipment = new Shipment
        {
            Order_Id = order.Order_Id,
            Carrier_Id = carrier.Carrier_Id,
            TrackingCode = "TEST-TRACKING",
            ExpectedDeliveryTime = DateTime.Now.AddDays(3),
            ActualShippingFee = 30_000m
        };

        database.Context.Shipments.Add(shipment);
        await database.Context.SaveChangesAsync();
        return shipment;
    }
}
