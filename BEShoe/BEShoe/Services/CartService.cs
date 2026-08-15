using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Interfaces;
using BEShoe.Models;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.Services
{
    public class CartService : ICartService
    {
        private readonly ApplicationDbContext _context;
        private readonly PriceService _priceService;

        public CartService(ApplicationDbContext context, PriceService priceService)
        {
            _context = context;
            _priceService = priceService;
        }

        public async Task<IEnumerable<CartItemResponseDto>> GetCartAsync(Guid userId)
        {
            var cartItems = await _context.CartItems
                .Include(c => c.ProductDetail)!.ThenInclude(pd => pd.Product)
                .Include(c => c.ProductDetail)!.ThenInclude(pd => pd.Size)
                .Include(c => c.ProductDetail)!.ThenInclude(pd => pd.Variant)
                .Where(c => c.User_Id == userId)
                .ToListAsync();

            bool isPriceChanged = false;
            var responseList = new List<CartItemResponseDto>();

            foreach (var item in cartItems)
            {
                if (item.ProductDetail != null && item.ProductDetail.Product != null)
                {
                    // Lấy đơn giá tốt nhất hiện tại
                    decimal currentBestUnitPrice = _priceService.CalculateBestPrice(item.ProductDetail.Product_Id);
                    decimal newTotalPrice = currentBestUnitPrice * item.Quantity;
                    int stockAvailable = item.ProductDetail.Quantity;
                    bool isAvailable = stockAvailable > 0 && item.Quantity <= stockAvailable;
                    string? availabilityMessage = stockAvailable <= 0
                        ? "Sản phẩm đã hết hàng."
                        : item.Quantity > stockAvailable
                            ? $"Chỉ còn {stockAvailable} sản phẩm trong kho. Vui lòng cập nhật lại số lượng."
                            : null;

                    // Nếu giá thay đổi so với DB thì cập nhật lại DB
                    if (item.Price != newTotalPrice)
                    {
                        item.Price = newTotalPrice;
                        _context.CartItems.Update(item);
                        isPriceChanged = true;
                    }

                    responseList.Add(new CartItemResponseDto
                    {
                        Cart_Id = item.Cart_Id,
                        ProductDetail_Id = item.ProductDetail_Id,
                        Product_Id = item.ProductDetail.Product_Id,
                        Product_Name = item.ProductDetail.Product.Product_Name,
                        ImageUrl = item.ProductDetail.Product.ImageUrl,
                        Size_Id = item.ProductDetail.Size_Id,
                        Size_Name = item.ProductDetail.Size?.Size_Name,
                        Variants_Id = item.ProductDetail.Variants_Id,
                        Variants_Name = item.ProductDetail.Variant?.Variants_Name,
                        Quantity = item.Quantity,
                        StockAvailable = stockAvailable,
                        IsAvailable = isAvailable,
                        AvailabilityMessage = availabilityMessage,
                        UnitPrice = currentBestUnitPrice,
                        TotalPrice = newTotalPrice
                    });
                }
            }

            if (isPriceChanged)
            {
                await _context.SaveChangesAsync();
            }

            return responseList.OrderByDescending(c => c.Cart_Id);
        }

        public async Task<(bool Success, string Message)> AddToCartAsync(Guid userId, CartItemRequestDto dto)
        {
            var productDetail = await _context.ProductDetails
                .Include(pd => pd.Product)
                .FirstOrDefaultAsync(pd => pd.Product_Id == dto.Product_Id && pd.Size_Id == dto.Size_Id && pd.Variants_Id == dto.Variants_Id);

            if (productDetail == null) return (false, "Sản phẩm với kích cỡ và màu sắc này không tồn tại.");
            if (productDetail.Quantity <= 0) return (false, "Sản phẩm này hiện đã hết hàng.");
            if (dto.Quantity > productDetail.Quantity) return (false, $"Chỉ còn {productDetail.Quantity} sản phẩm trong kho.");

            decimal unitPriceBest = _priceService.CalculateBestPrice(productDetail.Product_Id);

            var existingItem = await _context.CartItems
                .FirstOrDefaultAsync(c => c.ProductDetail_Id == productDetail.ProductDetail_Id && c.User_Id == userId);

            if (existingItem != null)
            {
                if (existingItem.Quantity + dto.Quantity > productDetail.Quantity)
                    return (false, "Số lượng trong giỏ cộng thêm vượt quá tồn kho hiện tại.");

                existingItem.Quantity += dto.Quantity;
                existingItem.Price = unitPriceBest * existingItem.Quantity;
                _context.CartItems.Update(existingItem);
            }
            else
            {
                _context.CartItems.Add(new CartItem
                {
                    ProductDetail_Id = productDetail.ProductDetail_Id,
                    Quantity = dto.Quantity,
                    Price = unitPriceBest * dto.Quantity,
                    User_Id = userId,
                    DateCreated = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
            return (true, $"Đã thêm {productDetail.Product?.Product_Name} vào giỏ hàng!");
        }

        public async Task<(bool Success, string Message)> UpdateCartItemAsync(Guid userId, CartItemUpdateDto dto)
        {
            var item = await _context.CartItems
                .Include(c => c.ProductDetail)
                .FirstOrDefaultAsync(c => c.Cart_Id == dto.Cart_Id && c.User_Id == userId);

            if (item == null) return (false, "Không tìm thấy sản phẩm trong giỏ hàng.");

            var productId = item.ProductDetail!.Product_Id;

            // Tìm chi tiết sản phẩm mới (Trường hợp khách đổi Size/Màu)
            var newDetail = await _context.ProductDetails
                .FirstOrDefaultAsync(pd => pd.Product_Id == productId && pd.Size_Id == dto.Size_Id && pd.Variants_Id == dto.Variants_Id);

            if (newDetail == null) return (false, "Mẫu mã này hiện không tồn tại.");
            if (newDetail.Quantity <= 0) return (false, "Mẫu mã này hiện đã hết hàng.");
            if (dto.Quantity > newDetail.Quantity) return (false, "Số lượng vượt quá tồn kho hiện tại.");

            decimal unitPriceBest = _priceService.CalculateBestPrice(productId);

            item.ProductDetail_Id = newDetail.ProductDetail_Id;
            item.Quantity = dto.Quantity;
            item.Price = unitPriceBest * dto.Quantity;

            _context.CartItems.Update(item);
            await _context.SaveChangesAsync();

            return (true, "Cập nhật giỏ hàng thành công.");
        }

        public async Task<(bool Success, string Message)> RemoveFromCartAsync(Guid userId, int cartId)
        {
            var item = await _context.CartItems.FirstOrDefaultAsync(c => c.Cart_Id == cartId && c.User_Id == userId);
            if (item == null) return (false, "Không tìm thấy sản phẩm trong giỏ hàng.");

            _context.CartItems.Remove(item);
            await _context.SaveChangesAsync();
            return (true, "Đã xóa sản phẩm khỏi giỏ hàng.");
        }

        // Chức năng Sync để dùng khi khách đang là Khách Vãng Lai (lưu giỏ ở LocalStorage) -> Đăng nhập
        public async Task<(bool Success, string Message)> SyncLocalCartAsync(Guid userId, List<CartItemRequestDto> localCartItems)
        {
            foreach (var item in localCartItems)
            {
                await AddToCartAsync(userId, item); // Tái sử dụng hàm AddToCart
            }
            return (true, "Đồng bộ giỏ hàng thành công.");
        }
    }
}
