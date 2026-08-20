using BEShoe.DTO;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.IntegrationTests.Features.DiscountEvent;

public class DiscountEventServiceTests
{
    [Fact]
    public async Task Create_WhenPercentageExceedsOneHundred_ShouldReject()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        var result = await CreateService(database).CreateAsync(Request(101));

        result.Success.Should().BeFalse();
        (await database.Context.DiscountEvents.AnyAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task CreateAndGetDetail_ShouldPersistSelectedProducts()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);
        var service = CreateService(database);
        var dto = Request(20);
        dto.SelectedProductIds = new List<int> { catalog.Product.Product_Id };

        var created = await service.CreateAsync(dto);
        var eventId = await database.Context.DiscountEvents.Select(x => x.Event_Id).SingleAsync();
        var detail = await service.GetByIdAsync(eventId);

        created.Success.Should().BeTrue();
        detail.Success.Should().BeTrue();
        detail.Data!.Products.Should().ContainSingle(x => x.Product_Id == catalog.Product.Product_Id);
    }

    [Fact]
    public async Task Update_ShouldReplaceSelectedProducts()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var first = await TestDataFactory.CreateCatalogAsync(database);
        var second = await TestDataFactory.CreateCatalogAsync(database);
        var service = CreateService(database);
        var create = Request(10);
        create.SelectedProductIds = new List<int> { first.Product.Product_Id };
        await service.CreateAsync(create);
        var eventId = await database.Context.DiscountEvents.Select(x => x.Event_Id).SingleAsync();
        var update = Request(15);
        update.EventName = "Updated event";
        update.SelectedProductIds = new List<int> { second.Product.Product_Id };

        var result = await service.UpdateAsync(eventId, update);

        result.Success.Should().BeTrue();
        var selected = await database.Context.EventDetails
            .Where(x => x.Event_Id == eventId)
            .Select(x => x.Product_ID)
            .ToListAsync();
        selected.Should().Equal(second.Product.Product_Id);
    }

    [Fact]
    public async Task Delete_ShouldRemoveEventAndDetails()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);
        var service = CreateService(database);
        var dto = Request(10);
        dto.SelectedProductIds = new List<int> { catalog.Product.Product_Id };
        await service.CreateAsync(dto);
        var eventId = await database.Context.DiscountEvents.Select(x => x.Event_Id).SingleAsync();

        var result = await service.DeleteAsync(eventId);

        result.Success.Should().BeTrue();
        (await database.Context.EventDetails.AnyAsync()).Should().BeFalse();
    }

    private static DiscountEventService CreateService(SqliteTestDatabase database) =>
        new(database.Context, new PriceService(database.Context));

    private static DiscountEventRequestDto Request(double value) => new()
    {
        EventName = $"Event-{Guid.NewGuid():N}",
        Description = "Integration test",
        DiscountType = 1,
        DiscountValue = value,
        StartDate = DateTime.Now.AddDays(-1),
        EndDate = DateTime.Now.AddDays(1),
        IsActive = true
    };
}
