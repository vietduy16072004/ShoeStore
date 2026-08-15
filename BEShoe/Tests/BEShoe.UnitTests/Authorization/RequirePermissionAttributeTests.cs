using System.Security.Claims;
using BEShoe.Attributes;
using BEShoe.Models;
using BEShoe.UnitTests.TestHelpers;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace BEShoe.UnitTests.Authorization;

public class RequirePermissionAttributeTests
{
    private const string RequiredPermission = "MANAGE_PRODUCT";

    [Fact]
    public async Task OnAuthorizationAsync_WhenUserIsAdmin_ShouldAllowAnyPermission()
    {
        // Arrange
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        var user = await SeedUserAsync(database, roleId: 2);
        var filterContext = CreateFilterContext(database, user.User_Id);
        var attribute = new RequirePermissionAttribute("UNASSIGNED_PERMISSION", "Quyen chua gan");

        // Act
        await attribute.OnAuthorizationAsync(filterContext);

        // Assert
        filterContext.Result.Should().BeNull();
    }

    [Fact]
    public async Task OnAuthorizationAsync_WhenEmployeeHasRequiredPermission_ShouldAllowAccess()
    {
        // Arrange
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        var role = await SeedEmployeeRoleAsync(database, includeRequiredPermission: true);
        var user = await SeedUserAsync(database, role.Role_Id);
        var filterContext = CreateFilterContext(database, user.User_Id);
        var attribute = new RequirePermissionAttribute(RequiredPermission, "Quan ly san pham");

        // Act
        await attribute.OnAuthorizationAsync(filterContext);

        // Assert
        filterContext.Result.Should().BeNull();
    }

    [Fact]
    public async Task OnAuthorizationAsync_WhenEmployeeDoesNotHaveRequiredPermission_ShouldReturnForbidden()
    {
        // Arrange
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        var role = await SeedEmployeeRoleAsync(database, includeRequiredPermission: false);
        var user = await SeedUserAsync(database, role.Role_Id);
        var filterContext = CreateFilterContext(database, user.User_Id);
        var attribute = new RequirePermissionAttribute(RequiredPermission, "Quan ly san pham");

        // Act
        await attribute.OnAuthorizationAsync(filterContext);

        // Assert
        var result = filterContext.Result.Should().BeOfType<ObjectResult>().Subject;
        result.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    private static AuthorizationFilterContext CreateFilterContext(
        SqliteUnitTestDatabase database,
        Guid userId)
    {
        var services = new ServiceCollection()
            .AddSingleton(database.Context)
            .BuildServiceProvider();

        var httpContext = new DefaultHttpContext
        {
            RequestServices = services,
            User = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()) },
                authenticationType: "Test"))
        };

        var actionDescriptor = new ActionDescriptor
        {
            EndpointMetadata = new List<object>()
        };
        var actionContext = new ActionContext(httpContext, new RouteData(), actionDescriptor);
        return new AuthorizationFilterContext(actionContext, new List<IFilterMetadata>());
    }

    private static async Task<Role> SeedEmployeeRoleAsync(
        SqliteUnitTestDatabase database,
        bool includeRequiredPermission)
    {
        var role = new Role
        {
            Role_Name = $"Employee-{Guid.NewGuid():N}",
            Description = "Vai tro dung cho kiem thu",
            IsActive = true
        };

        database.Context.Roles.Add(role);

        if (includeRequiredPermission)
        {
            var permission = new Permission
            {
                Permission_Id = RequiredPermission,
                Permission_Name = "Quan ly san pham"
            };
            database.Context.Permissions.Add(permission);
            await database.Context.SaveChangesAsync();
            database.Context.RolePermissions.Add(new RolePermission
            {
                Role_Id = role.Role_Id,
                Permission_Id = permission.Permission_Id
            });
        }

        await database.Context.SaveChangesAsync();
        return role;
    }

    private static async Task<User> SeedUserAsync(SqliteUnitTestDatabase database, int roleId)
    {
        var user = new User
        {
            User_Id = Guid.NewGuid(),
            Username = $"user-{Guid.NewGuid():N}",
            Password = "test-password",
            Fullname = "Test User",
            Email = $"{Guid.NewGuid():N}@example.test",
            Role_Id = roleId
        };

        database.Context.Users.Add(user);
        await database.Context.SaveChangesAsync();
        return user;
    }
}
