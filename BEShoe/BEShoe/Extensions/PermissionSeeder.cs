using System.Reflection;
using BEShoe.Attributes;
using BEShoe.Data;
using BEShoe.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.Extensions
{
    public static class PermissionSeeder
    {
        public static async Task SeedPermissionsAutomatically(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            // 1. Lấy tất cả các class kế thừa từ ControllerBase trong project
            var controllers = Assembly.GetExecutingAssembly().GetTypes()
                .Where(type => typeof(ControllerBase).IsAssignableFrom(type));

            var permissionsFromCode = new List<Permission>();

            foreach (var controller in controllers)
            {
                // ==========================================================
                // BƯỚC A: QUÉT Ở CẤP ĐỘ CLASS (CONTROLLER)
                // ==========================================================
                var classAttribute = controller.GetCustomAttribute<RequirePermissionAttribute>();
                if (classAttribute != null)
                {
                    // Kiểm tra xem quyền này đã được thêm vào list tạm chưa (tránh trùng lặp)
                    if (!permissionsFromCode.Any(p => p.Permission_Id == classAttribute.PermissionId))
                    {
                        permissionsFromCode.Add(new Permission
                        {
                            Permission_Id = classAttribute.PermissionId,
                            Permission_Name = classAttribute.PermissionName,
                            Description = $"Quét tự động từ Controller: {controller.Name}"
                        });
                    }
                }

                // ==========================================================
                // BƯỚC B: QUÉT Ở CẤP ĐỘ METHOD (TỪNG HÀM API)
                // ==========================================================
                // Lấy tất cả các hàm public (GET, POST, PUT, DELETE...) bên trong Controller
                var methods = controller.GetMethods(BindingFlags.Instance | BindingFlags.DeclaredOnly | BindingFlags.Public);
                foreach (var method in methods)
                {
                    var methodAttribute = method.GetCustomAttribute<RequirePermissionAttribute>();
                    if (methodAttribute != null)
                    {
                        if (!permissionsFromCode.Any(p => p.Permission_Id == methodAttribute.PermissionId))
                        {
                            permissionsFromCode.Add(new Permission
                            {
                                Permission_Id = methodAttribute.PermissionId,
                                Permission_Name = methodAttribute.PermissionName,
                                Description = $"Quét tự động từ Hàm: {controller.Name}.{method.Name}"
                            });
                        }
                    }
                }
            }

            // 2. Đối chiếu với Database xem các quyền này đã tồn tại chưa
            var existingPermissionIds = await context.Permissions
                .Select(p => p.Permission_Id)
                .ToListAsync();

            // Lọc ra những quyền mới code thêm mà Database chưa có
            var newPermissions = permissionsFromCode
                .Where(p => !existingPermissionIds.Contains(p.Permission_Id))
                .ToList();

            // 3. Nếu có quyền mới -> Lưu vào Database
            if (newPermissions.Any())
            {
                context.Permissions.AddRange(newPermissions);
                await context.SaveChangesAsync();

                // In ra màn hình Console để bạn dễ theo dõi khi server khởi động
                Console.WriteLine($"[HỆ THỐNG RBAC] Đã tự động cập nhật thêm {newPermissions.Count} quyền mới vào Database.");
                foreach (var p in newPermissions)
                {
                    Console.WriteLine($"   + {p.Permission_Id}: {p.Permission_Name}");
                }
            }
        }
    }
}