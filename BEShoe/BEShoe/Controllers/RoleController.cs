using BEShoe.Attributes;
using BEShoe.DTO;
using BEShoe.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BEShoe.Controllers
{
    [Route("api/admin/[controller]")]
    [ApiController]
    // [Authorize] // Đảm bảo đã đăng nhập
    public class RoleController : ControllerBase
    {
        private readonly IRoleService _roleService;

        public RoleController(IRoleService roleService)
        {
            _roleService = roleService;
        }

        // --- PERMISSION ENDPOINTS ---
        [HttpGet("permissions")]
        [RequirePermission("MANAGE_ROLE", "Quản lý Phân quyền")]
        public async Task<IActionResult> GetAllPermissions()
        {
            var result = await _roleService.GetAllPermissionsAsync();
            return Ok(result);
        }

        // --- ROLE ENDPOINTS ---
        [HttpGet]
        [RequirePermission("MANAGE_ROLE", "Quản lý Phân quyền")]
        public async Task<IActionResult> GetAllRoles()
        {
            var result = await _roleService.GetAllRolesAsync();
            return Ok(result);
        }

        [HttpGet("options")]
        [RequirePermission("MANAGE_USER", "Quản lý Người dùng")]
        public async Task<IActionResult> GetRoleOptions()
        {
            var roles = await _roleService.GetAllRolesAsync();
            var options = roles
                .Where(role => role.Role_Id != 2 &&
                    !string.Equals(role.Role_Name, "Admin", StringComparison.OrdinalIgnoreCase))
                .Select(role => new
                {
                    role_Id = role.Role_Id,
                    role_Name = role.Role_Name,
                    isActive = role.IsActive
                });

            return Ok(new { success = true, data = options });
        }

        [HttpGet("{id}")]
        [RequirePermission("MANAGE_ROLE", "Quản lý Phân quyền")]
        public async Task<IActionResult> GetRoleById(int id)
        {
            var result = await _roleService.GetRoleByIdAsync(id);
            if (result == null) return NotFound("Không tìm thấy Role");
            return Ok(result);
        }

        [HttpPost]
        [RequirePermission("MANAGE_ROLE", "Quản lý Phân quyền")]
        public async Task<IActionResult> CreateRole([FromBody] RoleRequestDto dto)
        {
            var result = await _roleService.CreateRoleAsync(dto);
            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message, roleId = result.RoleId });
        }

        [HttpPut("{id}")]
        [RequirePermission("MANAGE_ROLE", "Quản lý Phân quyền")]
        public async Task<IActionResult> UpdateRole(int id, [FromBody] RoleRequestDto dto)
        {
            var result = await _roleService.UpdateRoleAsync(id, dto);
            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }

        [HttpDelete("{id}")]
        [RequirePermission("MANAGE_ROLE", "Quản lý Phân quyền")]
        public async Task<IActionResult> DeleteRole(int id)
        {
            var result = await _roleService.DeleteRoleAsync(id);
            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }
    }
}
