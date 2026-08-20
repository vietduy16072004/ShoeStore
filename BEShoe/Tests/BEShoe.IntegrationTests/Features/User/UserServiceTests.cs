using BEShoe.DTO;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.IntegrationTests.Features.User;

public class UserServiceTests
{
    [Fact]
    public async Task Create_WhenDataAndRoleAreValid_ShouldCreateActiveUser()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var result = await new UserService(database.Context).CreateAsync(CreateDto());

        result.Success.Should().BeTrue();
        var user = await database.Context.Users.SingleAsync();
        user.IsActive.Should().BeTrue();
        user.Role_Id.Should().Be(1);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Create_WhenUsernameOrEmailExists_ShouldReject(bool duplicateUsername, bool duplicateEmail)
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var existing = await TestDataFactory.CreateUserAsync(database);
        var dto = CreateDto();
        if (duplicateUsername) dto.Username = existing.Username;
        if (duplicateEmail) dto.Email = existing.Email;

        var result = await new UserService(database.Context).CreateAsync(dto);

        result.Success.Should().BeFalse();
    }

    [Fact]
    public async Task Update_ShouldChangeProfileAndRoleWithoutExposingPassword()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var service = new UserService(database.Context);

        var result = await service.UpdateAsync(user.User_Id, new UserUpdateDto
        {
            Fullname = "Updated User",
            Email = "updated@example.test",
            Phone = "0123456789",
            Address = "New address",
            Role_Id = 2
        });
        var response = await service.GetByIdAsync(user.User_Id);

        result.Success.Should().BeTrue();
        response!.Fullname.Should().Be("Updated User");
        response.Role_Id.Should().Be(2);
        typeof(UserResponseDto).GetProperty("Password").Should().BeNull();
    }

    [Fact]
    public async Task DeactivateThenActivate_ShouldToggleAccountState()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var service = new UserService(database.Context);

        var deactivated = await service.DeactivateAsync(user.User_Id);
        var activated = await service.ActivateAsync(user.User_Id);

        deactivated.Success.Should().BeTrue();
        activated.Success.Should().BeTrue();
        (await database.Context.Users.FindAsync(user.User_Id))!.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Create_WhenRoleIsInactive_ShouldReject()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var role = await database.Context.Roles.FindAsync(1);
        role!.IsActive = false;
        await database.Context.SaveChangesAsync();

        var result = await new UserService(database.Context).CreateAsync(CreateDto());

        result.Success.Should().BeFalse();
    }

    private static UserCreateDto CreateDto() => new()
    {
        Username = $"user-{Guid.NewGuid():N}",
        Password = "Password123!",
        Fullname = "Test User",
        Email = $"{Guid.NewGuid():N}@example.test",
        Role_Id = 1
    };
}
