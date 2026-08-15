namespace BEShoe.DTO
{
    public class RoleRequestDto
    {
        public string Role_Name { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;

        // Danh sách các mã chức năng mà Admin tick chọn (vd: ["MANAGE_PRODUCT", "MANAGE_CHAT"])
        public List<string> PermissionIds { get; set; } = new List<string>();
    }
}