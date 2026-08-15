using BEShoe.DTO;

namespace BEShoe.Interfaces
{
    public interface ICatalogService
    {
        Task<PagedResponseDto<ProductCatalogDto>> GetProductsAsync(string? search, int? brandId, int? categoryId, decimal? minPrice, decimal? maxPrice, int page, int pageSize);
        Task<IEnumerable<object>> GetActiveSaleEventsAsync();
    }
}
