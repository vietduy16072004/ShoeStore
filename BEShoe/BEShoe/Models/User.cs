using BEShoe.Models;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BEShoe.Models
{
    public class User
    {
        public Guid User_Id { get; set; }

        public string Username { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;
        public string Fullname { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string? Phone { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Address { get; set; }
        public bool IsActive { get; set; } = true;
        public bool MustChangePassword { get; set; }
        public DateTime? TemporaryPasswordExpiresAt { get; set; }
        public int? Role_Id { get; set; }
        [ForeignKey("Role_Id")]
        public Role? Role { get; set; }

        // === THUỘC TÍNH BỔ SUNG CHO SOCIAL LOGIN ===
        public string? Provider { get; set; }   // Ví dụ: "Google", "Facebook"
        public string? ProviderId { get; set; } // ID duy nhất từ nền tảng Social trả về

        // Quan hệ 1 User -> N Orders
        public ICollection<Order> Orders { get; set; } = new List<Order>();
        // Quan hệ 1 User -> N Comments (Mới thêm)
        public ICollection<ProductComment> ProductComments { get; set; } = new List<ProductComment>();
        public ICollection<ReturnRequest> ReturnRequests { get; set; } = new List<ReturnRequest>();
        public ICollection<WarrantyRequest> WarrantyRequests { get; set; } = new List<WarrantyRequest>();
    }
}
