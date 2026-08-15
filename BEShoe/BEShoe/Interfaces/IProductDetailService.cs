using BEShoe.DTO;
using Microsoft.AspNetCore.Http;

namespace BEShoe.Interfaces
{
    public interface IProductDetailService
    {
        Task<IEnumerable<ProductDetailResponseDto>> GetByProductIdAsync(int productId);
        Task<ProductDetailResponseDto?> GetDetailByIdAsync(int id);
        Task<(bool Success, string Message)> CreateDetailAsync(ProductDetailRequestDto dto);
        Task<(bool Success, string Message)> UpdateDetailAsync(int id, ProductDetailRequestDto dto);
        Task<(bool Success, string Message)> DeleteDetailAsync(int id);
        Task<(bool Success, string Message)> DeleteImageAsync(int imageId);
        Task<(bool Success, string Message, string? NewUrl)> ReplaceImageAsync(int imageId, IFormFile newFile);
    }
}
