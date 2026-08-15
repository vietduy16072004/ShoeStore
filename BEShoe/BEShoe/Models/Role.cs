using System.ComponentModel.DataAnnotations;

namespace BEShoe.Models
{
    public class Role
    {
        [Key]
        public int Role_Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Role_Name { get; set; }

        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation properties
        public ICollection<User>? Users { get; set; }
        public ICollection<RolePermission>? RolePermissions { get; set; }
    }
}