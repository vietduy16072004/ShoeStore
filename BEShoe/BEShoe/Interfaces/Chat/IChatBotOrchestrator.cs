namespace BEShoe.Interfaces.Chat
{
    public interface IChatBotOrchestrator
    {
        Task ProcessCustomerMessageAsync(Guid sessionId, string content);
    }
}
