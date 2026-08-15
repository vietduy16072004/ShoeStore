using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BEShoe.Models
{
    public class ChatMessage
    {
        [Key]
        public int MessageId { get; set; }

        // Khóa ngoại trỏ về bảng ChatSession
        public Guid SessionId { get; set; }

        [ForeignKey("SessionId")]
        public ChatSession? ChatSession { get; set; }

        // Phân loại người gửi. Chúng ta sẽ quy ước có 3 loại chuỗi: "Customer", "AI", "Admin"
        [Required]
        [MaxLength(20)]
        public string SenderType { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;

        public DateTime Timestamp { get; set; } = DateTime.Now;
    }
}