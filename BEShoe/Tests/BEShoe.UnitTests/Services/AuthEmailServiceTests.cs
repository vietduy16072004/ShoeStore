using BEShoe.DTO;
using BEShoe.Interfaces;
using BEShoe.Models;
using BEShoe.Services;
using BEShoe.UnitTests.TestHelpers;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace BEShoe.UnitTests.Services;

public class AuthEmailServiceTests
{
    [Fact]
    public async Task ForgotPasswordAsync_WhenUserExists_ShouldEmailUsableTemporaryPassword()
    {
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        var user = await SeedUserAsync(database);
        var emailService = new CapturingEmailService();
        var authService = new AuthService(
            database.Context,
            new ConfigurationBuilder().Build(),
            emailService);

        var result = await authService.ForgotPasswordAsync(new ForgotPasswordDto { Email = user.Email });

        result.Success.Should().BeTrue();
        emailService.TemporaryPasswordEmail.Should().NotBeNull();

        var loginResult = await authService.LoginAsync(new LoginRequestDto
        {
            Username = user.Username,
            Password = emailService.TemporaryPasswordEmail!.TemporaryPassword
        });

        loginResult.Success.Should().BeTrue();
        loginResult.MustChangePassword.Should().BeTrue();
        var storedUser = await database.Context.Users.SingleAsync(item => item.User_Id == user.User_Id);
        storedUser.Password.Should().NotBe(emailService.TemporaryPasswordEmail.TemporaryPassword);
        storedUser.TemporaryPasswordExpiresAt.Should().BeAfter(DateTime.UtcNow);
    }

    [Fact]
    public async Task ForgotPasswordAsync_WhenEmailFails_ShouldRestoreCurrentPassword()
    {
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        var user = await SeedUserAsync(database);
        var authService = new AuthService(
            database.Context,
            new ConfigurationBuilder().Build(),
            new ThrowingEmailService());

        var result = await authService.ForgotPasswordAsync(new ForgotPasswordDto { Email = user.Email });

        result.Success.Should().BeFalse();
        var storedUser = await database.Context.Users.SingleAsync(item => item.User_Id == user.User_Id);
        storedUser.Password.Should().Be(user.Password);
        storedUser.MustChangePassword.Should().BeFalse();
        storedUser.TemporaryPasswordExpiresAt.Should().BeNull();
    }

    private static async Task<User> SeedUserAsync(SqliteUnitTestDatabase database)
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
            Password = "current-password",
            Fullname = "Email Test User",
            Email = $"{Guid.NewGuid():N}@gmail.com",
            Role_Id = role.Role_Id,
            Role = role,
            IsActive = true
        };
        database.Context.Users.Add(user);
        await database.Context.SaveChangesAsync();
        return user;
    }

    private sealed class CapturingEmailService : IEmailService
    {
        public TemporaryPasswordEmailDto? TemporaryPasswordEmail { get; private set; }

        public Task SendOrderConfirmationAsync(
            OrderConfirmationEmailDto dto,
            CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendTemporaryPasswordAsync(
            TemporaryPasswordEmailDto dto,
            CancellationToken cancellationToken = default)
        {
            TemporaryPasswordEmail = dto;
            return Task.CompletedTask;
        }

        public Task SendVoucherAssignmentAsync(
            VoucherAssignmentEmailDto dto,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class ThrowingEmailService : IEmailService
    {
        public Task SendOrderConfirmationAsync(
            OrderConfirmationEmailDto dto,
            CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendTemporaryPasswordAsync(
            TemporaryPasswordEmailDto dto,
            CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("SMTP unavailable");

        public Task SendVoucherAssignmentAsync(
            VoucherAssignmentEmailDto dto,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
