using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BEShoe.Models
{
    public class ChatSession
    {
        [Key]
        public Guid SessionId { get; set; } = Guid.NewGuid();

        // Cho phép Null để khách vãng lai (chưa đăng nhập) cũng có thể chat
        public Guid? User_Id { get; set; }

        [ForeignKey("User_Id")]
        public User? AppUser { get; set; }

        public DateTime StartedAt { get; set; } = DateTime.Now;

        // Dùng để sắp xếp các phiên chat mới nhất lên đầu danh sách cho Admin xem
        public DateTime LastMessageAt { get; set; } = DateTime.Now;

        // Trạng thái: True = Đang chat với AI, False = Đã chuyển sang chat với Admin
        public bool IsBotActive { get; set; } = true;

        // Trạng thái phiên: True = đang dùng, False = đã đóng để bắt đầu phiên mới
        public bool IsActive { get; set; } = true;

        public DateTime? ClosedAt { get; set; }

        // Một phiên chat sẽ có nhiều tin nhắn
        public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
    }
}
