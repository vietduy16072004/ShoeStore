using BEShoe.DTO;

namespace BEShoe.Interfaces
{
    public interface ICartService
    {
        Task<IEnumerable<CartItemResponseDto>> GetCartAsync(Guid userId);
        Task<(bool Success, string Message)> AddToCartAsync(Guid userId, CartItemRequestDto dto);
        Task<(bool Success, string Message)> UpdateCartItemAsync(Guid userId, CartItemUpdateDto dto);
        Task<(bool Success, string Message)> RemoveFromCartAsync(Guid userId, int cartId);
        Task<(bool Success, string Message)> SyncLocalCartAsync(Guid userId, List<CartItemRequestDto> localCartItems);
    }
}
