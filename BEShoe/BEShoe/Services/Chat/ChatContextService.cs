using BEShoe.Data;
using BEShoe.Interfaces.Chat;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.Services.Chat
{
    public class ChatContextService : IChatContextService
    {
        private readonly ApplicationDbContext _context;

        public ChatContextService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<string> BuildProductContextAsync()
        {
            var productsDb = await _context.Products
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .Include(p => p.ProductDetails)
                    .ThenInclude(pd => pd.Variant)
                .Include(p => p.ProductDetails)
                    .ThenInclude(pd => pd.Size)
                .Take(10)
                .ToListAsync();

            var availableProducts = productsDb.Select(product =>
            {
                var brandName = product.Brand?.Brand_Name ?? "Chưa xác định";
                var categoryName = product.Category?.Category_Name ?? "Chưa xác định";

                var colors = product.ProductDetails?
                    .Where(detail => detail.Variant != null)
                    .Select(detail => detail.Variant.Variants_Name)
                    .Distinct() ?? new List<string>();
                var colorText = colors.Any() ? string.Join(", ", colors) : "Nhiều màu";

                var sizes = product.ProductDetails?
                    .Where(detail => detail.Size != null)
                    .Select(detail => detail.Size.Size_Name)
                    .Distinct() ?? new List<string>();
                var sizeText = sizes.Any() ? string.Join(", ", sizes) : "Đủ size";

                return $"[Mã: {product.Product_Id}, Tên: {product.Product_Name}, Thương hiệu: {brandName}, Loại: {categoryName}, Giá: {product.Price:N0}đ, Màu: {colorText}, Size: {sizeText}]";
            }).ToList();

            return availableProducts.Any()
                ? string.Join(" | ", availableProducts)
                : "Hiện tại shop đang tạm hết hàng.";
        }

        public async Task<string> BuildDiscountEventContextAsync()
        {
            var activeEventsDb = await _context.DiscountEvents
                .Where(discountEvent => discountEvent.StartDate <= DateTime.Now && discountEvent.EndDate >= DateTime.Now)
                .ToListAsync();

            var activeEvents = activeEventsDb.Select(discountEvent =>
            {
                var isPercentage = discountEvent.DiscountType.ToString() == "1";
                var discountDisplay = isPercentage
                    ? $"{discountEvent.DiscountValue}%"
                    : $"{discountEvent.DiscountValue:N0}đ";

                return $"[Mã sự kiện: {discountEvent.Event_Id}, Sự kiện: {discountEvent.EventName}, Mức giảm: {discountDisplay}, Áp dụng từ {discountEvent.StartDate:dd/MM/yyyy} đến {discountEvent.EndDate:dd/MM/yyyy}]";
            }).ToList();

            return activeEvents.Any()
                ? string.Join(" | ", activeEvents)
                : "Hiện tại không có chương trình khuyến mãi nào.";
        }
    }
}
