using BEShoe.Enums;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Models;
using BEShoe.Services;
using FluentAssertions;

namespace BEShoe.IntegrationTests.Features.Catalog;

public class CatalogServiceTests
{
    [Fact]
    public async Task GetProducts_ShouldFilterBySearchBrandCategoryAndPrice()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database, price: 1_000_000m);
        var service = new CatalogService(database.Context, new PriceService(database.Context));

        var result = await service.GetProductsAsync(
            catalog.Product.Product_Name,
            catalog.Product.Brand_Id,
            catalog.Product.Category_Id,
            900_000m,
            1_100_000m,
            1,
            12);

        result.Items.Should().ContainSingle(x => x.Product_Id == catalog.Product.Product_Id);
        result.TotalItems.Should().Be(1);
    }

    [Fact]
    public async Task GetProducts_ShouldExcludeNonSellingProducts()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);
        catalog.Product.Status = StatusProduct.OutOfStock;
        await database.Context.SaveChangesAsync();

        var result = await new CatalogService(database.Context, new PriceService(database.Context))
            .GetProductsAsync(null, null, null, null, null, 1, 12);

        result.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task GetActiveSaleEvents_ShouldReturnOnlyActiveCurrentEvents()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);
        var active = new BEShoe.Models.DiscountEvent
        {
            EventName = "Current",
            Description = "Currently active discount event",
            DiscountType = 1,
            DiscountValue = 10,
            StartDate = DateTime.Now.AddDays(-1),
            EndDate = DateTime.Now.AddDays(1),
            IsActive = true
        };
        var expired = new BEShoe.Models.DiscountEvent
        {
            EventName = "Expired",
            Description = "Expired discount event",
            DiscountType = 1,
            DiscountValue = 20,
            StartDate = DateTime.Now.AddDays(-3),
            EndDate = DateTime.Now.AddDays(-2),
            IsActive = true
        };
        database.Context.DiscountEvents.AddRange(active, expired);
        await database.Context.SaveChangesAsync();
        database.Context.EventDetails.Add(new EventDetail
        {
            Event_Id = active.Event_Id,
            Product_ID = catalog.Product.Product_Id,
            Status = true
        });
        await database.Context.SaveChangesAsync();

        var result = (await new CatalogService(database.Context, new PriceService(database.Context))
            .GetActiveSaleEventsAsync()).ToList();

        result.Should().ContainSingle();
    }
}
