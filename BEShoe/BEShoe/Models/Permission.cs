using System.ComponentModel.DataAnnotations;

namespace BEShoe.Models
{
    public class Permission
    {
        [Key]
        [MaxLength(50)]
        public string Permission_Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Permission_Name { get; set; }

        public string? Description { get; set; }

        // Navigation property
        public ICollection<RolePermission>? RolePermissions { get; set; }
    }
}