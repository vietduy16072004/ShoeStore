using BEShoe.Enums;
using System.ComponentModel.DataAnnotations;

namespace BEShoe.DTO
{
    public class VoucherRequestDto
    {
        [Required(ErrorMessage = "Vui lòng nhập mã voucher")]
        [StringLength(50, ErrorMessage = "Mã voucher không được vượt quá 50 ký tự")]
        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập tên voucher")]
        [StringLength(200, ErrorMessage = "Tên voucher không được vượt quá 200 ký tự")]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Mô tả không được vượt quá 1000 ký tự")]
        public string? Description { get; set; }

        [EnumDataType(typeof(VoucherDiscountType), ErrorMessage = "Loại giảm giá không hợp lệ")]
        public VoucherDiscountType DiscountType { get; set; } = VoucherDiscountType.Percentage;

        [Range(typeof(decimal), "0.01", "999999999999", ErrorMessage = "Giá trị giảm phải lớn hơn 0")]
        public decimal DiscountValue { get; set; }

        [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "Mức giảm tối đa không được âm")]
        public decimal? MaxDiscountAmount { get; set; }

        [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "Giá trị đơn tối thiểu không được âm")]
        public decimal MinOrderValue { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ngày bắt đầu")]
        public DateTime StartDate { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ngày kết thúc")]
        public DateTime EndDate { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Giới hạn sử dụng phải lớn hơn 0")]
        public int? UsageLimit { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Giới hạn mỗi người phải lớn hơn 0")]
        public int? UsageLimitPerUser { get; set; }

        [EnumDataType(typeof(VoucherDistributionType), ErrorMessage = "Loại phân phối không hợp lệ")]
        public VoucherDistributionType DistributionType { get; set; } = VoucherDistributionType.Public;
        public bool ShowOnHome { get; set; }
        public bool AllowGuest { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class VoucherResponseDto
    {
        public int Voucher_Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DiscountType { get; set; }
        public decimal DiscountValue { get; set; }
        public decimal? MaxDiscountAmount { get; set; }
        public decimal MinOrderValue { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int? UsageLimit { get; set; }
        public int? UsageLimitPerUser { get; set; }
        public int DistributionType { get; set; }
        public bool ShowOnHome { get; set; }
        public bool AllowGuest { get; set; }
        public bool IsActive { get; set; }
        public int UsedCount { get; set; }
        public int AssignedCount { get; set; }
        public string DiscountDisplay { get; set; } = string.Empty;
        public string StatusLabel { get; set; } = string.Empty;
    }

    public class VoucherDetailResponseDto : VoucherResponseDto
    {
        public List<VoucherUsageResponseDto> Usages { get; set; } = new();
    }

    public class VoucherUsageResponseDto
    {
        public long Order_Id { get; set; }
        public Guid? User_Id { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public decimal DiscountAmount { get; set; }
        public DateTime UsedAt { get; set; }
        public bool IsReversed { get; set; }
    }

    public class VoucherDistributionRequestDto
    {
        [MinLength(1, ErrorMessage = "Vui lòng chọn ít nhất một voucher")]
        public List<int> VoucherIds { get; set; } = new();

        [MinLength(1, ErrorMessage = "Vui lòng chọn ít nhất một người dùng")]
        public List<Guid> UserIds { get; set; } = new();

        public bool SendEmail { get; set; } = true;
    }

    public class VoucherDistributionResultDto
    {
        public int AssignedCount { get; set; }
        public int DuplicateCount { get; set; }
        public int EmailSuccessCount { get; set; }
        public int EmailFailureCount { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class VoucherValidationRequestDto
    {
        [Required(ErrorMessage = "Vui lòng nhập mã voucher")]
        public string Code { get; set; } = string.Empty;
        public int? ProductDetailId { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "Số lượng phải lớn hơn 0")]
        public int? Quantity { get; set; }
    }

    public class VoucherValidationResponseDto
    {
        public bool IsValid { get; set; }
        public string Message { get; set; } = string.Empty;
        public int? VoucherId { get; set; }
        public string? Code { get; set; }
        public decimal Subtotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TotalAfterDiscount { get; set; }
    }

    public class VoucherApplicationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int? VoucherId { get; set; }
        public string? Code { get; set; }
        public decimal DiscountAmount { get; set; }
    }
}
