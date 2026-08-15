using System;

using BEShoe.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BEShoe.Attributes
{
    // Cho phép khai báo quyền ở cấp controller hoặc từng action khi cần.
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public class RequirePermissionAttribute : Attribute, IAsyncAuthorizationFilter
    {
        public string PermissionId { get; }
        public string PermissionName { get; }

        public RequirePermissionAttribute(string permissionId, string permissionName)
        {
            PermissionId = permissionId;
            PermissionName = permissionName;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var endpointMetadata = context.ActionDescriptor.EndpointMetadata;
            if (endpointMetadata.OfType<IAllowAnonymous>().Any() ||
                endpointMetadata.OfType<SkipPermissionCheckAttribute>().Any())
            {
                return;
            }

            var principal = context.HttpContext.User;
            if (principal.Identity?.IsAuthenticated != true)
            {
                context.Result = new UnauthorizedObjectResult(new
                {
                    success = false,
                    message = "Vui lòng đăng nhập để sử dụng chức năng này."
                });
                return;
            }

            var userIdValue = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(userIdValue, out var userId))
            {
                context.Result = new UnauthorizedObjectResult(new
                {
                    success = false,
                    message = "Thông tin xác thực người dùng không hợp lệ."
                });
                return;
            }

            var dbContext = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
            var hasPermission = await dbContext.Users
                .AsNoTracking()
                .Where(user => user.User_Id == userId && user.IsActive && user.Role != null && user.Role.IsActive)
                .AnyAsync(user =>
                    user.Role!.Role_Name == "Admin" ||
                    user.Role.RolePermissions!.Any(rolePermission => rolePermission.Permission_Id == PermissionId));

            if (!hasPermission)
            {
                context.Result = new ObjectResult(new
                {
                    success = false,
                    message = $"Tài khoản không có quyền {PermissionName}."
                })
                {
                    StatusCode = StatusCodes.Status403Forbidden
                };
            }
        }
    }
}
