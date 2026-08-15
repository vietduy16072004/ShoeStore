using BEShoe.DTO;
using BEShoe.Models;

namespace BEShoe.Interfaces
{
    public interface IBrandService
    {
        Task<IEnumerable<object>> GetAllAsync();
        Task<Brand?> GetByIdAsync(int id);
        Task<(bool Success, string Message, Brand? Data)> CreateAsync(BrandDto dto);
        Task<(bool Success, string Message, Brand? Data)> UpdateAsync(int id, BrandDto dto);
        Task<(bool Success, string Message)> DeleteAsync(int id);
    }
}
