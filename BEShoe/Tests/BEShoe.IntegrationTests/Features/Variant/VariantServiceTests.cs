using BEShoe.DTO;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.IntegrationTests.Features.Variant;

public class VariantServiceTests
{
    [Fact]
    public async Task CreateUpdateDelete_WhenVariantIsUnused_ShouldCompleteCrudFlow()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new VariantService(database.Context);

        var created = await service.CreateAsync(new VariantDto { Variants_Name = "Black" });
        var updated = await service.UpdateAsync(created.Data!.Variants_Id,
            new VariantDto { Variants_Name = "White" });
        var deleted = await service.DeleteAsync(created.Data.Variants_Id);

        created.Success.Should().BeTrue();
        updated.Success.Should().BeTrue();
        deleted.Success.Should().BeTrue();
        (await database.Context.Variants.AnyAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task Create_WhenNameExists_ShouldRejectDuplicate()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new VariantService(database.Context);
        await service.CreateAsync(new VariantDto { Variants_Name = "Black" });

        var result = await service.CreateAsync(new VariantDto { Variants_Name = "Black" });

        result.Success.Should().BeFalse();
    }

    [Fact]
    public async Task Delete_WhenVariantIsUsedByProductDetail_ShouldReject()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);

        var result = await new VariantService(database.Context)
            .DeleteAsync(catalog.Variant.Variants_Id);

        result.Success.Should().BeFalse();
        (await database.Context.Variants.FindAsync(catalog.Variant.Variants_Id)).Should().NotBeNull();
    }
}
