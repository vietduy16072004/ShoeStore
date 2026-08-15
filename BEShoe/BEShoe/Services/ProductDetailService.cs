using Microsoft.EntityFrameworkCore;
using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.Interfaces;
using BEShoe.Models;

namespace BEShoe.Services
{
    public class ProductDetailService : IProductDetailService
    {
        private readonly ApplicationDbContext _context;
        private readonly string _storageRoot = "wwwroot/assets/productdetail";

        public ProductDetailService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<ProductDetailResponseDto>> GetByProductIdAsync(int productId)
        {
            return await _context.ProductDetails
                .Include(pd => pd.Size).Include(pd => pd.Variant).Include(pd => pd.ProductImages)
                .Where(pd => pd.Product_Id == productId)
                .Select(pd => new ProductDetailResponseDto
                {
                    ProductDetail_Id = pd.ProductDetail_Id,
                    Product_Id = pd.Product_Id,
                    Size_Name = pd.Size!.Size_Name,
                    Variants_Name = pd.Variant!.Variants_Name,
                    Quantity = pd.Quantity,
                    ProductImages = pd.ProductImages!.Select(i => new ProductImageDto { ProductImage_Id = i.ProductImage_Id, ImageUrl = $"/assets/productdetail/{pd.Product_Id}/{i.ImagePath}", DisplayOrder = i.DisplayOrder }).ToList()
                }).ToListAsync();
        }

        public async Task<ProductDetailResponseDto?> GetDetailByIdAsync(int id)
        {
            var pd = await _context.ProductDetails
                .Include(d => d.Product).Include(d => d.Size).Include(d => d.Variant).Include(d => d.ProductImages)
                .FirstOrDefaultAsync(d => d.ProductDetail_Id == id);

            if (pd == null) return null;

            return new ProductDetailResponseDto
            {
                ProductDetail_Id = pd.ProductDetail_Id,
                Product_Id = pd.Product_Id,
                Product_Name = pd.Product?.Product_Name,
                Price = pd.Product?.Price ?? 0,
                Discount = pd.Product?.Discount ?? 0,
                Size_Name = pd.Size?.Size_Name,
                Variants_Name = pd.Variant?.Variants_Name,
                Quantity = pd.Quantity,
                ProductImages = pd.ProductImages?.Select(i => new ProductImageDto { ProductImage_Id = i.ProductImage_Id, ImageUrl = $"/assets/productdetail/{pd.Product_Id}/{i.ImagePath}", DisplayOrder = i.DisplayOrder }).ToList()
            };
        }

        public async Task<(bool Success, string Message)> CreateDetailAsync(ProductDetailRequestDto dto)
        {
            if (dto.Quantity < 0) return (false, "Số lượng không được là số âm.");

            bool isDuplicate = await _context.ProductDetails.AnyAsync(pd => pd.Product_Id == dto.Product_Id && pd.Size_Id == dto.Size_Id && pd.Variants_Id == dto.Variants_Id);
            if (isDuplicate) return (false, "Cấu hình màu/size này đã tồn tại.");

            var uploadedFiles = dto.ImageFiles?.Where(f => f.Length > 0).ToList();
            if (uploadedFiles != null && uploadedFiles.Count > 3) return (false, "Chỉ được upload tối đa 3 ảnh.");

            var detail = new ProductDetail { Product_Id = dto.Product_Id, Size_Id = dto.Size_Id, Variants_Id = dto.Variants_Id, Quantity = dto.Quantity };
            _context.ProductDetails.Add(detail);
            await _context.SaveChangesAsync();

            if (uploadedFiles != null && uploadedFiles.Any())
            {
                var productFolder = GetProductDetailImageFolder(dto.Product_Id);
                Directory.CreateDirectory(productFolder);

                int order = 1;
                foreach (var file in uploadedFiles)
                {
                    if (IsImageValid(file))
                    {
                        var fileName = $"{detail.ProductDetail_Id}_{Guid.NewGuid()}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
                        var filePath = Path.Combine(productFolder, fileName);
                        using (var stream = new FileStream(filePath, FileMode.Create)) { await file.CopyToAsync(stream); }
                        _context.ProductImages.Add(new ProductImage { ProductDetail_Id = detail.ProductDetail_Id, ImagePath = fileName, DisplayOrder = order++ });
                    }
                }
                await _context.SaveChangesAsync();
            }
            await CheckAndUpdateProductStatus(dto.Product_Id);
            return (true, "Thêm chi tiết thành công!");
        }

        public async Task<(bool Success, string Message)> UpdateDetailAsync(int id, ProductDetailRequestDto dto)
        {
            if (dto.Quantity < 0) return (false, "Số lượng không được là số âm.");

            var detail = await _context.ProductDetails.Include(pd => pd.ProductImages).FirstOrDefaultAsync(d => d.ProductDetail_Id == id);
            if (detail == null) return (false, "Không tìm thấy cấu hình");

            detail.Size_Id = dto.Size_Id; detail.Variants_Id = dto.Variants_Id; detail.Quantity = dto.Quantity;

            var newFiles = dto.ImageFiles?.Where(f => f.Length > 0).ToList();
            if (newFiles != null && newFiles.Any())
            {
                if (detail.ProductImages!.Count + newFiles.Count > 3) return (false, "Tổng số ảnh vượt quá 3 ảnh.");

                var productFolder = GetProductDetailImageFolder(detail.Product_Id);
                Directory.CreateDirectory(productFolder);

                int maxOrder = detail.ProductImages.Any() ? detail.ProductImages.Max(i => i.DisplayOrder) : 0;
                foreach (var file in newFiles)
                {
                    if (IsImageValid(file))
                    {
                        var fileName = $"{detail.ProductDetail_Id}_{Guid.NewGuid()}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
                        var filePath = Path.Combine(productFolder, fileName);
                        using (var stream = new FileStream(filePath, FileMode.Create)) { await file.CopyToAsync(stream); }
                        detail.ProductImages.Add(new ProductImage { ImagePath = fileName, DisplayOrder = ++maxOrder });
                    }
                }
            }
            await _context.SaveChangesAsync();
            await CheckAndUpdateProductStatus(detail.Product_Id);
            return (true, "Cập nhật thành công!");
        }

