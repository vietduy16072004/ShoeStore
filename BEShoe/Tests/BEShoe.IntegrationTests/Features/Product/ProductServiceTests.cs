using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.IntegrationTests.Features.Product;

public class ProductServiceTests
{
    [Fact]
    public async Task Create_WhenDataIsValid_ShouldPersistProduct()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);
        var service = CreateService(database);
        var dto = Request("New Shoe", catalog.Product.Brand_Id, catalog.Product.Category_Id);

        var result = await service.CreateProductAsync(dto);

        result.Success.Should().BeTrue();
        result.ProductId.Should().NotBeNull();
        (await database.Context.Products.FindAsync(result.ProductId))!.Product_Name.Should().Be("New Shoe");
    }

    [Fact]
    public async Task Create_WhenNameExists_ShouldRejectDuplicate()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);
        var service = CreateService(database);

        var result = await service.CreateProductAsync(Request(
            catalog.Product.Product_Name,
            catalog.Product.Brand_Id,
            catalog.Product.Category_Id));

        result.Success.Should().BeFalse();
    }

    [Fact]
    public async Task Update_WhenProductExists_ShouldPersistEditableFields()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);
        var service = CreateService(database);
        var dto = Request("Updated Shoe", catalog.Product.Brand_Id, catalog.Product.Category_Id);
        dto.Price = 2_500_000m;
        dto.Discount = 15;

        var result = await service.UpdateProductAsync(catalog.Product.Product_Id, dto);

        result.Success.Should().BeTrue();
        var product = await database.Context.Products.FindAsync(catalog.Product.Product_Id);
        product!.Product_Name.Should().Be("Updated Shoe");
        product.Price.Should().Be(2_500_000m);
        product.Discount.Should().Be(15);
    }

    [Fact]
    public async Task Delete_WhenProductHasDetails_ShouldReject()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);

        var result = await CreateService(database).DeleteProductAsync(catalog.Product.Product_Id);

        result.Success.Should().BeFalse();
        (await database.Context.Products.FindAsync(catalog.Product.Product_Id)).Should().NotBeNull();
    }

    [Fact]
    public async Task Search_ShouldReturnOnlyMatchingProducts()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);
        await CreateService(database).CreateProductAsync(Request(
            "Unique Running Shoe", catalog.Product.Brand_Id, catalog.Product.Category_Id));

        var result = (await CreateService(database).SearchAsync("Unique Running")).ToList();

        result.Should().ContainSingle();
    }

    [Fact]
    public async Task GetAll_ShouldApplyBrandCategoryAndStatusFilters()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);
        var service = CreateService(database);

        var result = await service.GetAllAsync(null, catalog.Product.Brand_Id,
            catalog.Product.Category_Id, StatusProduct.Selling, 1);

        result.Items.Should().ContainSingle(x => x.Product_Id == catalog.Product.Product_Id);
        result.TotalCount.Should().Be(1);
    }

    private static ProductService CreateService(SqliteTestDatabase database) =>
        new(database.Context, new PriceService(database.Context));

    private static ProductRequestDto Request(string name, int brandId, int categoryId) => new()
    {
        Product_Name = name,
        Price = 1_500_000m,
        Discount = 10,
        Description = "Integration test product",
        Status = StatusProduct.Selling,
        Brand_Id = brandId,
        Category_Id = categoryId
    };
}
