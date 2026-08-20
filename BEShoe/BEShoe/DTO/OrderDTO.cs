using BEShoe.Enums;
using System.ComponentModel.DataAnnotations;

namespace BEShoe.DTO
{
    // 1. DTO dùng để hiển thị danh sách đơn hàng (Cho Admin và Lịch sử User)
    public class OrderListResponseDto
    {
        public long Order_Id { get; set; }
        public DateTime OrderDate { get; set; }
        public string? Fullname { get; set; }
        public string? Email { get; set; }
        public decimal Totalprice { get; set; }
        public string Status { get; set; } = string.Empty;
        public int ReturnWindowDays { get; set; }
        public int WarrantyMonths { get; set; }
        public DateTime WarrantyExpiresAt { get; set; }
        public string? RefundStatus { get; set; }
        public decimal? RefundAmount { get; set; }
        public string? RefundMessage { get; set; }
    }

    // 2. DTO dùng để hiển thị chi tiết 1 đơn hàng (Kèm danh sách sản phẩm và Vận đơn)
    public class OrderDetailResponseDto : OrderListResponseDto
    {
        public string? Address { get; set; }
        public string? PhoneNumber { get; set; }
        public decimal ShippingFee { get; set; }
        public decimal Subtotal { get; set; }
        public string? VoucherCode { get; set; }
        public decimal VoucherDiscount { get; set; }
        public string? Note { get; set; }
        public string? VnpayTxnRef { get; set; }
        public string? TrackingCode { get; set; } // Mã vận đơn GHN (nếu có)
        public long? ShipmentId { get; set; }
        public DateTime? DeliveredAt { get; set; }

        public List<OrderItemDto> Items { get; set; } = new List<OrderItemDto>();
    }

    // DTO thông tin từng món hàng trong đơn
    public class OrderItemDto
    {
        public int OrderDetail_Id { get; set; }
        public int ProductDetail_Id { get; set; }
        public string Product_Name { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public string? Size_Name { get; set; }
        public string? Variants_Name { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; } // Giá lúc mua
        // Kept on each line for the existing FE contract; sourced from the order snapshot.
        public int ReturnWindowDays { get; set; }
    }

    // DTO để Admin cập nhật trạng thái đơn hàng
    public class UpdateOrderStatusDto
    {
        [Required]
        public Status NewStatus { get; set; }
    }
}