        public async Task<(bool Success, string Message)> DeleteDetailAsync(int id)
        {
            var detail = await _context.ProductDetails.Include(pd => pd.ProductImages).FirstOrDefaultAsync(pd => pd.ProductDetail_Id == id);
            if (detail == null) return (false, "Không tìm thấy");

            var cartUserCount = await _context.CartItems
                .AsNoTracking()
                .Where(item => item.ProductDetail_Id == id)
                .Select(item => item.User_Id)
                .Distinct()
                .CountAsync();

            if (cartUserCount > 0)
            {
                return (
                    false,
                    $"Không thể xóa chi tiết sản phẩm vì đang nằm trong giỏ hàng của {cartUserCount} khách hàng. " +
                    "Bạn có thể đặt số lượng tồn kho về 0 để ngừng bán cấu hình này.");
            }

            var relatedOrderCount = await _context.OrderDetails
                .AsNoTracking()
                .Where(item => item.ProductDetail_Id == id)
                .Select(item => item.Order_Id)
                .Distinct()
                .CountAsync();

            if (relatedOrderCount > 0)
            {
                return (
                    false,
                    $"Không thể xóa chi tiết sản phẩm vì đã được ghi nhận trong {relatedOrderCount} đơn hàng. " +
                    "Cần giữ dữ liệu này để bảo toàn lịch sử đơn hàng.");
            }

            int productId = detail.Product_Id;
            var imagePaths = detail.ProductImages?
                .Select(image => Path.Combine(GetProductDetailImageFolder(detail.Product_Id), image.ImagePath))
                .ToList() ?? new List<string>();

            if (detail.ProductImages != null)
            {
                _context.ProductImages.RemoveRange(detail.ProductImages);
            }

            _context.ProductDetails.Remove(detail);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return (
                    false,
                    "Không thể xóa chi tiết sản phẩm vì dữ liệu này đang được một chức năng khác sử dụng.");
            }

            foreach (var imagePath in imagePaths)
            {
                if (System.IO.File.Exists(imagePath)) System.IO.File.Delete(imagePath);
            }

            await CheckAndUpdateProductStatus(productId);
            return (true, "Xoá cấu hình thành công");
        }

        public async Task<(bool Success, string Message)> DeleteImageAsync(int imageId)
        {
            var image = await _context.ProductImages
                .Include(i => i.ProductDetail)
                .FirstOrDefaultAsync(i => i.ProductImage_Id == imageId);
            if (image == null) return (false, "Không tìm thấy ảnh");

            var filePath = Path.Combine(GetProductDetailImageFolder(image.ProductDetail!.Product_Id), image.ImagePath);
            if (System.IO.File.Exists(filePath)) System.IO.File.Delete(filePath);

            _context.ProductImages.Remove(image);
            await _context.SaveChangesAsync();
            return (true, "Đã xoá ảnh");
        }

        public async Task<(bool Success, string Message, string? NewUrl)> ReplaceImageAsync(int imageId, IFormFile newFile)
        {
            if (newFile == null || newFile.Length == 0) return (false, "File không hợp lệ", null);

            var image = await _context.ProductImages
                .Include(i => i.ProductDetail)
                .FirstOrDefaultAsync(i => i.ProductImage_Id == imageId);
            if (image == null) return (false, "Không tìm thấy ảnh", null);

            var productFolder = GetProductDetailImageFolder(image.ProductDetail!.Product_Id);
            Directory.CreateDirectory(productFolder);

            var oldPath = Path.Combine(productFolder, image.ImagePath);
            if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);

            var newFileName = $"{image.ProductDetail_Id}_{Guid.NewGuid()}{Path.GetExtension(newFile.FileName).ToLowerInvariant()}";
            var newPath = Path.Combine(productFolder, newFileName);

            using (var stream = new FileStream(newPath, FileMode.Create)) { await newFile.CopyToAsync(stream); }
            image.ImagePath = newFileName;
            await _context.SaveChangesAsync();

            return (true, "Thay ảnh thành công", $"/assets/productdetail/{image.ProductDetail.Product_Id}/{newFileName}");
        }

        private bool IsImageValid(IFormFile file)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            return file.Length > 0 && new[] { ".jpg", ".jpeg", ".png", ".gif" }.Contains(ext);
        }

        private string GetProductDetailImageFolder(int productId)
        {
            return Path.Combine(Directory.GetCurrentDirectory(), _storageRoot, productId.ToString());
        }

        private async Task CheckAndUpdateProductStatus(int productId)
        {
            var product = await _context.Products.Include(p => p.ProductDetails).FirstOrDefaultAsync(p => p.Product_Id == productId);
            if (product == null) return;

            bool hasStock = product.ProductDetails != null && product.ProductDetails.Any(pd => pd.Quantity > 0);

            if (!hasStock && product.Status == StatusProduct.Selling) product.Status = StatusProduct.OutOfStock;
            else if (hasStock && product.Status == StatusProduct.OutOfStock) product.Status = StatusProduct.Selling;

            _context.Products.Update(product);
            await _context.SaveChangesAsync();
        }
    }
}
