using System;

namespace BEShoe.DTO
{
    // DTO trả về danh sách phiên chat (Dành cho Admin)
    public class ChatSessionResponseDto
    {
        public Guid SessionId { get; set; }
        public string CustomerName { get; set; } = "Khách vãng lai"; // Nếu User chưa đăng nhập thì hiện chữ này
        public DateTime StartedAt { get; set; }
        public DateTime LastMessageAt { get; set; }
        public bool IsBotActive { get; set; }
        public bool IsAdminHandling { get; set; }
        public bool IsActive { get; set; }
        public DateTime? ClosedAt { get; set; }
    }

    // DTO trả về lịch sử tin nhắn (Dành cho cả Admin và Khách)
    public class ChatMessageResponseDto
    {
        public int MessageId { get; set; }
        public string SenderType { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }
}
