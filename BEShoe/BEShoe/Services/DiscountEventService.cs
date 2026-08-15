using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Interfaces;
using BEShoe.Models;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.Services
{
    public class DiscountEventService : IDiscountEventService
    {
        private readonly ApplicationDbContext _context;
        private readonly PriceService _priceService; // Kết nối với PriceService

        public DiscountEventService(ApplicationDbContext context, PriceService priceService)
        {
            _context = context;
            _priceService = priceService;
        }

        public async Task<IEnumerable<DiscountEventResponseDto>> GetAllAsync()
        {
            var today = DateTime.Now;
            var events = await _context.DiscountEvents
                .Include(e => e.EventDetails)
                .OrderByDescending(e => e.StartDate)
                .Select(e => new DiscountEventResponseDto
                {
                    Event_Id = e.Event_Id,
                    EventName = e.EventName,
                    Description = e.Description,
                    DiscountDisplay = e.DiscountType == 1 ? $"{e.DiscountValue}%" : $"{e.DiscountValue:N0}đ",
                    StartDate = e.StartDate,
                    EndDate = e.EndDate,
                    IsActive = e.IsActive,
                    ProductCount = e.EventDetails.Count(),
                    StatusLabel = (e.IsActive && e.StartDate <= today && e.EndDate >= today)
                                   ? "Đang diễn ra"
                                   : (!e.IsActive ? "Đã tắt" : (e.EndDate < today ? "Đã kết thúc" : "Sắp diễn ra"))
                })
                .ToListAsync();

            return events;
        }

        public async Task<(bool Success, string Message, DiscountEventDetailResponseDto? Data)> GetByIdAsync(int id)
        {
            var discountEvent = await _context.DiscountEvents
                .Include(e => e.EventDetails)
                    .ThenInclude(ed => ed.Product)
                        .ThenInclude(p => p.Category)
                .FirstOrDefaultAsync(m => m.Event_Id == id);

            if (discountEvent == null) return (false, "Không tìm thấy chương trình khuyến mãi", null);

            var today = DateTime.Now;
            var vm = new DiscountEventDetailResponseDto
            {
                Event_Id = discountEvent.Event_Id,
                EventName = discountEvent.EventName,
                Description = discountEvent.Description,
                DiscountDisplay = discountEvent.DiscountType == 1 ? $"{discountEvent.DiscountValue}%" : $"{discountEvent.DiscountValue:N0}đ",
                StartDate = discountEvent.StartDate,
                EndDate = discountEvent.EndDate,
                IsActive = discountEvent.IsActive,
                ProductCount = discountEvent.EventDetails.Count,
                StatusLabel = (discountEvent.IsActive && discountEvent.StartDate <= today && discountEvent.EndDate >= today)
                               ? "Đang diễn ra"
                               : (!discountEvent.IsActive ? "Đã tắt" : (discountEvent.EndDate < today ? "Đã kết thúc" : "Sắp diễn ra")),

                // Map danh sách sản phẩm và dùng PriceService để lấy giá cuối
                Products = discountEvent.EventDetails.Select(ed => new ProductInEventDto
                {
                    Product_Id = ed.Product.Product_Id,
                    Product_Name = ed.Product.Product_Name,
                    OriginalPrice = ed.Product.Price,
                    FinalPrice = _priceService.CalculateBestPrice(ed.Product.Product_Id), // Áp dụng PriceService
                    ImageUrl = ed.Product.ImageUrl,
                    Category_Name = ed.Product.Category?.Category_Name
                }).ToList()
            };

            return (true, "Thành công", vm);
        }

        public async Task<(bool Success, string Message)> CreateAsync(DiscountEventRequestDto dto)
        {
            // Logic Nghiệp vụ: Validation
            if (dto.DiscountType == 1 && dto.DiscountValue > 100)
                return (false, "Loại giảm giá là Phần trăm (%) thì giá trị tối đa là 100.");

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var discountEvent = new DiscountEvent
                {
                    EventName = dto.EventName,
                    Description = dto.Description,
                    DiscountValue = dto.DiscountValue,
                    DiscountType = dto.DiscountType,
                    StartDate = dto.StartDate,
                    EndDate = dto.EndDate,
                    IsActive = dto.IsActive
                };

                _context.DiscountEvents.Add(discountEvent);
                await _context.SaveChangesAsync();

                if (dto.SelectedProductIds != null && dto.SelectedProductIds.Any())
                {
                    var details = dto.SelectedProductIds.Select(prodId => new EventDetail
                    {
                        Event_Id = discountEvent.Event_Id, // Đã chỉnh theo thuộc tính trong file EventDetail.cs của bạn
                        Product_ID = prodId,         // Đã chỉnh theo thuộc tính trong file EventDetail.cs của bạn
                        Status = true
                    }).ToList();

                    _context.EventDetails.AddRange(details);
                    await _context.SaveChangesAsync();
                }

                await transaction.CommitAsync();
                return (true, "Tạo chương trình giảm giá thành công!");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return (false, $"Lỗi hệ thống: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> UpdateAsync(int id, DiscountEventRequestDto dto)
        {
            if (dto.DiscountType == 1 && dto.DiscountValue > 100)
                return (false, "Loại giảm giá là Phần trăm (%) thì giá trị tối đa là 100.");

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var discountEvent = await _context.DiscountEvents.FindAsync(id);
                if (discountEvent == null) return (false, "Không tìm thấy chương trình.");

                discountEvent.EventName = dto.EventName; discountEvent.Description = dto.Description;
                discountEvent.DiscountValue = dto.DiscountValue; discountEvent.DiscountType = dto.DiscountType;
                discountEvent.StartDate = dto.StartDate; discountEvent.EndDate = dto.EndDate;
                discountEvent.IsActive = dto.IsActive;
                _context.DiscountEvents.Update(discountEvent);

                // Xóa các sản phẩm cũ trong EventDetail
                var oldDetails = _context.EventDetails.Where(ed => ed.Event_Id == id);
                _context.EventDetails.RemoveRange(oldDetails);

                // Thêm các sản phẩm mới
                if (dto.SelectedProductIds != null && dto.SelectedProductIds.Any())
                {
                    var newDetails = dto.SelectedProductIds.Select(prodId => new EventDetail
                    {
                        Event_Id = id,
                        Product_ID = prodId,
                        Status = true
                    }).ToList();
                    _context.EventDetails.AddRange(newDetails);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return (true, "Cập nhật chương trình sự kiện thành công!");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return (false, $"Lỗi hệ thống: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            var discountEvent = await _context.DiscountEvents.FindAsync(id);
            if (discountEvent == null) return (false, "Không tìm thấy chương trình.");

            // Cascade delete đã cấu hình trong DbContext (hoặc tự động xóa do FK)
            _context.DiscountEvents.Remove(discountEvent);
            await _context.SaveChangesAsync();

            return (true, "Xóa sự kiện giảm giá thành công!");
        }
    }
}
