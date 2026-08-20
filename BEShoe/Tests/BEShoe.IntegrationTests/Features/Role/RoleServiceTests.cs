using BEShoe.DTO;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Models;
using BEShoe.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.IntegrationTests.Features.Role;

public class RoleServiceTests
{
    [Fact]
    public async Task Create_WhenPermissionsAreValid_ShouldPersistRoleAndAssignments()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        await AddPermission(database, "MANAGE_TEST");

        var result = await new RoleService(database.Context).CreateRoleAsync(new RoleRequestDto
        {
            Role_Name = "Test Manager",
            PermissionIds = new List<string> { "MANAGE_TEST", "MANAGE_TEST" }
        });

        result.Success.Should().BeTrue();
        (await database.Context.RolePermissions.CountAsync(x => x.Role_Id == result.RoleId)).Should().Be(1);
    }

    [Fact]
    public async Task Create_WhenPermissionDoesNotExist_ShouldReject()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        var result = await new RoleService(database.Context).CreateRoleAsync(new RoleRequestDto
        {
            Role_Name = "Invalid Manager",
            PermissionIds = new List<string> { "MISSING_PERMISSION" }
        });

        result.Success.Should().BeFalse();
    }

    [Fact]
    public async Task Update_ShouldReplacePermissionAssignments()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        await AddPermission(database, "PERMISSION_A");
        await AddPermission(database, "PERMISSION_B");
        var service = new RoleService(database.Context);
        var created = await service.CreateRoleAsync(new RoleRequestDto
        {
            Role_Name = "Employee",
            PermissionIds = new List<string> { "PERMISSION_A" }
        });

        var result = await service.UpdateRoleAsync(created.RoleId!.Value, new RoleRequestDto
        {
            Role_Name = "Employee Updated",
            PermissionIds = new List<string> { "PERMISSION_B" }
        });

        result.Success.Should().BeTrue();
        var permissionIds = await database.Context.RolePermissions
            .Where(x => x.Role_Id == created.RoleId)
            .Select(x => x.Permission_Id)
            .ToListAsync();
        permissionIds.Should().Equal("PERMISSION_B");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task UpdateAndDelete_SystemRoles_ShouldBeProtected(int roleId)
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new RoleService(database.Context);

        var update = await service.UpdateRoleAsync(roleId, new RoleRequestDto { Role_Name = "Changed" });
        var delete = await service.DeleteRoleAsync(roleId);

        update.Success.Should().BeFalse();
        delete.Success.Should().BeFalse();
    }

    [Fact]
    public async Task Delete_WhenRoleIsAssignedToUser_ShouldReject()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new RoleService(database.Context);
        var role = await service.CreateRoleAsync(new RoleRequestDto { Role_Name = "Assigned" });
        var user = await TestDataFactory.CreateUserAsync(database);
        user.Role_Id = role.RoleId;
        await database.Context.SaveChangesAsync();

        var result = await service.DeleteRoleAsync(role.RoleId!.Value);

        result.Success.Should().BeFalse();
    }

    private static async Task AddPermission(SqliteTestDatabase database, string id)
    {
        database.Context.Permissions.Add(new Permission
        {
            Permission_Id = id,
            Permission_Name = id
        });
        await database.Context.SaveChangesAsync();
    }
}
