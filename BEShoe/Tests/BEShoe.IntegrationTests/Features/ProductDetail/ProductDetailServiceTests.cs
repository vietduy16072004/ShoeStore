using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Models;
using BEShoe.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.IntegrationTests.Features.ProductDetail;

public class ProductDetailServiceTests
{
    [Fact]
    public async Task Create_WhenCombinationIsNew_ShouldPersistDetail()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);
        var size = new BEShoe.Models.Size { Size_Name = "43" };
        database.Context.Sizes.Add(size);
        await database.Context.SaveChangesAsync();

        var result = await new ProductDetailService(database.Context).CreateDetailAsync(new ProductDetailRequestDto
        {
            Product_Id = catalog.Product.Product_Id,
            Size_Id = size.Size_Id,
            Variants_Id = catalog.Variant.Variants_Id,
            Quantity = 4
        });

        result.Success.Should().BeTrue();
        (await database.Context.ProductDetails.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task Create_WhenQuantityIsNegative_ShouldRejectWithoutWriting()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);

        var result = await new ProductDetailService(database.Context).CreateDetailAsync(Request(catalog, -1));

        result.Success.Should().BeFalse();
        (await database.Context.ProductDetails.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Create_WhenCombinationExists_ShouldRejectDuplicate()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);

        var result = await new ProductDetailService(database.Context).CreateDetailAsync(Request(catalog, 3));

        result.Success.Should().BeFalse();
    }

    [Fact]
    public async Task Update_WhenQuantityBecomesZero_ShouldMarkProductOutOfStock()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);

        var result = await new ProductDetailService(database.Context)
            .UpdateDetailAsync(catalog.ProductDetail.ProductDetail_Id, Request(catalog, 0));

        result.Success.Should().BeTrue();
        database.Context.ChangeTracker.Clear();
        (await database.Context.Products.FindAsync(catalog.Product.Product_Id))!.Status
            .Should().Be(StatusProduct.OutOfStock);
    }

    [Fact]
    public async Task Delete_WhenDetailIsInCart_ShouldRejectWithBusinessMessage()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var catalog = await TestDataFactory.CreateCatalogAsync(database);
        database.Context.CartItems.Add(new CartItem
        {
            User_Id = user.User_Id,
            ProductDetail_Id = catalog.ProductDetail.ProductDetail_Id,
            Quantity = 1,
            Price = catalog.Product.Price
        });
        await database.Context.SaveChangesAsync();

        var result = await new ProductDetailService(database.Context)
            .DeleteDetailAsync(catalog.ProductDetail.ProductDetail_Id);

        result.Success.Should().BeFalse();
        result.Message.Should().Contain("giỏ hàng");
    }

    [Fact]
    public async Task Delete_WhenDetailIsUnreferenced_ShouldRemoveIt()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);

        var result = await new ProductDetailService(database.Context)
            .DeleteDetailAsync(catalog.ProductDetail.ProductDetail_Id);

        result.Success.Should().BeTrue();
        (await database.Context.ProductDetails.AnyAsync()).Should().BeFalse();
    }

    private static ProductDetailRequestDto Request(CatalogTestData catalog, int quantity) => new()
    {
        Product_Id = catalog.Product.Product_Id,
        Size_Id = catalog.Size.Size_Id,
        Variants_Id = catalog.Variant.Variants_Id,
        Quantity = quantity
    };
}
