using BEShoe.DTO;
using BEShoe.Enums;

namespace BEShoe.Interfaces
{
    public interface IProductService
    {
        Task<(IEnumerable<ProductResponseDto> Items, int TotalPages, int CurrentPage, int TotalCount)> GetAllAsync(string? searchName, int? brandId, int? categoryId, StatusProduct? status, int page);
        Task<ProductResponseDto?> GetDetailAsync(int id);
        Task<(bool Success, string Message, int? ProductId)> CreateProductAsync(ProductRequestDto dto);
        Task<(bool Success, string Message)> UpdateProductAsync(int id, ProductRequestDto dto);
        Task<(bool Success, string Message)> DeleteProductAsync(int id);
        Task<IEnumerable<object>> SearchAsync(string term);
    }
}
