namespace BEShoe.Interfaces.Chat
{
    public interface IChatContextService
    {
        Task<string> BuildProductContextAsync();
        Task<string> BuildDiscountEventContextAsync();
    }
}
