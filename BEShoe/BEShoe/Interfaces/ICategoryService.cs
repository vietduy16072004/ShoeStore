using BEShoe.DTO;
using BEShoe.Models;

namespace BEShoe.Interfaces
{
    public interface ICategoryService
    {
        Task<IEnumerable<object>> GetAllAsync();
        Task<(bool Success, string Message, Category? Data)> CreateAsync(CategoryDto dto);
        Task<(bool Success, string Message, Category? Data)> UpdateAsync(int id, CategoryDto dto);
        Task<(bool Success, string Message)> DeleteAsync(int id);
    }
}
