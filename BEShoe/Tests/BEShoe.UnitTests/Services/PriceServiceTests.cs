using BEShoe.Enums;
using BEShoe.Models;
using BEShoe.Services;
using BEShoe.UnitTests.TestHelpers;
using FluentAssertions;

namespace BEShoe.UnitTests.Services;

public class PriceServiceTests
{
    [Fact]
    public async Task CalculateBestPrice_WhenNoActiveDiscount_ShouldReturnOriginalPrice()
    {
        // Arrange
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        var product = await SeedProductAsync(database, 1_000_000m);
        var service = new PriceService(database.Context);

        // Act
        var result = service.CalculateBestPrice(product.Product_Id);

        // Assert
        result.Should().Be(1_000_000m);
        result.Should().BeGreaterThanOrEqualTo(0m);
    }

    [Theory]
    [InlineData(1, 20d, 800_000d)]
    [InlineData(2, 150_000d, 850_000d)]
    [InlineData(2, 1_500_000d, 0d)]
    public async Task CalculateBestPrice_WhenActiveDiscountExists_ShouldApplyBestDiscountOnce(
        int discountType,
        double discountValue,
        double expectedPrice)
    {
        // Arrange
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        var product = await SeedProductAsync(database, 1_000_000m, directDiscount: 10);
        var now = DateTime.Now;

        var discountEvent = new DiscountEvent
        {
            EventName = "Khuyen mai dang hoat dong",
            Description = "Du lieu kiem thu",
            DiscountType = discountType,
            DiscountValue = discountValue,
            StartDate = now.AddDays(-1),
            EndDate = now.AddDays(1),
            IsActive = true,
            EventDetails = new List<EventDetail>()
        };

        database.Context.DiscountEvents.Add(discountEvent);
        await database.Context.SaveChangesAsync();
        database.Context.EventDetails.Add(new EventDetail
        {
            Event_Id = discountEvent.Event_Id,
            Product_ID = product.Product_Id,
            Status = true
        });
        await database.Context.SaveChangesAsync();

        var service = new PriceService(database.Context);

        // Act
        var result = service.CalculateBestPrice(product.Product_Id);

        // Assert
        result.Should().Be((decimal)expectedPrice);
        result.Should().BeGreaterThanOrEqualTo(0m);
    }

    [Theory]
    [InlineData("not-started")]
    [InlineData("expired")]
    [InlineData("inactive")]
    public async Task CalculateBestPrice_WhenDiscountIsNotApplicable_ShouldReturnOriginalPrice(string scenario)
    {
        // Arrange
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        var product = await SeedProductAsync(database, 1_000_000m);
        var now = DateTime.Now;

        var discountEvent = new DiscountEvent
        {
            EventName = $"Khuyen mai {scenario}",
            Description = "Du lieu kiem thu",
            DiscountType = 1,
            DiscountValue = 50,
            StartDate = scenario == "not-started" ? now.AddDays(1) : now.AddDays(-2),
            EndDate = scenario == "expired" ? now.AddDays(-1) : now.AddDays(2),
            IsActive = scenario != "inactive",
            EventDetails = new List<EventDetail>()
        };

        database.Context.DiscountEvents.Add(discountEvent);
        await database.Context.SaveChangesAsync();
        database.Context.EventDetails.Add(new EventDetail
        {
            Event_Id = discountEvent.Event_Id,
            Product_ID = product.Product_Id,
            Status = true
        });
        await database.Context.SaveChangesAsync();

        var service = new PriceService(database.Context);

        // Act
        var result = service.CalculateBestPrice(product.Product_Id);

        // Assert
        result.Should().Be(1_000_000m);
        result.Should().BeGreaterThanOrEqualTo(0m);
    }

    private static async Task<Product> SeedProductAsync(
        SqliteUnitTestDatabase database,
        decimal price,
        int directDiscount = 0)
    {
        var brand = new Brand { Brand_Name = "Test Brand" };
        var category = new Category { Category_Name = "Test Category" };
        database.Context.AddRange(brand, category);
        await database.Context.SaveChangesAsync();

        var product = new Product
        {
            Product_Name = "Test Product",
            Price = price,
            Discount = directDiscount,
            Description = "San pham dung cho kiem thu",
            Status = StatusProduct.Selling,
            Brand_Id = brand.Brand_Id,
            Category_Id = category.Category_Id
        };

        database.Context.Products.Add(product);
        await database.Context.SaveChangesAsync();
        return product;
    }
}
