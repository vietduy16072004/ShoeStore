using BEShoe.DTO;
using BEShoe.Models;
using BEShoe.Services;
using BEShoe.UnitTests.TestHelpers;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace BEShoe.UnitTests.Services;

public class UserActivationServiceTests
{
    [Fact]
    public async Task DeactivateAsync_ShouldKeepUserAndSetInactive()
    {
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        var user = await SeedUserAsync(database, isActive: true);
        var service = new UserService(database.Context);

        var result = await service.DeactivateAsync(user.User_Id);

        result.Success.Should().BeTrue();
        var storedUser = await database.Context.Users
            .IgnoreQueryFilters()
            .SingleAsync(item => item.User_Id == user.User_Id);
        storedUser.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task LoginAsync_WhenUserIsInactive_ShouldRejectLogin()
    {
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        var user = await SeedUserAsync(database, isActive: false);
        var configuration = new ConfigurationBuilder().Build();
        var service = new AuthService(database.Context, configuration);

        var result = await service.LoginAsync(new LoginRequestDto
        {
            Username = user.Username,
            Password = user.Password
        });

        result.Success.Should().BeFalse();
        result.Token.Should().BeNull();
        result.Message.Should().Be("Tài khoản đã bị vô hiệu hóa. Vui lòng liên hệ quản trị viên.");
    }

    [Fact]
    public async Task ActivateAsync_ShouldAllowInactiveUserToLoginAgain()
    {
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        var user = await SeedUserAsync(database, isActive: false);
        var userService = new UserService(database.Context);
        var authService = new AuthService(database.Context, new ConfigurationBuilder().Build());

        var activationResult = await userService.ActivateAsync(user.User_Id);
        var loginResult = await authService.LoginAsync(new LoginRequestDto
        {
            Username = user.Username,
            Password = user.Password
        });

        activationResult.Success.Should().BeTrue();
        loginResult.Success.Should().BeTrue();
        loginResult.Token.Should().NotBeNullOrWhiteSpace();
    }

    private static async Task<User> SeedUserAsync(
        SqliteUnitTestDatabase database,
        bool isActive)
    {
        var role = new Role
        {
            Role_Name = $"Customer-{Guid.NewGuid():N}",
            Description = "Test customer role",
            IsActive = true
        };
        database.Context.Roles.Add(role);
        await database.Context.SaveChangesAsync();

        var user = new User
        {
            User_Id = Guid.NewGuid(),
            Username = $"user-{Guid.NewGuid():N}",
            Password = "test-password",
            Fullname = "Test User",
            Email = $"{Guid.NewGuid():N}@example.test",
            Role_Id = role.Role_Id,
            Role = role,
            IsActive = isActive
        };

        database.Context.Users.Add(user);
        await database.Context.SaveChangesAsync();
        return user;
    }
}
