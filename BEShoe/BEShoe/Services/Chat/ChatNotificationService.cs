using BEShoe.Hubs.Chat;
using BEShoe.Interfaces.Chat;
using Microsoft.AspNetCore.SignalR;

namespace BEShoe.Services.Chat
{
    public class ChatNotificationService : IChatNotificationService
    {
        private const string AdminGroupName = "AdminGroup";

        private readonly IHubContext<ChatHub> _hubContext;

        public ChatNotificationService(IHubContext<ChatHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public Task SendMessageToSessionAsync(Guid sessionId, string senderType, string content)
        {
            return _hubContext.Clients
                .Group(sessionId.ToString())
                .SendAsync("ReceiveMessage", senderType, content);
        }

        public Task NotifyAdminAsync(string message, Guid sessionId)
        {
            return _hubContext.Clients
                .Group(AdminGroupName)
                .SendAsync("NotifyAdmin", message, sessionId);
        }
    }
}
