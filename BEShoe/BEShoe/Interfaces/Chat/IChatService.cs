using BEShoe.DTO;

namespace BEShoe.Interfaces.Chat
{
    public interface IChatService
    {
        Task<IEnumerable<ChatSessionResponseDto>> GetAllSessionsAsync();
        Task<ChatSessionResponseDto> GetOrCreateUserSessionAsync(Guid userId);
        Task<ChatSessionResponseDto> StartNewUserSessionAsync(Guid userId);
        Task<(bool Success, string Message, IEnumerable<ChatMessageResponseDto> Messages)> GetMessagesHistoryAsync(Guid sessionId, Guid? currentUserId, bool isAdmin);
    }
}
