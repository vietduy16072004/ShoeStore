using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.Interfaces;
using BEShoe.Models;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.Services
{
    public class VoucherService : IVoucherService
    {
        private readonly ApplicationDbContext _context;
        private readonly PriceService _priceService;
        private readonly IEmailService _emailService;
        private readonly ILogger<VoucherService> _logger;

        public VoucherService(
            ApplicationDbContext context,
            PriceService priceService,
            IEmailService emailService,
            ILogger<VoucherService> logger)
        {
            _context = context;
            _priceService = priceService;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<IEnumerable<VoucherResponseDto>> GetAllAsync()
        {
            var vouchers = await _context.Vouchers
                .AsNoTracking()
                .Include(voucher => voucher.VoucherUsages)
                .Include(voucher => voucher.UserVouchers)
                .OrderByDescending(voucher => voucher.CreatedAt)
                .ToListAsync();

            return vouchers.Select(MapVoucher);
        }

        public async Task<IEnumerable<VoucherResponseDto>> GetPublicAsync(bool homeOnly = false)
        {
            var now = DateTime.Now;
            var query = _context.Vouchers
                .AsNoTracking()
                .Include(voucher => voucher.VoucherUsages)
                .Include(voucher => voucher.UserVouchers)
                .Where(voucher =>
                    voucher.IsActive &&
                    voucher.DistributionType == VoucherDistributionType.Public &&
                    voucher.StartDate <= now &&
                    voucher.EndDate >= now);

            if (homeOnly)
            {
                query = query.Where(voucher => voucher.ShowOnHome);
            }

            var vouchers = await query.OrderBy(voucher => voucher.EndDate).ToListAsync();
            return vouchers.Where(HasRemainingUsage).Select(MapVoucher);
        }

        public async Task<IEnumerable<VoucherResponseDto>> GetAvailableAsync(Guid? userId)
        {
            var now = DateTime.Now;
            var vouchers = await _context.Vouchers
                .AsNoTracking()
                .Include(voucher => voucher.VoucherUsages)
                .Include(voucher => voucher.UserVouchers)
                .Where(voucher => voucher.IsActive && voucher.StartDate <= now && voucher.EndDate >= now)
                .OrderBy(voucher => voucher.EndDate)
                .ToListAsync();

            return vouchers
                .Where(voucher => IsVisibleToUser(voucher, userId))
                .Where(HasRemainingUsage)
                .Where(voucher => !userId.HasValue || !HasReachedUserLimit(voucher, userId.Value))
                .Select(MapVoucher);
        }

        public async Task<(bool Success, string Message, VoucherDetailResponseDto? Data)> GetByIdAsync(int id)
        {
            var voucher = await _context.Vouchers
                .AsNoTracking()
                .Include(item => item.UserVouchers)
                .Include(item => item.VoucherUsages)
                    .ThenInclude(usage => usage.User)
                .FirstOrDefaultAsync(item => item.Voucher_Id == id);

            if (voucher == null) return (false, "Không tìm thấy voucher.", null);

            var summary = MapVoucher(voucher);
            var detail = new VoucherDetailResponseDto
            {
                Voucher_Id = summary.Voucher_Id,
                Code = summary.Code,
                Name = summary.Name,
                Description = summary.Description,
                DiscountType = summary.DiscountType,
                DiscountValue = summary.DiscountValue,
                MaxDiscountAmount = summary.MaxDiscountAmount,
                MinOrderValue = summary.MinOrderValue,
                StartDate = summary.StartDate,
                EndDate = summary.EndDate,
                UsageLimit = summary.UsageLimit,
                UsageLimitPerUser = summary.UsageLimitPerUser,
                DistributionType = summary.DistributionType,
                ShowOnHome = summary.ShowOnHome,
                AllowGuest = summary.AllowGuest,
                IsActive = summary.IsActive,
                UsedCount = summary.UsedCount,
                AssignedCount = summary.AssignedCount,
                DiscountDisplay = summary.DiscountDisplay,
                StatusLabel = summary.StatusLabel,
                Usages = voucher.VoucherUsages
                    .OrderByDescending(usage => usage.UsedAt)
                    .Select(usage => new VoucherUsageResponseDto
                    {
                        Order_Id = usage.Order_Id,
                        User_Id = usage.User_Id,
                        CustomerName = usage.User?.Fullname ?? "Khách vãng lai",
                        Email = usage.User?.Email ?? string.Empty,
                        DiscountAmount = usage.DiscountAmount,
                        UsedAt = usage.UsedAt,
                        IsReversed = usage.IsReversed
                    })
                    .ToList()
            };

            return (true, "Thành công.", detail);
        }

        public async Task<(bool Success, string Message)> CreateAsync(VoucherRequestDto dto)
        {
            var validation = ValidateRequest(dto);
            if (!validation.Success) return validation;

            var code = NormalizeCode(dto.Code);
            if (await _context.Vouchers.AnyAsync(voucher => voucher.Code == code))
                return (false, "Mã voucher đã tồn tại.");

            var voucher = new Voucher
            {
                Code = code,
                Name = dto.Name.Trim(),
                Description = dto.Description?.Trim(),
                DiscountType = dto.DiscountType,
                DiscountValue = dto.DiscountValue,
                MaxDiscountAmount = NormalizeMaximumDiscount(dto),
                MinOrderValue = dto.MinOrderValue,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                UsageLimit = dto.UsageLimit,
                UsageLimitPerUser = dto.UsageLimitPerUser,
                DistributionType = dto.DistributionType,
                ShowOnHome = dto.DistributionType == VoucherDistributionType.Public && dto.ShowOnHome,
                AllowGuest = dto.DistributionType == VoucherDistributionType.Public && dto.AllowGuest,
                IsActive = dto.IsActive,
                CreatedAt = DateTime.Now
            };

            _context.Vouchers.Add(voucher);
            await _context.SaveChangesAsync();
            return (true, "Tạo voucher thành công.");
        }

        public async Task<(bool Success, string Message)> UpdateAsync(int id, VoucherRequestDto dto)
        {
            var validation = ValidateRequest(dto);
            if (!validation.Success) return validation;

            var voucher = await _context.Vouchers.FindAsync(id);
            if (voucher == null) return (false, "Không tìm thấy voucher.");

            var code = NormalizeCode(dto.Code);
            if (await _context.Vouchers.AnyAsync(item => item.Code == code && item.Voucher_Id != id))
                return (false, "Mã voucher đã tồn tại.");

            voucher.Code = code;
            voucher.Name = dto.Name.Trim();
            voucher.Description = dto.Description?.Trim();
            voucher.DiscountType = dto.DiscountType;
            voucher.DiscountValue = dto.DiscountValue;
            voucher.MaxDiscountAmount = NormalizeMaximumDiscount(dto);
            voucher.MinOrderValue = dto.MinOrderValue;
            voucher.StartDate = dto.StartDate;
            voucher.EndDate = dto.EndDate;
            voucher.UsageLimit = dto.UsageLimit;
            voucher.UsageLimitPerUser = dto.UsageLimitPerUser;
            voucher.DistributionType = dto.DistributionType;
            voucher.ShowOnHome = dto.DistributionType == VoucherDistributionType.Public && dto.ShowOnHome;
            voucher.AllowGuest = dto.DistributionType == VoucherDistributionType.Public && dto.AllowGuest;
            voucher.IsActive = dto.IsActive;
            voucher.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();
            return (true, "Cập nhật voucher thành công.");
        }

        public async Task<(bool Success, string Message)> DeleteOrDeactivateAsync(int id)
        {
            var voucher = await _context.Vouchers.FindAsync(id);
            if (voucher == null) return (false, "Không tìm thấy voucher.");

            var hasReferences = await _context.UserVouchers.AnyAsync(item => item.Voucher_Id == id) ||
                                await _context.VoucherUsages.AnyAsync(item => item.Voucher_Id == id) ||
                                await _context.Orders.AnyAsync(item => item.Voucher_Id == id);

            if (hasReferences)
            {
                voucher.IsActive = false;
                voucher.ShowOnHome = false;
                voucher.UpdatedAt = DateTime.Now;
                await _context.SaveChangesAsync();
                return (true, "Voucher đã phát sinh dữ liệu nên hệ thống đã chuyển sang trạng thái ngừng hoạt động.");
            }

            _context.Vouchers.Remove(voucher);
            await _context.SaveChangesAsync();
            return (true, "Xóa voucher thành công.");
        }

        public async Task<VoucherDistributionResultDto> DistributeAsync(VoucherDistributionRequestDto dto)
        {
            var voucherIds = dto.VoucherIds.Distinct().ToList();
            var userIds = dto.UserIds.Distinct().ToList();
            var vouchers = await _context.Vouchers
                .Where(voucher => voucherIds.Contains(voucher.Voucher_Id) && voucher.IsActive)
                .ToListAsync();
            var users = await _context.Users
                .Where(user => userIds.Contains(user.User_Id) && user.IsActive && user.Email != string.Empty)
                .ToListAsync();

            if (vouchers.Count == 0 || users.Count == 0)
            {
                return new VoucherDistributionResultDto
                {
                    Message = "Không có voucher hoặc người dùng hợp lệ để phân phối."
                };
            }

            var existingPairs = await _context.UserVouchers
                .Where(item => voucherIds.Contains(item.Voucher_Id) && userIds.Contains(item.User_Id))
                .Select(item => new { item.Voucher_Id, item.User_Id })
                .ToListAsync();
            var existing = existingPairs
                .Select(item => $"{item.Voucher_Id}:{item.User_Id}")
                .ToHashSet();

            var assignments = new List<UserVoucher>();
            var result = new VoucherDistributionResultDto();
            foreach (var user in users)
            {
                foreach (var voucher in vouchers)
                {
                    var key = $"{voucher.Voucher_Id}:{user.User_Id}";
                    if (existing.Contains(key))
                    {
                        result.DuplicateCount++;
                        continue;
                    }

                    assignments.Add(new UserVoucher
                    {
                        Voucher_Id = voucher.Voucher_Id,
                        User_Id = user.User_Id,
                        AssignedAt = DateTime.Now,
                        IsActive = true
                    });
                }
            }

            if (assignments.Count > 0)
            {
                _context.UserVouchers.AddRange(assignments);
                await _context.SaveChangesAsync();
            }

            result.AssignedCount = assignments.Count;
            if (dto.SendEmail && assignments.Count > 0)
            {
                foreach (var user in users)
                {
                    var assignedVoucherIds = assignments
                        .Where(item => item.User_Id == user.User_Id)
                        .Select(item => item.Voucher_Id)
                        .ToHashSet();
                    var assignedVouchers = vouchers.Where(item => assignedVoucherIds.Contains(item.Voucher_Id)).ToList();
                    if (assignedVouchers.Count == 0) continue;

                    try
                    {
                        await _emailService.SendVoucherAssignmentAsync(new VoucherAssignmentEmailDto
                        {
                            RecipientEmail = user.Email,
                            RecipientName = user.Fullname,
                            Vouchers = assignedVouchers.Select(ToEmailItem).ToList()
                        });

                        var sentAt = DateTime.Now;
                        foreach (var assignment in assignments.Where(item => item.User_Id == user.User_Id))
                        {
                            assignment.EmailSentAt = sentAt;
                        }
                        await _context.SaveChangesAsync();
                        result.EmailSuccessCount++;
                    }
                    catch (Exception ex)
                    {
                        result.EmailFailureCount++;
                        _logger.LogError(ex, "Không thể gửi voucher cho người dùng {UserId}", user.User_Id);
                    }
                }
            }

            result.Message = result.AssignedCount > 0
                ? $"Đã cấp {result.AssignedCount} voucher cho người dùng."
                : "Các voucher đã được cấp cho những người dùng đã chọn trước đó.";
            return result;
        }

        public async Task<VoucherValidationResponseDto> ValidateAsync(Guid? userId, VoucherValidationRequestDto dto)
        {
            decimal subtotal;
            if (dto.ProductDetailId.HasValue)
            {
                var quantity = dto.Quantity ?? 1;
                var detail = await _context.ProductDetails
                    .AsNoTracking()
                    .FirstOrDefaultAsync(item => item.ProductDetail_Id == dto.ProductDetailId.Value);
                if (detail == null || detail.Quantity < quantity)
                {
                    return Invalid("Sản phẩm mua ngay không còn đủ tồn kho.");
                }

                subtotal = _priceService.CalculateBestPrice(detail.Product_Id) * quantity;
            }
            else
            {
                if (!userId.HasValue) return Invalid("Vui lòng đăng nhập để áp dụng voucher cho giỏ hàng.");
                var cartItems = await _context.CartItems
                    .AsNoTracking()
                    .Include(item => item.ProductDetail)
                    .Where(item => item.User_Id == userId.Value)
                    .ToListAsync();
                subtotal = cartItems
                    .Where(item => item.Quantity > 0 && item.ProductDetail != null && item.Quantity <= item.ProductDetail.Quantity)
                    .Sum(item => item.Price);
            }

            if (subtotal <= 0) return Invalid("Không có sản phẩm hợp lệ để áp dụng voucher.");
            var application = await ValidateForOrderAsync(userId, dto.Code, subtotal);
            return new VoucherValidationResponseDto
            {
                IsValid = application.Success,
                Message = application.Message,
                VoucherId = application.VoucherId,
                Code = application.Code,
                Subtotal = subtotal,
                DiscountAmount = application.DiscountAmount,
                TotalAfterDiscount = Math.Max(0, subtotal - application.DiscountAmount)
            };
        }

        public async Task<VoucherApplicationResult> ValidateForOrderAsync(Guid? userId, string code, decimal subtotal)
        {
            var normalizedCode = NormalizeCode(code);
            var voucher = await _context.Vouchers
                .Include(item => item.UserVouchers)
                .Include(item => item.VoucherUsages)
                .FirstOrDefaultAsync(item => item.Code == normalizedCode);

            if (voucher == null) return Failed("Mã voucher không tồn tại.");
            var now = DateTime.Now;
            if (!voucher.IsActive) return Failed("Voucher đã ngừng hoạt động.");
            if (voucher.StartDate > now) return Failed("Voucher chưa đến thời gian sử dụng.");
            if (voucher.EndDate < now) return Failed("Voucher đã hết hạn.");
            if (subtotal < voucher.MinOrderValue)
                return Failed($"Đơn hàng phải đạt tối thiểu {voucher.MinOrderValue:N0}đ để sử dụng voucher.");
            if (!IsVisibleToUser(voucher, userId))
                return Failed(userId.HasValue ? "Tài khoản chưa được cấp voucher này." : "Voucher này yêu cầu đăng nhập.");

            var usedCount = voucher.VoucherUsages.Count(usage => !usage.IsReversed);
            var reservedCount = await _context.VnpayCheckoutSessions.CountAsync(session =>
                session.Voucher_Id == voucher.Voucher_Id &&
                !session.IsCompleted &&
                session.ExpiresAt > DateTime.UtcNow);
            if (voucher.UsageLimit.HasValue && usedCount + reservedCount >= voucher.UsageLimit.Value)
                return Failed("Voucher đã hết lượt sử dụng.");

            if (userId.HasValue && voucher.UsageLimitPerUser.HasValue)
            {
                var userUsedCount = voucher.VoucherUsages.Count(usage => usage.User_Id == userId && !usage.IsReversed);
                var userReservedCount = await _context.VnpayCheckoutSessions.CountAsync(session =>
                    session.Voucher_Id == voucher.Voucher_Id &&
                    session.User_Id == userId &&
                    !session.IsCompleted &&
                    session.ExpiresAt > DateTime.UtcNow);
                if (userUsedCount + userReservedCount >= voucher.UsageLimitPerUser.Value)
                    return Failed("Bạn đã sử dụng hết số lượt cho voucher này.");
            }

            var discount = voucher.DiscountType == VoucherDiscountType.Percentage
                ? subtotal * voucher.DiscountValue / 100m
                : voucher.DiscountValue;
            if (voucher.DiscountType == VoucherDiscountType.Percentage && voucher.MaxDiscountAmount > 0)
            {
                discount = Math.Min(discount, voucher.MaxDiscountAmount.Value);
            }
            discount = Math.Min(subtotal, Math.Max(0, discount));

            return new VoucherApplicationResult
            {
                Success = true,
                Message = $"Áp dụng voucher {voucher.Code} thành công.",
                VoucherId = voucher.Voucher_Id,
                Code = voucher.Code,
                DiscountAmount = discount
            };
        }

        private static (bool Success, string Message) ValidateRequest(VoucherRequestDto dto)
        {
            if (dto.EndDate <= dto.StartDate) return (false, "Ngày kết thúc phải sau ngày bắt đầu.");
            if (dto.DiscountType == VoucherDiscountType.Percentage && dto.DiscountValue > 100)
                return (false, "Voucher phần trăm không được giảm quá 100%.");
            if (dto.DistributionType == VoucherDistributionType.Assigned && dto.AllowGuest)
                return (false, "Voucher cấp riêng không thể áp dụng cho khách vãng lai.");
            if (dto.AllowGuest && dto.UsageLimitPerUser.HasValue)
                return (false, "Không thể giới hạn lượt theo tài khoản khi voucher cho phép khách vãng lai sử dụng.");
            return (true, string.Empty);
        }

        private static decimal? NormalizeMaximumDiscount(VoucherRequestDto dto) =>
            dto.DiscountType == VoucherDiscountType.Percentage && dto.MaxDiscountAmount > 0
                ? dto.MaxDiscountAmount
                : null;

        private static bool IsVisibleToUser(Voucher voucher, Guid? userId)
        {
            if (voucher.DistributionType == VoucherDistributionType.Public)
                return userId.HasValue || voucher.AllowGuest;
            return userId.HasValue && voucher.UserVouchers.Any(item => item.User_Id == userId && item.IsActive);
        }

        private static bool HasRemainingUsage(Voucher voucher) =>
            !voucher.UsageLimit.HasValue ||
            voucher.VoucherUsages.Count(usage => !usage.IsReversed) < voucher.UsageLimit.Value;

        private static bool HasReachedUserLimit(Voucher voucher, Guid userId) =>
            voucher.UsageLimitPerUser.HasValue &&
            voucher.VoucherUsages.Count(usage => usage.User_Id == userId && !usage.IsReversed) >= voucher.UsageLimitPerUser.Value;

        private static VoucherResponseDto MapVoucher(Voucher voucher)
        {
            var now = DateTime.Now;
            var usedCount = voucher.VoucherUsages.Count(usage => !usage.IsReversed);
            var status = !voucher.IsActive
                ? "Đã tắt"
                : voucher.StartDate > now
                    ? "Sắp diễn ra"
                    : voucher.EndDate < now
                        ? "Đã hết hạn"
                        : voucher.UsageLimit.HasValue && usedCount >= voucher.UsageLimit.Value
                            ? "Hết lượt"
                            : "Đang hoạt động";

            return new VoucherResponseDto
            {
                Voucher_Id = voucher.Voucher_Id,
                Code = voucher.Code,
                Name = voucher.Name,
                Description = voucher.Description,
                DiscountType = (int)voucher.DiscountType,
                DiscountValue = voucher.DiscountValue,
                MaxDiscountAmount = voucher.MaxDiscountAmount,
                MinOrderValue = voucher.MinOrderValue,
                StartDate = voucher.StartDate,
                EndDate = voucher.EndDate,
                UsageLimit = voucher.UsageLimit,
                UsageLimitPerUser = voucher.UsageLimitPerUser,
                DistributionType = (int)voucher.DistributionType,
                ShowOnHome = voucher.ShowOnHome,
                AllowGuest = voucher.AllowGuest,
                IsActive = voucher.IsActive,
                UsedCount = usedCount,
                AssignedCount = voucher.UserVouchers.Count(item => item.IsActive),
                DiscountDisplay = voucher.DiscountType == VoucherDiscountType.Percentage
                    ? $"{voucher.DiscountValue:0.##}%"
                    : $"{voucher.DiscountValue:N0}đ",
                StatusLabel = status
            };
        }

        private static VoucherAssignmentItemDto ToEmailItem(Voucher voucher) => new()
        {
            Code = voucher.Code,
            Name = voucher.Name,
            DiscountDisplay = voucher.DiscountType == VoucherDiscountType.Percentage
                ? $"{voucher.DiscountValue:0.##}%"
                : $"{voucher.DiscountValue:N0}đ",
            MinOrderValue = voucher.MinOrderValue,
            MaxDiscountAmount = voucher.MaxDiscountAmount,
            EndDate = voucher.EndDate
        };

        private static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();

        private static VoucherApplicationResult Failed(string message) => new()
        {
            Success = false,
            Message = message
        };

        private static VoucherValidationResponseDto Invalid(string message) => new()
        {
            IsValid = false,
            Message = message
        };
    }
}
