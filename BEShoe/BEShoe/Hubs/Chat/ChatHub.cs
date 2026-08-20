using System.Security.Claims;
using BEShoe.Interfaces.Chat;
using Microsoft.AspNetCore.SignalR;

namespace BEShoe.Hubs.Chat
{
    public class ChatHub : Hub
    {
        private const string ManageChatPermission = "MANAGE_CHAT";
        private const string AdminGroupName = "AdminGroup";

        private readonly IChatMessagingService _chatMessagingService;

        public ChatHub(IChatMessagingService chatMessagingService)
        {
            _chatMessagingService = chatMessagingService;
        }

        // Khi khách hoặc Admin mở khung chat, FE gọi hàm này để tham gia phòng.
        public Task JoinSession(Guid sessionId)
        {
            return Groups.AddToGroupAsync(Context.ConnectionId, sessionId.ToString());
        }

        // Admin gọi hàm này để nhận thông báo hỗ trợ từ tất cả phiên khách hàng.
        public Task JoinAdminGroup()
        {
            if (!CanManageChat())
            {
                throw new HubException("Tài khoản không có quyền quản lý chat.");
            }

            return Groups.AddToGroupAsync(Context.ConnectionId, AdminGroupName);
        }

        public Task SendMessage(Guid sessionId, string senderType, string content)
        {
            return _chatMessagingService.SendMessageAsync(
                sessionId,
                senderType,
                content,
                GetCurrentUserId(),
                CanManageChat());
        }

        private bool CanManageChat()
        {
            return Context.User?.IsInRole("Admin") == true ||
                Context.User?.HasClaim("permission", ManageChatPermission) == true;
        }

        private Guid? GetCurrentUserId()
        {
            var userIdValue = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(userIdValue, out var userId) ? userId : null;
        }
    }
}
