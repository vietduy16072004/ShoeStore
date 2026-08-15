using BEShoe.DTO;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Models;
using BEShoe.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.IntegrationTests.Services;

public class CartServiceTests
{
    [Fact]
    public async Task AddToCartAsync_WhenItemDoesNotExist_ShouldCreateNewCartItem()
    {
        // Arrange
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var catalog = await TestDataFactory.CreateCatalogAsync(
            database,
            price: 1_000_000m,
            stock: 5,
            directDiscount: 10);
        var service = CreateService(database);
        var request = CreateRequest(catalog, quantity: 2);

        // Act
        var result = await service.AddToCartAsync(user.User_Id, request);

        // Assert
        result.Success.Should().BeTrue();

        var cartItems = await database.Context.CartItems.AsNoTracking().ToListAsync();
        cartItems.Should().ContainSingle();
        var cartItem = cartItems.Single();
        cartItem.User_Id.Should().Be(user.User_Id);
        cartItem.ProductDetail_Id.Should().Be(catalog.ProductDetail.ProductDetail_Id);
        cartItem.Quantity.Should().Be(2);
        cartItem.Price.Should().Be(1_800_000m);

        var stock = await database.Context.ProductDetails
            .AsNoTracking()
            .Where(item => item.ProductDetail_Id == catalog.ProductDetail.ProductDetail_Id)
            .Select(item => item.Quantity)
            .SingleAsync();
        stock.Should().Be(5);
    }

    [Fact]
    public async Task AddToCartAsync_WhenItemAlreadyExists_ShouldIncreaseQuantityWithoutDuplicate()
    {
        // Arrange
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var catalog = await TestDataFactory.CreateCatalogAsync(database, stock: 5);
        database.Context.CartItems.Add(new CartItem
        {
            User_Id = user.User_Id,
            ProductDetail_Id = catalog.ProductDetail.ProductDetail_Id,
            Quantity = 1,
            Price = 1_000_000m,
            DateCreated = DateTime.Now.AddMinutes(-5)
        });
        await database.Context.SaveChangesAsync();

        var service = CreateService(database);
        var request = CreateRequest(catalog, quantity: 2);

        // Act
        var result = await service.AddToCartAsync(user.User_Id, request);

        // Assert
        result.Success.Should().BeTrue();
        var matchingItems = await database.Context.CartItems
            .AsNoTracking()
            .Where(item => item.User_Id == user.User_Id &&
                           item.ProductDetail_Id == catalog.ProductDetail.ProductDetail_Id)
            .ToListAsync();
        matchingItems.Should().ContainSingle();
        matchingItems.Single().Quantity.Should().Be(3);
        matchingItems.Single().Price.Should().Be(3_000_000m);

        var stock = await database.Context.ProductDetails
            .AsNoTracking()
            .Where(item => item.ProductDetail_Id == catalog.ProductDetail.ProductDetail_Id)
            .Select(item => item.Quantity)
            .SingleAsync();
        stock.Should().Be(5);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AddToCartAsync_WhenRequestedQuantityExceedsStock_ShouldRejectAndPreserveData(
        bool itemAlreadyExists)
    {
        // Arrange
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var catalog = await TestDataFactory.CreateCatalogAsync(database, stock: 3);

        if (itemAlreadyExists)
        {
            database.Context.CartItems.Add(new CartItem
            {
                User_Id = user.User_Id,
                ProductDetail_Id = catalog.ProductDetail.ProductDetail_Id,
                Quantity = 2,
                Price = 2_000_000m,
                DateCreated = DateTime.Now.AddMinutes(-5)
            });
            await database.Context.SaveChangesAsync();
        }

        var service = CreateService(database);
        var request = CreateRequest(catalog, quantity: itemAlreadyExists ? 2 : 4);

        // Act
        var result = await service.AddToCartAsync(user.User_Id, request);

        // Assert
        result.Success.Should().BeFalse();

        var matchingItems = await database.Context.CartItems
            .AsNoTracking()
            .Where(item => item.User_Id == user.User_Id &&
                           item.ProductDetail_Id == catalog.ProductDetail.ProductDetail_Id)
            .ToListAsync();

        if (itemAlreadyExists)
        {
            matchingItems.Should().ContainSingle();
            matchingItems.Single().Quantity.Should().Be(2);
            matchingItems.Single().Price.Should().Be(2_000_000m);
        }
        else
        {
            matchingItems.Should().BeEmpty();
        }

        var stock = await database.Context.ProductDetails
            .AsNoTracking()
            .Where(item => item.ProductDetail_Id == catalog.ProductDetail.ProductDetail_Id)
            .Select(item => item.Quantity)
            .SingleAsync();
        stock.Should().Be(3);
    }

    private static CartService CreateService(SqliteTestDatabase database)
    {
        var priceService = new PriceService(database.Context);
        return new CartService(database.Context, priceService);
    }

    private static CartItemRequestDto CreateRequest(CatalogTestData catalog, int quantity)
    {
        return new CartItemRequestDto
        {
            Product_Id = catalog.Product.Product_Id,
            Size_Id = catalog.Size.Size_Id,
            Variants_Id = catalog.Variant.Variants_Id,
            Quantity = quantity
        };
    }
}
