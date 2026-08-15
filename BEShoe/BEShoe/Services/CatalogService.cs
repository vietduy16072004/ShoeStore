using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.Services
{
    public class CatalogService : ICatalogService
    {
        private readonly ApplicationDbContext _context;
        private readonly PriceService _priceService;

        public CatalogService(ApplicationDbContext context, PriceService priceService)
        {
            _context = context;
            _priceService = priceService;

        }

        public async Task<PagedResponseDto<ProductCatalogDto>> GetProductsAsync(string? search, int? brandId, int? categoryId, decimal? minPrice, decimal? maxPrice, int page, int pageSize)
        {
            if (page < 1) page = 1;

            var query = _context.Products
                .Where(p => p.Status == StatusProduct.Selling)
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(p => EF.Functions.Like(p.Product_Name, $"%{search}%"));

            if (brandId.HasValue) query = query.Where(p => p.Brand_Id == brandId.Value);
            if (categoryId.HasValue) query = query.Where(p => p.Category_Id == categoryId.Value);
            var allProductsRaw = await query.ToListAsync();

            var mappedList = allProductsRaw.Select(p =>
            {
                decimal bestPrice = _priceService.CalculateBestPrice(p.Product_Id);
                int realDiscount = (p.Price > 0) ? (int)((p.Price - bestPrice) / p.Price * 100) : 0;

                return new ProductCatalogDto
                {
                    Product_Id = p.Product_Id,
                    Product_Name = p.Product_Name,
                    OriginalPrice = p.Price,
                    FinalPrice = bestPrice,
                    DiscountPercent = realDiscount,
                    ImageUrl = p.ImageUrl,
                    Category_Name = p.Category?.Category_Name,
                    Brand_Name = p.Brand?.Brand_Name,
                    Status = p.Status.ToString()
                };
            }).ToList();

            if (minPrice.HasValue && minPrice.Value > 0) mappedList = mappedList.Where(p => p.FinalPrice >= minPrice.Value).ToList();
            if (maxPrice.HasValue) mappedList = mappedList.Where(p => p.FinalPrice <= maxPrice.Value).ToList();

            var totalItems = mappedList.Count;
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            var pagedProducts = mappedList.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            return new PagedResponseDto<ProductCatalogDto>
            {
                Items = pagedProducts,
                CurrentPage = page,
                TotalPages = totalPages,
                TotalItems = totalItems,
                PageSize = pageSize
            };
        }

        public async Task<IEnumerable<object>> GetActiveSaleEventsAsync()
        {
            var today = DateTime.Now;
            return await _context.DiscountEvents
                .Where(e => e.IsActive && e.StartDate <= today && e.EndDate >= today)
                .Select(e => new
                {
                    e.Event_Id,
                    e.EventName,
                    e.DiscountValue,
                    e.DiscountType,
                    e.EndDate,
                    ProductsInEvent = e.EventDetails.Select(ed => new
                    {
                        ed.Product.Product_Id,
                        ed.Product.Product_Name,
                        ed.Product.ImageUrl,
                        ed.Product.Price
                    }).ToList()
                })
                .OrderByDescending(e => e.EndDate)
                .ToListAsync<object>();
        }

    }
}
