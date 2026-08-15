using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Interfaces;
using BEShoe.Models;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.Services
{
    public class RoleService : IRoleService
    {
        private static readonly int[] SystemRoleIds = { 1, 2 };

        private readonly ApplicationDbContext _context;

        public RoleService(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. Lấy danh sách Permission (Để Frontend vẽ checkbox)
        public async Task<IEnumerable<PermissionDto>> GetAllPermissionsAsync()
        {
            return await _context.Permissions
                .Select(p => new PermissionDto
                {
                    Permission_Id = p.Permission_Id,
                    Permission_Name = p.Permission_Name,
                    Description = p.Description
                }).ToListAsync();
        }

        // 2. Lấy danh sách Role kèm theo các quyền của nó
        public async Task<IEnumerable<RoleResponseDto>> GetAllRolesAsync()
        {
            return await _context.Roles
                .Include(r => r.RolePermissions)!
                .ThenInclude(rp => rp.Permission)
                .Select(r => new RoleResponseDto
                {
                    Role_Id = r.Role_Id,
                    Role_Name = r.Role_Name,
                    Description = r.Description,
                    IsActive = r.IsActive,
                    Permissions = r.RolePermissions!.Select(rp => new PermissionDto
                    {
                        Permission_Id = rp.Permission.Permission_Id,
                        Permission_Name = rp.Permission.Permission_Name,
                        Description = rp.Permission.Description
                    }).ToList()
                }).ToListAsync();
        }

        public async Task<RoleResponseDto?> GetRoleByIdAsync(int id)
        {
            var role = await _context.Roles
                .Include(r => r.RolePermissions)!
                .ThenInclude(rp => rp.Permission)
                .FirstOrDefaultAsync(r => r.Role_Id == id);

            if (role == null) return null;

            return new RoleResponseDto
            {
                Role_Id = role.Role_Id,
                Role_Name = role.Role_Name,
                Description = role.Description,
                IsActive = role.IsActive,
                Permissions = role.RolePermissions!.Select(rp => new PermissionDto
                {
                    Permission_Id = rp.Permission.Permission_Id,
                    Permission_Name = rp.Permission.Permission_Name
                }).ToList()
            };
        }

        public async Task<(bool Success, string Message, int? RoleId)> CreateRoleAsync(RoleRequestDto dto)
        {
            if (await _context.Roles.AnyAsync(r => r.Role_Name == dto.Role_Name))
                return (false, "Tên Role đã tồn tại!", null);

            var requestedPermissionIds = (dto.PermissionIds ?? new List<string>())
                .Where(permissionId => !string.IsNullOrWhiteSpace(permissionId))
                .Distinct()
                .ToList();
            var validPermissionCount = await _context.Permissions
                .CountAsync(permission => requestedPermissionIds.Contains(permission.Permission_Id));

            if (validPermissionCount != requestedPermissionIds.Count)
                return (false, "Danh sách quyền có dữ liệu không hợp lệ!", null);

            var role = new Role
            {
                Role_Name = dto.Role_Name,
                Description = dto.Description,
                IsActive = dto.IsActive,
                RolePermissions = requestedPermissionIds.Select(pId => new RolePermission
                {
                    Permission_Id = pId
                }).ToList()
            };

            _context.Roles.Add(role);
            await _context.SaveChangesAsync();

            return (true, "Tạo phân quyền thành công!", role.Role_Id);
        }

        public async Task<(bool Success, string Message)> UpdateRoleAsync(int id, RoleRequestDto dto)
        {
            if (SystemRoleIds.Contains(id))
                return (false, "Không được phép chỉnh sửa vai trò hệ thống Customer hoặc Admin!");

            if (await _context.Roles.AnyAsync(r => r.Role_Name == dto.Role_Name && r.Role_Id != id))
                return (false, "Tên Role đã tồn tại ở mục khác!");

            var role = await _context.Roles
                .Include(r => r.RolePermissions)
                .FirstOrDefaultAsync(r => r.Role_Id == id);

            if (role == null) return (false, "Không tìm thấy Role!");

            var requestedPermissionIds = (dto.PermissionIds ?? new List<string>())
                .Where(permissionId => !string.IsNullOrWhiteSpace(permissionId))
                .Distinct()
                .ToHashSet();
            var validPermissionIds = await _context.Permissions
                .Where(permission => requestedPermissionIds.Contains(permission.Permission_Id))
                .Select(permission => permission.Permission_Id)
                .ToListAsync();

            if (validPermissionIds.Count != requestedPermissionIds.Count)
                return (false, "Danh sách quyền có dữ liệu không hợp lệ!");

            // Cập nhật thông tin cơ bản
            role.Role_Name = dto.Role_Name;
            role.Description = dto.Description;
            role.IsActive = dto.IsActive;

            var currentRolePermissions = role.RolePermissions ?? new List<RolePermission>();
            var currentPermissionIds = currentRolePermissions
                .Select(rolePermission => rolePermission.Permission_Id)
                .ToHashSet();

            var removedPermissions = currentRolePermissions
                .Where(rolePermission => !requestedPermissionIds.Contains(rolePermission.Permission_Id));
            _context.RolePermissions.RemoveRange(removedPermissions);

            var addedPermissions = requestedPermissionIds
                .Where(permissionId => !currentPermissionIds.Contains(permissionId))
                .Select(permissionId => new RolePermission
                {
                    Role_Id = id,
                    Permission_Id = permissionId
                });
            await _context.RolePermissions.AddRangeAsync(addedPermissions);

            await _context.SaveChangesAsync();
            return (true, "Cập nhật phân quyền thành công!");
        }

        public async Task<(bool Success, string Message)> DeleteRoleAsync(int id)
        {
            if (SystemRoleIds.Contains(id))
                return (false, "Không được phép xóa vai trò hệ thống Customer hoặc Admin!");

            var role = await _context.Roles.Include(r => r.Users).FirstOrDefaultAsync(r => r.Role_Id == id);

            if (role == null) return (false, "Không tìm thấy Role!");
            if (role.Users != null && role.Users.Any())
                return (false, $"Không thể xóa Role này vì đang có {role.Users.Count} nhân viên/người dùng sử dụng.");

            _context.Roles.Remove(role);
            await _context.SaveChangesAsync();
            return (true, "Xóa Role thành công!");
        }
    }
}
