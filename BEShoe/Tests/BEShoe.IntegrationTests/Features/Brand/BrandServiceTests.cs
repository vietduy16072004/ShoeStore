using BEShoe.DTO;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Models;
using BEShoe.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.IntegrationTests.Features.Brand;

public class BrandServiceTests
{
    [Fact]
    public async Task Create_WhenNameIsNew_ShouldPersistBrand()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var result = await new BrandService(database.Context)
            .CreateAsync(new BrandDto { Brand_Name = "Nike" });

        result.Success.Should().BeTrue();
        (await database.Context.Brands.SingleAsync()).Brand_Name.Should().Be("Nike");
    }

    [Fact]
    public async Task Create_WhenNameExists_ShouldRejectDuplicate()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Context.Brands.Add(new BEShoe.Models.Brand { Brand_Name = "Nike" });
        await database.Context.SaveChangesAsync();

        var result = await new BrandService(database.Context)
            .CreateAsync(new BrandDto { Brand_Name = "Nike" });

        result.Success.Should().BeFalse();
        (await database.Context.Brands.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Update_WhenBrandExists_ShouldChangeName()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var brand = new BEShoe.Models.Brand { Brand_Name = "Old" };
        database.Context.Brands.Add(brand);
        await database.Context.SaveChangesAsync();

        var result = await new BrandService(database.Context)
            .UpdateAsync(brand.Brand_Id, new BrandDto { Brand_Name = "New" });

        result.Success.Should().BeTrue();
        (await database.Context.Brands.FindAsync(brand.Brand_Id))!.Brand_Name.Should().Be("New");
    }

    [Fact]
    public async Task Delete_WhenBrandHasProducts_ShouldRejectAndPreserveData()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);

        var result = await new BrandService(database.Context).DeleteAsync(catalog.Product.Brand_Id);

        result.Success.Should().BeFalse();
        (await database.Context.Brands.AnyAsync(x => x.Brand_Id == catalog.Product.Brand_Id)).Should().BeTrue();
    }

    [Fact]
    public async Task Delete_WhenBrandIsUnused_ShouldRemoveBrand()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var brand = new BEShoe.Models.Brand { Brand_Name = "Unused" };
        database.Context.Brands.Add(brand);
        await database.Context.SaveChangesAsync();

        var result = await new BrandService(database.Context).DeleteAsync(brand.Brand_Id);

        result.Success.Should().BeTrue();
        (await database.Context.Brands.AnyAsync()).Should().BeFalse();
    }
}
