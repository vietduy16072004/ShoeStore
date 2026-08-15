using System.ComponentModel.DataAnnotations.Schema;

namespace BEShoe.Models
{
    public class RolePermission
    {
        public int Role_Id { get; set; }
        [ForeignKey("Role_Id")]
        public Role? Role { get; set; }

        public string Permission_Id { get; set; }
        [ForeignKey("Permission_Id")]
        public Permission? Permission { get; set; }
    }
}