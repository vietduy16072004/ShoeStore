using BEShoe.Data;
using BEShoe.Interfaces.Chat;
using BEShoe.Models;
using BEShoe.Services.ExternalServices;

namespace BEShoe.Services.Chat
{
    public class ChatBotOrchestrator : IChatBotOrchestrator
    {
        private readonly ApplicationDbContext _context;
        private readonly IChatContextService _chatContextService;
        private readonly IChatNotificationService _notificationService;
        private readonly GeminiApiService _geminiService;

        public ChatBotOrchestrator(
            ApplicationDbContext context,
            IChatContextService chatContextService,
            IChatNotificationService notificationService,
            GeminiApiService geminiService)
        {
            _context = context;
            _chatContextService = chatContextService;
            _notificationService = notificationService;
            _geminiService = geminiService;
        }

        public async Task ProcessCustomerMessageAsync(Guid sessionId, string content)
        {
            var session = await _context.ChatSessions.FindAsync(sessionId);
            if (session == null || !session.IsBotActive)
            {
                return;
            }

            var keywords = new[] { "nhân viên", "admin", "người thật", "hỗ trợ", "tư vấn viên" };

            if (keywords.Any(keyword => content.ToLower().Contains(keyword)))
            {
                session.IsBotActive = false;
                await _context.SaveChangesAsync();

                await _notificationService.NotifyAdminAsync("Có khách hàng cần hỗ trợ trực tiếp!", sessionId);

                var systemMessage = new ChatMessage
                {
                    SessionId = sessionId,
                    SenderType = "System",
                    Content = "Đã thông báo cho nhân viên. Bạn vui lòng chờ trong giây lát nhé...",
                    Timestamp = DateTime.Now
                };
                _context.ChatMessages.Add(systemMessage);
                await _context.SaveChangesAsync();
                await _notificationService.SendMessageToSessionAsync(
                    sessionId,
                    "System",
                    systemMessage.Content);

                return;
            }

            var productContext = await _chatContextService.BuildProductContextAsync();
            var eventContext = await _chatContextService.BuildDiscountEventContextAsync();
            var aiResponse = await _geminiService.GetAIResponseAsync(content, productContext, eventContext);

            var aiMessage = new ChatMessage
            {
                SessionId = sessionId,
                SenderType = "AI",
                Content = aiResponse,
                Timestamp = DateTime.Now
            };
            _context.ChatMessages.Add(aiMessage);
            await _context.SaveChangesAsync();

            await _notificationService.SendMessageToSessionAsync(sessionId, "AI", aiResponse);
        }
    }
}
