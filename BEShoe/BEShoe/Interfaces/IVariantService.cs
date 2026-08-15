using BEShoe.DTO;
using BEShoe.Models;

namespace BEShoe.Interfaces
{
    public interface IVariantService
    {
        Task<IEnumerable<object>> GetAllAsync();
        Task<(bool Success, string Message, Variant? Data)> CreateAsync(VariantDto dto);
        Task<(bool Success, string Message, Variant? Data)> UpdateAsync(int id, VariantDto dto);
        Task<(bool Success, string Message)> DeleteAsync(int id);
    }
}
