using BEShoe.Enums;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace BEShoe.DTO
{
    public class WarrantyPolicyResponseDto
    {
        public int WarrantyMonths { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class UpdateWarrantyPolicyDto
    {
        [Range(1, 12, ErrorMessage = "Thời hạn bảo hành phải từ 1 đến 12 tháng")]
        public int WarrantyMonths { get; set; }
    }

    public class CreateWarrantyRequestDto
    {
        [Range(1, long.MaxValue, ErrorMessage = "Đơn hàng không hợp lệ")]
        public long Order_Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập lỗi cần bảo hành")]
        [StringLength(500, ErrorMessage = "Lý do không được vượt quá 500 ký tự")]
        public string Reason { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Ghi chú không được vượt quá 1000 ký tự")]
        public string? CustomerNote { get; set; }

        [MinLength(1, ErrorMessage = "Vui lòng chọn ít nhất một sản phẩm")]
        public List<CreateWarrantyRequestItemDto> Items { get; set; } = new();

        public List<IFormFile>? EvidenceImages { get; set; }
    }

    public class CreateWarrantyRequestItemDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Chi tiết đơn hàng không hợp lệ")]
        public int OrderDetail_Id { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Số lượng bảo hành phải lớn hơn 0")]
        public int Quantity { get; set; }
    }

    public class WarrantyEligibilityResponseDto
    {
        public long Order_Id { get; set; }
        public string OrderStatus { get; set; } = string.Empty;
        public DateTime? DeliveredAt { get; set; }
        public bool CanCreateRequest { get; set; }
        public string? GeneralReason { get; set; }
        public List<WarrantyEligibilityItemDto> Items { get; set; } = new();
    }

    public class WarrantyEligibilityItemDto
    {
        public int OrderDetail_Id { get; set; }
        public int ProductDetail_Id { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public string? SizeName { get; set; }
        public string? VariantName { get; set; }
        public int PurchasedQuantity { get; set; }
        public int UnavailableQuantity { get; set; }
        public int EligibleQuantity { get; set; }
        public bool IsEligible { get; set; }
        public string? IneligibleReason { get; set; }
        public DateTime? WarrantyDeadline { get; set; }
    }

    public class WarrantyRequestListResponseDto
    {
        public long WarrantyRequest_Id { get; set; }
        public long Order_Id { get; set; }
        public Guid User_Id { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public DateTime RequestedAt { get; set; }
        public int ItemCount { get; set; }
    }

    public class WarrantyRequestDetailResponseDto : WarrantyRequestListResponseDto
    {
        public string? CustomerNote { get; set; }
        public string? AdminNote { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public DateTime? ReceivedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public List<string> ImageUrls { get; set; } = new();
        public List<WarrantyRequestItemResponseDto> Items { get; set; } = new();
    }

    public class WarrantyRequestItemResponseDto
    {
        public long WarrantyRequestItem_Id { get; set; }
        public int OrderDetail_Id { get; set; }
        public int ProductDetail_Id { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public string? SizeName { get; set; }
        public string? VariantName { get; set; }
        public int PurchasedQuantity { get; set; }
        public int RequestedQuantity { get; set; }
        public int ApprovedQuantity { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Resolution { get; set; } = string.Empty;
        public string? AdminNote { get; set; }
        public int? ReplacementProductDetail_Id { get; set; }
        public int ReplacementQuantity { get; set; }
    }

    public class ReviewWarrantyRequestDto
    {
        [MinLength(1, ErrorMessage = "Vui lòng đánh giá ít nhất một sản phẩm")]
        public List<ReviewWarrantyRequestItemDto> Items { get; set; } = new();

        [StringLength(1000, ErrorMessage = "Ghi chú không được vượt quá 1000 ký tự")]
        public string? AdminNote { get; set; }
    }

    public class ReviewWarrantyRequestItemDto
    {
        public long WarrantyRequestItem_Id { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Số lượng duyệt không được là số âm")]
        public int ApprovedQuantity { get; set; }

        [StringLength(1000, ErrorMessage = "Ghi chú không được vượt quá 1000 ký tự")]
        public string? AdminNote { get; set; }
    }

    public class UpdateWarrantyStatusDto
    {
        public WarrantyStatus NewStatus { get; set; }

        [StringLength(1000, ErrorMessage = "Ghi chú không được vượt quá 1000 ký tự")]
        public string? AdminNote { get; set; }

        public List<WarrantyResolutionItemDto> Items { get; set; } = new();
    }

    public class WarrantyResolutionItemDto
    {
        public long WarrantyRequestItem_Id { get; set; }
        public WarrantyResolution Resolution { get; set; }
        public int? ReplacementProductDetail_Id { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Số lượng đổi không được là số âm")]
        public int ReplacementQuantity { get; set; }

        [StringLength(1000, ErrorMessage = "Ghi chú không được vượt quá 1000 ký tự")]
        public string? AdminNote { get; set; }
    }
}
