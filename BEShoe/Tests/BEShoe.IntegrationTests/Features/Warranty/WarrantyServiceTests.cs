using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.IntegrationTests.Features.Warranty;

public class WarrantyServiceTests
{
    [Fact]
    public async Task Policy_ShouldDefaultToSixMonthsAndAllowOneToTwelveMonths()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new WarrantyService(database.Context);

        var initial = await service.GetPolicyAsync();
        var invalid = await service.UpdatePolicyAsync(new UpdateWarrantyPolicyDto { WarrantyMonths = 13 });
        var valid = await service.UpdatePolicyAsync(new UpdateWarrantyPolicyDto { WarrantyMonths = 9 });

        initial.WarrantyMonths.Should().Be(6);
        invalid.Success.Should().BeFalse();
        valid.Success.Should().BeTrue();
        (await service.GetPolicyAsync()).WarrantyMonths.Should().Be(9);
    }

    [Fact]
    public async Task Eligibility_ShouldUseWarrantySnapshotStoredOnOrder()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var testData = await AfterSalesTestDataFactory.CreateCompletedOrderAsync(
            database,
            user,
            orderDate: DateTime.Now.AddMonths(-4),
            warrantyMonths: 6);
        var service = new WarrantyService(database.Context);
        await service.UpdatePolicyAsync(new UpdateWarrantyPolicyDto { WarrantyMonths = 3 });

        var result = await service.GetEligibilityAsync(testData.Order.Order_Id, user.User_Id);

        result.Success.Should().BeTrue();
        result.Data!.CanCreateRequest.Should().BeTrue();
        result.Data.Items.Single().WarrantyDeadline.Should()
            .BeCloseTo(testData.Order.OrderDate.AddMonths(6), TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Eligibility_ShouldRejectExpiredWarranty()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var testData = await AfterSalesTestDataFactory.CreateCompletedOrderAsync(
            database,
            user,
            orderDate: DateTime.Now.AddMonths(-7),
            warrantyMonths: 6);

        var result = await new WarrantyService(database.Context)
            .GetEligibilityAsync(testData.Order.Order_Id, user.User_Id);

        result.Data!.CanCreateRequest.Should().BeFalse();
        result.Data.Items.Single().IneligibleReason.Should().Contain("hết hạn bảo hành");
    }

    [Fact]
    public async Task Create_ShouldPersistRequestAndReduceRemainingEligibility()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var testData = await AfterSalesTestDataFactory.CreateCompletedOrderAsync(database, user);
        var service = new WarrantyService(database.Context);

        var create = await service.CreateAsync(new CreateWarrantyRequestDto
        {
            Order_Id = testData.Order.Order_Id,
            Reason = "Loi de giay",
            Items = new List<CreateWarrantyRequestItemDto>
            {
                new() { OrderDetail_Id = testData.OrderDetail.OrderDetail_Id, Quantity = 1 }
            }
        }, user.User_Id);
        var eligibility = await service.GetEligibilityAsync(testData.Order.Order_Id, user.User_Id);

        create.Success.Should().BeTrue();
        var saved = await database.Context.WarrantyRequests.Include(x => x.Items).SingleAsync();
        saved.Status.Should().Be(WarrantyStatus.Requested);
        saved.Items.Should().ContainSingle(x => x.RequestedQuantity == 1);
        eligibility.Data!.Items.Single().EligibleQuantity.Should().Be(1);
    }

    [Fact]
    public async Task Review_ShouldApproveEachSelectedItem()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var testData = await AfterSalesTestDataFactory.CreateCompletedOrderAsync(database, user);
        var service = new WarrantyService(database.Context);
        var create = await service.CreateAsync(new CreateWarrantyRequestDto
        {
            Order_Id = testData.Order.Order_Id,
            Reason = "Review warranty",
            Items = new List<CreateWarrantyRequestItemDto>
            {
                new() { OrderDetail_Id = testData.OrderDetail.OrderDetail_Id, Quantity = 1 }
            }
        }, user.User_Id);
        var itemId = await database.Context.WarrantyRequestItems
            .Select(x => x.WarrantyRequestItem_Id)
            .SingleAsync();

        var result = await service.ReviewAsync(create.RequestId!.Value, new ReviewWarrantyRequestDto
        {
            Items = new List<ReviewWarrantyRequestItemDto>
            {
                new() { WarrantyRequestItem_Id = itemId, ApprovedQuantity = 1 }
            }
        });

        result.Success.Should().BeTrue();
        (await database.Context.WarrantyRequests.FindAsync(create.RequestId.Value))!.Status
            .Should().Be(WarrantyStatus.Approved);
    }

    [Fact]
    public async Task Cancel_ShouldReleaseQuantityForNewRequest()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var testData = await AfterSalesTestDataFactory.CreateCompletedOrderAsync(database, user, quantity: 1);
        var service = new WarrantyService(database.Context);
        var create = await service.CreateAsync(new CreateWarrantyRequestDto
        {
            Order_Id = testData.Order.Order_Id,
            Reason = "Cancel warranty",
            Items = new List<CreateWarrantyRequestItemDto>
            {
                new() { OrderDetail_Id = testData.OrderDetail.OrderDetail_Id, Quantity = 1 }
            }
        }, user.User_Id);

        (await service.GetEligibilityAsync(testData.Order.Order_Id, user.User_Id))
            .Data!.CanCreateRequest.Should().BeFalse();
        var canceled = await service.CancelAsync(create.RequestId!.Value, user.User_Id);
        var afterCancel = await service.GetEligibilityAsync(testData.Order.Order_Id, user.User_Id);

        canceled.Success.Should().BeTrue();
        afterCancel.Data!.CanCreateRequest.Should().BeTrue();
    }
}
