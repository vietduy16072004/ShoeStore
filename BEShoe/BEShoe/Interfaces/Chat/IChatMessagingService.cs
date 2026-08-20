namespace BEShoe.Interfaces.Chat
{
    public interface IChatMessagingService
    {
        Task SendMessageAsync(
            Guid sessionId,
            string senderType,
            string content,
            Guid? currentUserId,
            bool canManageChat);
    }
}
