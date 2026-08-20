using BEShoe.DTO;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.IntegrationTests.Features.Category;

public class CategoryServiceTests
{
    [Fact]
    public async Task CreateAndUpdate_WhenDataIsValid_ShouldPersistChanges()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new CategoryService(database.Context);

        var created = await service.CreateAsync(new CategoryDto { Category_Name = "Sneaker" });
        var updated = await service.UpdateAsync(created.Data!.Category_Id,
            new CategoryDto { Category_Name = "Running" });

        created.Success.Should().BeTrue();
        updated.Success.Should().BeTrue();
        (await database.Context.Categories.SingleAsync()).Category_Name.Should().Be("Running");
    }

    [Fact]
    public async Task Create_WhenNameExists_ShouldRejectDuplicate()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new CategoryService(database.Context);
        await service.CreateAsync(new CategoryDto { Category_Name = "Sneaker" });

        var duplicate = await service.CreateAsync(new CategoryDto { Category_Name = "Sneaker" });

        duplicate.Success.Should().BeFalse();
        (await database.Context.Categories.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Delete_WhenCategoryHasProducts_ShouldReject()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);

        var result = await new CategoryService(database.Context)
            .DeleteAsync(catalog.Product.Category_Id);

        result.Success.Should().BeFalse();
    }

    [Fact]
    public async Task Delete_WhenCategoryIsUnused_ShouldRemoveCategory()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new CategoryService(database.Context);
        var created = await service.CreateAsync(new CategoryDto { Category_Name = "Unused" });

        var result = await service.DeleteAsync(created.Data!.Category_Id);

        result.Success.Should().BeTrue();
        (await database.Context.Categories.AnyAsync()).Should().BeFalse();
    }
}
