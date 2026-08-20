using BEShoe.Enums;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace BEShoe.DTO
{
    public class ReturnPolicyResponseDto
    {
        public int ReturnWindowDays { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class UpdateReturnPolicyDto
    {
        [Range(1, 365, ErrorMessage = "Thời hạn trả hàng phải từ 1 đến 365 ngày")]
        public int ReturnWindowDays { get; set; }
    }

    public class CreateReturnRequestDto
    {
        [Range(1, long.MaxValue, ErrorMessage = "Đơn hàng không hợp lệ")]
        public long Order_Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập lý do trả hàng")]
        [StringLength(500, ErrorMessage = "Lý do không được vượt quá 500 ký tự")]
        public string Reason { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Ghi chú không được vượt quá 1000 ký tự")]
        public string? CustomerNote { get; set; }

        [MinLength(1, ErrorMessage = "Vui lòng chọn ít nhất một sản phẩm")]
        public List<CreateReturnRequestItemDto> Items { get; set; } = new();

        public List<IFormFile>? EvidenceImages { get; set; }
    }

    public class CreateReturnRequestItemDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Chi tiết đơn hàng không hợp lệ")]
        public int OrderDetail_Id { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Số lượng trả phải lớn hơn 0")]
        public int Quantity { get; set; }
    }

    public class ReturnEligibilityResponseDto
    {
        public long Order_Id { get; set; }
        public string OrderStatus { get; set; } = string.Empty;
        public DateTime? DeliveredAt { get; set; }
        public bool CanCreateRequest { get; set; }
        public string? GeneralReason { get; set; }
        public List<ReturnEligibilityItemDto> Items { get; set; } = new();
    }

    public class ReturnEligibilityItemDto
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
        public DateTime? ReturnDeadline { get; set; }
    }

    public class ReturnRequestListResponseDto
    {
        public long ReturnRequest_Id { get; set; }
        public long Order_Id { get; set; }
        public Guid User_Id { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public DateTime RequestedAt { get; set; }
        public decimal RefundAmount { get; set; }
        public int ItemCount { get; set; }
    }

    public class ReturnRequestDetailResponseDto : ReturnRequestListResponseDto
    {
        public string? CustomerNote { get; set; }
        public string? AdminNote { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public DateTime? ReceivedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string? RefundMethod { get; set; }
        public string? RefundTransactionCode { get; set; }
        public List<string> ImageUrls { get; set; } = new();
        public List<ReturnRequestItemResponseDto> Items { get; set; } = new();
    }

    public class ReturnRequestItemResponseDto
    {
        public long ReturnRequestItem_Id { get; set; }
        public int OrderDetail_Id { get; set; }
        public int ProductDetail_Id { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public string? SizeName { get; set; }
        public string? VariantName { get; set; }
        public int PurchasedQuantity { get; set; }
        public int RequestedQuantity { get; set; }
        public int ApprovedQuantity { get; set; }
        public int RestockQuantity { get; set; }
        public decimal RefundAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Resolution { get; set; } = string.Empty;
        public string? AdminNote { get; set; }
        public int? ReplacementProductDetail_Id { get; set; }
        public int ReplacementQuantity { get; set; }
        public string? ReplacementProductName { get; set; }
        public string? ReplacementImageUrl { get; set; }
        public string? ReplacementSizeName { get; set; }
        public string? ReplacementVariantName { get; set; }
    }

    public class ReviewReturnRequestDto
    {
        [MinLength(1, ErrorMessage = "Vui lòng đánh giá ít nhất một sản phẩm")]
        public List<ReviewReturnRequestItemDto> Items { get; set; } = new();

        [StringLength(1000, ErrorMessage = "Ghi chú không được vượt quá 1000 ký tự")]
        public string? AdminNote { get; set; }
    }

    public class ReviewReturnRequestItemDto
    {
        public long ReturnRequestItem_Id { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Số lượng duyệt không được là số âm")]
        public int ApprovedQuantity { get; set; }

        [StringLength(1000, ErrorMessage = "Ghi chú không được vượt quá 1000 ký tự")]
        public string? AdminNote { get; set; }
    }

    public class UpdateReturnStatusDto
    {
        public ReturnStatus NewStatus { get; set; }

        [StringLength(1000, ErrorMessage = "Ghi chú không được vượt quá 1000 ký tự")]
        public string? AdminNote { get; set; }

        [StringLength(50)]
        public string? RefundMethod { get; set; }

        [StringLength(100)]
        public string? RefundTransactionCode { get; set; }

        public List<ReturnProcessingItemDto> Items { get; set; } = new();
    }

    public class ReturnProcessingItemDto
    {
        public long ReturnRequestItem_Id { get; set; }

        public ReturnResolution Resolution { get; set; }

        public int? ReplacementProductDetail_Id { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Số lượng đổi không được là số âm")]
        public int ReplacementQuantity { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Số lượng nhập lại kho không được là số âm")]
        public int RestockQuantity { get; set; }

        [StringLength(1000, ErrorMessage = "Ghi chú không được vượt quá 1000 ký tự")]
        public string? AdminNote { get; set; }
    }
}
