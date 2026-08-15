using BEShoe.DTO;

namespace BEShoe.Interfaces
{
    public interface IRoleService
    {
        Task<IEnumerable<PermissionDto>> GetAllPermissionsAsync();
        Task<IEnumerable<RoleResponseDto>> GetAllRolesAsync();
        Task<RoleResponseDto?> GetRoleByIdAsync(int id);
        Task<(bool Success, string Message, int? RoleId)> CreateRoleAsync(RoleRequestDto dto);
        Task<(bool Success, string Message)> UpdateRoleAsync(int id, RoleRequestDto dto);
        Task<(bool Success, string Message)> DeleteRoleAsync(int id);
    }
}