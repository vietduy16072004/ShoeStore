using BEShoe.DTO;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Interfaces;
using BEShoe.Models;
using BEShoe.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.IdentityModel.Tokens.Jwt;

namespace BEShoe.IntegrationTests.Features.Auth;

public class AuthServiceTests
{
    [Fact]
    public async Task Register_ShouldCreateActiveCustomerWithHashedPassword()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = CreateService(database);

        var result = await service.RegisterAsync(new RegisterRequestDto
        {
            Username = "new-customer",
            Password = "Secret123!",
            Email = "new-customer@example.test",
            Fullname = "New Customer",
            Phone = "0901234567"
        });

        result.Success.Should().BeTrue();
        var saved = await database.Context.Users.Include(user => user.Role).SingleAsync();
        saved.Role!.Role_Name.Should().Be("Customer");
        saved.IsActive.Should().BeTrue();
        saved.Password.Should().StartWith("AQAAAA");
        new PasswordHasher<BEShoe.Models.User>()
            .VerifyHashedPassword(saved, saved.Password, "Secret123!")
            .Should().NotBe(PasswordVerificationResult.Failed);
    }

    [Fact]
    public async Task Register_ShouldRejectDuplicateUsernameAndEmail()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = CreateService(database);
        var request = ValidRegistration();
        (await service.RegisterAsync(request)).Success.Should().BeTrue();

        var duplicateUsername = ValidRegistration();
        duplicateUsername.Email = "different@example.test";
        var duplicateEmail = ValidRegistration();
        duplicateEmail.Username = "different-user";

        (await service.RegisterAsync(duplicateUsername)).Success.Should().BeFalse();
        (await service.RegisterAsync(duplicateEmail)).Success.Should().BeFalse();
        (await database.Context.Users.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Login_ShouldReturnJwtWithRoleAndPermissions()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var role = await database.Context.Roles.Include(item => item.RolePermissions).SingleAsync(item => item.Role_Id == 1);
        var permission = new Permission { Permission_Id = "TEST_PERMISSION", Permission_Name = "Test permission" };
        database.Context.Permissions.Add(permission);
        database.Context.RolePermissions.Add(new RolePermission { Role_Id = role.Role_Id, Permission_Id = permission.Permission_Id });
        var user = CreateUser(role, "login-user", "Password123!");
        database.Context.Users.Add(user);
        await database.Context.SaveChangesAsync();

        var result = await CreateService(database).LoginAsync(new LoginRequestDto
        {
            Username = user.Username,
            Password = "Password123!"
        });

        result.Success.Should().BeTrue();
        result.Role.Should().Be("Customer");
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        jwt.Claims.Should().Contain(claim => claim.Type == "permission" && claim.Value == "TEST_PERMISSION");
    }

    [Fact]
    public async Task Login_ShouldRejectDisabledAccountAndExpiredTemporaryPassword()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var role = await database.Context.Roles.SingleAsync(item => item.Role_Id == 1);
        var disabled = CreateUser(role, "disabled-user", "Password123!");
        disabled.IsActive = false;
        var expired = CreateUser(role, "expired-user", "Password123!");
        expired.MustChangePassword = true;
        expired.TemporaryPasswordExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        database.Context.Users.AddRange(disabled, expired);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);

        var disabledResult = await service.LoginAsync(new LoginRequestDto { Username = disabled.Username, Password = "Password123!" });
        var expiredResult = await service.LoginAsync(new LoginRequestDto { Username = expired.Username, Password = "Password123!" });

        disabledResult.Success.Should().BeFalse();
        disabledResult.Message.Should().Contain("vô hiệu hóa");
        expiredResult.Success.Should().BeFalse();
        expiredResult.Message.Should().Contain("hết hạn");
    }

    [Fact]
    public async Task EditProfile_ShouldPersistAllowedFieldsAndRejectDuplicateEmail()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var first = await TestDataFactory.CreateUserAsync(database);
        var second = await TestDataFactory.CreateUserAsync(database);
        var service = CreateService(database);

        var duplicate = await service.EditProfileAsync(first.User_Id, new UpdateProfileDto
        {
            Email = second.Email,
            Fullname = "Changed"
        });
        var updated = await service.EditProfileAsync(first.User_Id, new UpdateProfileDto
        {
            Email = "updated@example.test",
            Fullname = "Updated Name",
            Phone = "0901234567",
            Address = "Updated address"
        });

        duplicate.Success.Should().BeFalse();
        updated.Success.Should().BeTrue();
        var saved = await database.Context.Users.FindAsync(first.User_Id);
        saved!.Fullname.Should().Be("Updated Name");
        saved.Username.Should().Be(first.Username);
        saved.Role_Id.Should().Be(first.Role_Id);
    }

    [Fact]
    public async Task ChangePassword_ShouldRequireOldPasswordAndClearTemporaryState()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var role = await database.Context.Roles.SingleAsync(item => item.Role_Id == 1);
        var user = CreateUser(role, "password-user", "OldPassword1!");
        user.MustChangePassword = true;
        user.TemporaryPasswordExpiresAt = DateTime.UtcNow.AddMinutes(20);
        database.Context.Users.Add(user);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);

        var wrong = await service.ChangePasswordAsync(user.User_Id, new ChangePasswordDto
        {
            OldPassword = "wrong-password",
            NewPassword = "NewPassword1!"
        });
        var changed = await service.ChangePasswordAsync(user.User_Id, new ChangePasswordDto
        {
            OldPassword = "OldPassword1!",
            NewPassword = "NewPassword1!"
        });

        wrong.Success.Should().BeFalse();
        changed.Success.Should().BeTrue();
        database.Context.ChangeTracker.Clear();
        var saved = await database.Context.Users.FindAsync(user.User_Id);
        saved!.MustChangePassword.Should().BeFalse();
        saved.TemporaryPasswordExpiresAt.Should().BeNull();
        (await service.LoginAsync(new LoginRequestDto { Username = user.Username, Password = "NewPassword1!" })).Success.Should().BeTrue();
    }

    private static AuthService CreateService(SqliteTestDatabase database) =>
        new(database.Context, new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtConfig:Secret"] = "Integration-Test-Secret-Key-With-At-Least-32-Characters"
        }).Build(), new NoOpEmailService());

    private static BEShoe.Models.User CreateUser(BEShoe.Models.Role role, string username, string password)
    {
        var user = new BEShoe.Models.User
        {
            User_Id = Guid.NewGuid(),
            Username = username,
            Fullname = username,
            Email = $"{username}@example.test",
            Role_Id = role.Role_Id,
            Role = role,
            IsActive = true
        };
        user.Password = new PasswordHasher<BEShoe.Models.User>().HashPassword(user, password);
        return user;
    }

    private static RegisterRequestDto ValidRegistration() => new()
    {
        Username = "registered-user",
        Password = "Secret123!",
        Email = "registered@example.test",
        Fullname = "Registered User"
    };

    private sealed class NoOpEmailService : IEmailService
    {
        public Task SendOrderConfirmationAsync(OrderConfirmationEmailDto dto, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SendTemporaryPasswordAsync(TemporaryPasswordEmailDto dto, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SendVoucherAssignmentAsync(VoucherAssignmentEmailDto dto, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
