namespace BEShoe.DTO
{
    public class RoleResponseDto
    {
        public int Role_Id { get; set; }
        public string Role_Name { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; }

        // Trả về luôn danh sách chi tiết các quyền của Role này
        public List<PermissionDto> Permissions { get; set; } = new List<PermissionDto>();
    }
}