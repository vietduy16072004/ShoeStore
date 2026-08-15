using Microsoft.EntityFrameworkCore;
using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.Interfaces;
using BEShoe.Models;

namespace BEShoe.Services
{
    public class ProductService : IProductService
    {
        private readonly ApplicationDbContext _context;
        private readonly PriceService _priceService;
        private const int PageSize = 5;
        private readonly string _productImageFolder = "wwwroot/assets/product";

        public ProductService(ApplicationDbContext context, PriceService priceService)
        {
            _context = context;
            _priceService = priceService;
        }

        public async Task<(IEnumerable<ProductResponseDto> Items, int TotalPages, int CurrentPage, int TotalCount)> GetAllAsync(string? searchName, int? brandId, int? categoryId, StatusProduct? status, int page)
        {
            if (page < 1) page = 1;

            var query = _context.Products.Include(p => p.Brand).Include(p => p.Category).AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchName))
                query = query.Where(p => EF.Functions.Like(p.Product_Name, $"%{searchName}%"));
            if (brandId.HasValue) query = query.Where(p => p.Brand_Id == brandId.Value);
            if (categoryId.HasValue) query = query.Where(p => p.Category_Id == categoryId.Value);
            if (status.HasValue) query = query.Where(p => p.Status == status.Value);

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)PageSize);

            var productsRaw = await query.OrderByDescending(p => p.Product_Id)
                .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();

            var vmList = productsRaw.Select(p =>
            {
                decimal bestPrice = _priceService.CalculateBestPrice(p.Product_Id);
                int realDiscount = (p.Price > 0) ? (int)((p.Price - bestPrice) / p.Price * 100) : 0;

                return new ProductResponseDto
                {
                    Product_Id = p.Product_Id,
                    Product_Name = p.Product_Name,
                    Price = p.Price,
                    Discount = realDiscount,
                    FinalPrice = bestPrice,
                    Description = p.Description,
                    ImageUrl = p.ImageUrl,
                    Status = p.Status.ToString(),
                    Category_Id = p.Category_Id,
                    Category_Name = p.Category?.Category_Name,
                    Brand_Id = p.Brand_Id,
                    Brand_Name = p.Brand?.Brand_Name
                };
            }).ToList();

            return (vmList, totalPages, page, totalCount);
        }

        public async Task<ProductResponseDto?> GetDetailAsync(int id)
        {
            var product = await _context.Products
                .Include(p => p.Brand).Include(p => p.Category)
                .Include(p => p.ProductDetails)!.ThenInclude(pd => pd.Variant)
                .Include(p => p.ProductDetails)!.ThenInclude(pd => pd.Size)
                .Include(p => p.ProductDetails)!.ThenInclude(pd => pd.ProductImages.OrderBy(pi => pi.DisplayOrder))
                .FirstOrDefaultAsync(p => p.Product_Id == id);

            if (product == null) return null;

            decimal bestPrice = _priceService.CalculateBestPrice(product.Product_Id);
            int realDiscount = (product.Price > 0) ? (int)((product.Price - bestPrice) / product.Price * 100) : 0;

            const int MAX_THUMBNAILS = 5;
            var finalImages = new List<ProductImage>();
            var allSortedImages = product.ProductDetails?.OrderBy(pd => pd.ProductDetail_Id)
                .SelectMany(pd => pd.ProductImages?.OrderBy(pi => pi.DisplayOrder) ?? Enumerable.Empty<ProductImage>())
                .ToList() ?? new List<ProductImage>();

            for (int order = 1; order <= MAX_THUMBNAILS; order++)
            {
                var imagesToAdd = allSortedImages.Where(img => img.DisplayOrder == order).Where(img => !finalImages.Contains(img))
                    .Take(MAX_THUMBNAILS - finalImages.Count).ToList();
                finalImages.AddRange(imagesToAdd);
                if (finalImages.Count >= MAX_THUMBNAILS) break;
            }

            var availableDetails = product.ProductDetails?.Where(pd => pd.Size != null && pd.Variant != null).ToList();

            return new ProductResponseDto
            {
                Product_Id = product.Product_Id,
                Product_Name = product.Product_Name,
                Price = product.Price,
                FinalPrice = bestPrice,
                Discount = realDiscount,
                Description = product.Description,
                ImageUrl = product.ImageUrl,
                Status = product.Status.ToString(),
                Category_Id = product.Category_Id,
                Category_Name = product.Category?.Category_Name,
                Brand_Id = product.Brand_Id,
                Brand_Name = product.Brand?.Brand_Name,
                DisplayImages = finalImages.OrderBy(img => img.DisplayOrder).Select(i => new ProductImageDto { ProductImage_Id = i.ProductImage_Id, ImageUrl = $"/assets/productdetail/{product.Product_Id}/{i.ImagePath}", DisplayOrder = i.DisplayOrder }).ToList(),
                AvailableSizes = availableDetails?.Select(pd => new { pd.Size?.Size_Id, pd.Size?.Size_Name }).DistinctBy(s => s.Size_Id).OrderBy(s => int.TryParse(s.Size_Name, out var num) ? num : int.MaxValue).Cast<object>().ToList(),
                AvailableVariants = availableDetails?.Select(pd => new { pd.Variant?.Variants_Id, pd.Variant?.Variants_Name }).DistinctBy(v => v.Variants_Id).Cast<object>().ToList(),
                ProductDetailsJson = availableDetails?.Select(pd => new { pd.ProductDetail_Id, pd.Size_Id, pd.Variants_Id, pd.Quantity })
            };
        }

        public async Task<(bool Success, string Message, int? ProductId)> CreateProductAsync(ProductRequestDto dto)
        {
            if (await _context.Products.AnyAsync(p => p.Product_Name == dto.Product_Name))
                return (false, "Tên sản phẩm đã tồn tại!", null);

            var product = new Product
            {
                Product_Name = dto.Product_Name,
                Price = dto.Price,
                Discount = dto.Discount,
                Description = dto.Description,
                Status = dto.Status,
                Category_Id = dto.Category_Id,
                Brand_Id = dto.Brand_Id
            };

            if (dto.ImageFile != null && dto.ImageFile.Length > 0)
            {
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(dto.ImageFile.FileName).ToLowerInvariant()}";
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), _productImageFolder, fileName);
                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                using (var stream = new FileStream(filePath, FileMode.Create)) { await dto.ImageFile.CopyToAsync(stream); }
                product.ImageUrl = $"/assets/product/{fileName}";
            }

            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            return (true, "Thêm sản phẩm thành công!", product.Product_Id);
        }

        public async Task<(bool Success, string Message)> UpdateProductAsync(int id, ProductRequestDto dto)
        {
            if (await _context.Products.AnyAsync(p => p.Product_Name == dto.Product_Name && p.Product_Id != id))
                return (false, "Tên sản phẩm đã tồn tại ở sản phẩm khác!");

            var product = await _context.Products.FindAsync(id);
            if (product == null) return (false, "Không tìm thấy sản phẩm");

            product.Product_Name = dto.Product_Name; product.Price = dto.Price; product.Discount = dto.Discount;
            product.Description = dto.Description; product.Status = dto.Status; product.Category_Id = dto.Category_Id; product.Brand_Id = dto.Brand_Id;

            if (dto.ImageFile != null && dto.ImageFile.Length > 0)
            {
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(dto.ImageFile.FileName).ToLowerInvariant()}";
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), _productImageFolder, fileName);
                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                using (var stream = new FileStream(filePath, FileMode.Create)) { await dto.ImageFile.CopyToAsync(stream); }
                product.ImageUrl = $"/assets/product/{fileName}";
            }

            _context.Products.Update(product);
            await _context.SaveChangesAsync();
            return (true, "Cập nhật sản phẩm thành công!");
        }

        public async Task<(bool Success, string Message)> DeleteProductAsync(int id)
        {
            var product = await _context.Products
                .Include(p => p.ProductDetails)
                .FirstOrDefaultAsync(p => p.Product_Id == id);

            if (product == null) return (false, "Không tìm thấy sản phẩm");

            var productDetailCount = product.ProductDetails?.Count ?? 0;
            if (productDetailCount > 0)
            {
                return (false, $"Không thể xoá sản phẩm \"{product.Product_Name}\" vì đang có {productDetailCount} cấu hình chi tiết. Vui lòng xoá cấu hình chi tiết trước.");
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return (true, "Xoá sản phẩm thành công!");
        }

        public async Task<IEnumerable<object>> SearchAsync(string term)
        {
            if (string.IsNullOrWhiteSpace(term)) return new List<object>();
            return await _context.Products.Where(p => EF.Functions.Like(p.Product_Name, $"%{term}%"))
                .Select(p => new { p.Product_Id, p.Product_Name, p.Price, p.ImageUrl }).Take(10).ToListAsync<object>();
        }
    }
}
