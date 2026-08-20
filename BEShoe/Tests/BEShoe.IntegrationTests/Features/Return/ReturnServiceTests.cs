using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.IntegrationTests.Features.Return;

public class ReturnServiceTests
{
    [Fact]
    public async Task Policy_ShouldPersistUpdatedReturnWindowDays()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new ReturnService(database.Context);

        var initial = await service.GetPolicyAsync();
        var update = await service.UpdatePolicyAsync(new UpdateReturnPolicyDto { ReturnWindowDays = 12 });
        var saved = await database.Context.ReturnPolicies.AsNoTracking().SingleAsync();

        initial.ReturnWindowDays.Should().Be(5);
        update.Success.Should().BeTrue();
        update.Data!.ReturnWindowDays.Should().Be(12);
        saved.ReturnWindowDays.Should().Be(12);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(366)]
    public async Task Policy_ShouldRejectDaysOutsideAllowedRange(int days)
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        var result = await new ReturnService(database.Context)
            .UpdatePolicyAsync(new UpdateReturnPolicyDto { ReturnWindowDays = days });

        result.Success.Should().BeFalse();
        (await database.Context.ReturnPolicies.AsNoTracking().SingleAsync()).ReturnWindowDays.Should().Be(5);
    }

    [Fact]
    public async Task Eligibility_ShouldKeepOrderSnapshotWhenGlobalPolicyChanges()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var testData = await AfterSalesTestDataFactory.CreateCompletedOrderAsync(
            database,
            user,
            deliveredAt: DateTime.Now.AddDays(-7));
        var service = new ReturnService(database.Context);

        var beforeUpdate = await service.GetEligibilityAsync(testData.Order.Order_Id, user.User_Id);
        await service.UpdatePolicyAsync(new UpdateReturnPolicyDto { ReturnWindowDays = 10 });
        var afterUpdate = await service.GetEligibilityAsync(testData.Order.Order_Id, user.User_Id);

        beforeUpdate.Data!.CanCreateRequest.Should().BeFalse();
        afterUpdate.Data!.CanCreateRequest.Should().BeFalse();
        afterUpdate.Data.Items.Single().ReturnDeadline.Should().BeCloseTo(
            testData.Order.DeliveredAt!.Value.AddDays(testData.Order.ReturnWindowDays),
            TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Eligibility_ShouldAllowDeliveredItemInsideReturnWindow()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var testData = await AfterSalesTestDataFactory.CreateCompletedOrderAsync(database, user);

        var result = await new ReturnService(database.Context)
            .GetEligibilityAsync(testData.Order.Order_Id, user.User_Id);

        result.Success.Should().BeTrue();
        result.Data!.CanCreateRequest.Should().BeTrue();
        result.Data.Items.Should().ContainSingle(x => x.EligibleQuantity == 2 && x.IsEligible);
    }

    [Fact]
    public async Task Eligibility_ShouldRejectItemOutsideReturnWindow()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var testData = await AfterSalesTestDataFactory.CreateCompletedOrderAsync(
            database,
            user,
            deliveredAt: DateTime.Now.AddDays(-10));

        var result = await new ReturnService(database.Context)
            .GetEligibilityAsync(testData.Order.Order_Id, user.User_Id);

        result.Data!.CanCreateRequest.Should().BeFalse();
        result.Data.Items.Single().IneligibleReason.Should().Contain("quá hạn");
    }

    [Fact]
    public async Task Create_ShouldPersistRequestAndReserveSelectedQuantity()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var testData = await AfterSalesTestDataFactory.CreateCompletedOrderAsync(database, user);
        var service = new ReturnService(database.Context);

        var create = await service.CreateAsync(new CreateReturnRequestDto
        {
            Order_Id = testData.Order.Order_Id,
            Reason = "San pham bi loi",
            Items = new List<CreateReturnRequestItemDto>
            {
                new() { OrderDetail_Id = testData.OrderDetail.OrderDetail_Id, Quantity = 1 }
            }
        }, user.User_Id);
        var eligibility = await service.GetEligibilityAsync(testData.Order.Order_Id, user.User_Id);

        create.Success.Should().BeTrue();
        create.RequestId.Should().NotBeNull();
        var saved = await database.Context.ReturnRequests.Include(x => x.Items).SingleAsync();
        saved.Status.Should().Be(ReturnStatus.Requested);
        saved.Items.Should().ContainSingle(x => x.RequestedQuantity == 1);
        eligibility.Data!.Items.Single().EligibleQuantity.Should().Be(1);
    }

    [Fact]
    public async Task Create_ShouldRejectQuantityAboveEligibility()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var testData = await AfterSalesTestDataFactory.CreateCompletedOrderAsync(database, user, quantity: 1);

        var result = await new ReturnService(database.Context).CreateAsync(new CreateReturnRequestDto
        {
            Order_Id = testData.Order.Order_Id,
            Reason = "Return too many",
            Items = new List<CreateReturnRequestItemDto>
            {
                new() { OrderDetail_Id = testData.OrderDetail.OrderDetail_Id, Quantity = 2 }
            }
        }, user.User_Id);

        result.Success.Should().BeFalse();
        database.Context.ReturnRequests.Should().BeEmpty();
    }

    [Fact]
    public async Task Review_ShouldRejectIncompleteDecisionsAndAcceptCompleteReview()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var testData = await AfterSalesTestDataFactory.CreateCompletedOrderAsync(database, user);
        var service = new ReturnService(database.Context);
        var create = await service.CreateAsync(new CreateReturnRequestDto
        {
            Order_Id = testData.Order.Order_Id,
            Reason = "Review test",
            Items = new List<CreateReturnRequestItemDto>
            {
                new() { OrderDetail_Id = testData.OrderDetail.OrderDetail_Id, Quantity = 1 }
            }
        }, user.User_Id);
        var itemId = await database.Context.ReturnRequestItems.Select(x => x.ReturnRequestItem_Id).SingleAsync();

        var incomplete = await service.ReviewAsync(create.RequestId!.Value, new ReviewReturnRequestDto());
        var valid = await service.ReviewAsync(create.RequestId.Value, new ReviewReturnRequestDto
        {
            Items = new List<ReviewReturnRequestItemDto>
            {
                new() { ReturnRequestItem_Id = itemId, ApprovedQuantity = 1 }
            }
        });

        incomplete.Success.Should().BeFalse();
        valid.Success.Should().BeTrue();
        (await database.Context.ReturnRequests.FindAsync(create.RequestId.Value))!.Status
            .Should().Be(ReturnStatus.Approved);
    }

    [Fact]
    public async Task Cancel_ShouldOnlyAllowOwnerWhileRequested()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var owner = await TestDataFactory.CreateUserAsync(database);
        var otherUser = await TestDataFactory.CreateUserAsync(database);
        var testData = await AfterSalesTestDataFactory.CreateCompletedOrderAsync(database, owner);
        var service = new ReturnService(database.Context);
        var create = await service.CreateAsync(new CreateReturnRequestDto
        {
            Order_Id = testData.Order.Order_Id,
            Reason = "Cancel test",
            Items = new List<CreateReturnRequestItemDto>
            {
                new() { OrderDetail_Id = testData.OrderDetail.OrderDetail_Id, Quantity = 1 }
            }
        }, owner.User_Id);

        var denied = await service.CancelAsync(create.RequestId!.Value, otherUser.User_Id);
        var canceled = await service.CancelAsync(create.RequestId.Value, owner.User_Id);

        denied.Success.Should().BeFalse();
        canceled.Success.Should().BeTrue();
        (await database.Context.ReturnRequests.FindAsync(create.RequestId.Value))!.Status
            .Should().Be(ReturnStatus.Canceled);
    }
}
