using BEShoe.DTO;

namespace BEShoe.Interfaces
{
    public interface IDiscountEventService
    {
        Task<IEnumerable<DiscountEventResponseDto>> GetAllAsync();
        Task<(bool Success, string Message, DiscountEventDetailResponseDto? Data)> GetByIdAsync(int id);
        Task<(bool Success, string Message)> CreateAsync(DiscountEventRequestDto dto);
        Task<(bool Success, string Message)> UpdateAsync(int id, DiscountEventRequestDto dto);
        Task<(bool Success, string Message)> DeleteAsync(int id);
    }
}
