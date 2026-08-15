using BEShoe.DTO;
using BEShoe.Models;

namespace BEShoe.Interfaces
{
    public interface ISizeService
    {
        Task<IEnumerable<object>> GetAllAsync();
        Task<(bool Success, string Message, Size? Data)> CreateAsync(SizeDto dto);
        Task<(bool Success, string Message, Size? Data)> UpdateAsync(int id, SizeDto dto);
        Task<(bool Success, string Message)> DeleteAsync(int id);
    }
}
