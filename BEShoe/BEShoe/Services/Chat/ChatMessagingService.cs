using BEShoe.Data;
using BEShoe.Interfaces.Chat;
using BEShoe.Models;
using Microsoft.AspNetCore.SignalR;

namespace BEShoe.Services.Chat
{
    public class ChatMessagingService : IChatMessagingService
    {
        private readonly ApplicationDbContext _context;
        private readonly IChatBotOrchestrator _chatBotOrchestrator;
        private readonly IChatNotificationService _notificationService;

        public ChatMessagingService(
            ApplicationDbContext context,
            IChatBotOrchestrator chatBotOrchestrator,
            IChatNotificationService notificationService)
        {
            _context = context;
            _chatBotOrchestrator = chatBotOrchestrator;
            _notificationService = notificationService;
        }

        public async Task SendMessageAsync(
            Guid sessionId,
            string senderType,
            string content,
            Guid? currentUserId,
            bool canManageChat)
        {
            var session = await _context.ChatSessions.FindAsync(sessionId);

            if (canManageChat && senderType == "Customer")
            {
                throw new HubException("Nhân viên hỗ trợ không sử dụng phiên chat khách hàng.");
            }

            if (senderType == "Admin" && !canManageChat)
            {
                throw new HubException("Tài khoản không có quyền trả lời khách hàng.");
            }

            if (session == null)
            {
                if (senderType == "Admin")
                {
                    throw new HubException("Không tìm thấy phiên chat khách hàng.");
                }

                session = new ChatSession
                {
                    SessionId = sessionId,
                    User_Id = senderType == "Customer" ? currentUserId : null,
                    IsBotActive = true,
                    IsActive = true,
                    ClosedAt = null
                };
                _context.ChatSessions.Add(session);
            }
            else
            {
                if (!session.IsActive)
                {
                    throw new HubException("Phiên chat này đã kết thúc. Vui lòng bắt đầu cuộc trò chuyện mới.");
                }

                if (senderType == "Customer" && session.User_Id == null && currentUserId.HasValue)
                {
                    session.User_Id = currentUserId.Value;
                }
                else if (!canManageChat && session.User_Id.HasValue && session.User_Id != currentUserId)
                {
                    throw new HubException("Bạn không có quyền gửi tin nhắn vào phiên chat này.");
                }
            }

            if (senderType == "Admin")
            {
                session.IsBotActive = false;
            }

            var message = new ChatMessage
            {
                SessionId = sessionId,
                SenderType = senderType,
                Content = content,
                Timestamp = DateTime.Now
            };
            _context.ChatMessages.Add(message);
            session.LastMessageAt = DateTime.Now;
            await _context.SaveChangesAsync();

            await _notificationService.SendMessageToSessionAsync(sessionId, senderType, content);

            if (senderType == "Customer" && session.IsBotActive)
            {
                await _chatBotOrchestrator.ProcessCustomerMessageAsync(sessionId, content);
            }
        }
    }
}
