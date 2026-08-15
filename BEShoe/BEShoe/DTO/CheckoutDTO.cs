using System.ComponentModel.DataAnnotations;

namespace BEShoe.DTO
{
    public class CheckoutRequestDto
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận")]
        public string Fullname { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [RegularExpression(@"^[0-9]{10}$", ErrorMessage = "Số điện thoại phải gồm đúng 10 chữ số")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Định dạng email không hợp lệ")]
        [RegularExpression(@"^[A-Za-z0-9._%+\-]+@gmail\.com$", ErrorMessage = "Email phải sử dụng địa chỉ @gmail.com")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ chi tiết")]
        public string Address { get; set; } = string.Empty;

        // Các trường phục vụ cho giao hàng GHN
        [Required] public int ProvinceId { get; set; }
        [Required] public int DistrictId { get; set; }
        [Required] public string WardCode { get; set; } = string.Empty;

        [Required] public decimal ShippingFee { get; set; } // Phí ship đã được tính từ GHN ở Frontend
        public string? Note { get; set; }

        [Required]
        public string PaymentMethod { get; set; } = "COD"; // "COD" hoặc "VNPAY"
        public string? VoucherCode { get; set; }
    }

    public class CheckoutResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public long? OrderId { get; set; }
        public string? PaymentUrl { get; set; } // Trả về URL của VNPAY để React chuyển hướng khách hàng
    }

    public class VnpayReturnResultDto
    {
        public bool Success { get; set; }
        public bool ReturnToCheckout { get; set; }
        public string Message { get; set; } = string.Empty;
        public long? OrderId { get; set; }
        public string? CheckoutMode { get; set; }
    }

    public class BuyNowCheckoutRequestDto : CheckoutRequestDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Chi tiết sản phẩm không hợp lệ")]
        public int ProductDetailId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Số lượng mua phải lớn hơn 0")]
        public int Quantity { get; set; }
    }
}
