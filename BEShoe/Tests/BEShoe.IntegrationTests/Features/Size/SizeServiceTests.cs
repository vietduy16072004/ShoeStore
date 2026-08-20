using BEShoe.DTO;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.IntegrationTests.Features.Size;

public class SizeServiceTests
{
    [Fact]
    public async Task CreateUpdateDelete_WhenSizeIsUnused_ShouldCompleteCrudFlow()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new SizeService(database.Context);

        var created = await service.CreateAsync(new SizeDto { Size_Name = "40" });
        var updated = await service.UpdateAsync(created.Data!.Size_Id, new SizeDto { Size_Name = "41" });
        var deleted = await service.DeleteAsync(created.Data.Size_Id);

        created.Success.Should().BeTrue();
        updated.Success.Should().BeTrue();
        deleted.Success.Should().BeTrue();
        (await database.Context.Sizes.AnyAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task Create_WhenNameExists_ShouldRejectDuplicate()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new SizeService(database.Context);
        await service.CreateAsync(new SizeDto { Size_Name = "40" });

        var result = await service.CreateAsync(new SizeDto { Size_Name = "40" });

        result.Success.Should().BeFalse();
    }

    [Fact]
    public async Task Delete_WhenSizeIsUsedByProductDetail_ShouldReject()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);

        var result = await new SizeService(database.Context).DeleteAsync(catalog.Size.Size_Id);

        result.Success.Should().BeFalse();
        (await database.Context.Sizes.FindAsync(catalog.Size.Size_Id)).Should().NotBeNull();
    }
}
