namespace BEShoe.Interfaces.Chat
{
    public interface IChatNotificationService
    {
        Task SendMessageToSessionAsync(Guid sessionId, string senderType, string content);
        Task NotifyAdminAsync(string message, Guid sessionId);
    }
}
