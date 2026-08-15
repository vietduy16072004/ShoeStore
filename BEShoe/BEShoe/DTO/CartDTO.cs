using System.ComponentModel.DataAnnotations;

namespace BEShoe.DTO
{
    public class CartItemRequestDto
    {
        [Required(ErrorMessage = "Thiếu ID Sản phẩm")]
        public int Product_Id { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn Size")]
        public int Size_Id { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn Màu sắc/Biến thể")]
        public int Variants_Id { get; set; }

        [Required(ErrorMessage = "Số lượng là bắt buộc")]
        [Range(1, int.MaxValue, ErrorMessage = "Số lượng phải lớn hơn 0")]
        public int Quantity { get; set; }
    }

    // DTO để nhận yêu cầu Cập nhật giỏ hàng (Đổi size/màu hoặc số lượng)
    public class CartItemUpdateDto
    {
        [Required(ErrorMessage = "Thiếu ID Giỏ hàng")]
        public int Cart_Id { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn Size")]
        public int Size_Id { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn Màu sắc/Biến thể")]
        public int Variants_Id { get; set; }

        [Required(ErrorMessage = "Số lượng là bắt buộc")]
        [Range(1, int.MaxValue, ErrorMessage = "Số lượng phải lớn hơn 0")]
        public int Quantity { get; set; }
    }

    // DTO để trả dữ liệu giỏ hàng về cho Frontend hiển thị
    public class CartItemResponseDto
    {
        public int Cart_Id { get; set; }
        public int ProductDetail_Id { get; set; }
        public int Product_Id { get; set; }
        public string Product_Name { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }

        public int Size_Id { get; set; }
        public string? Size_Name { get; set; }

        public int Variants_Id { get; set; }
        public string? Variants_Name { get; set; }

        public int Quantity { get; set; } // Số lượng khách đặt
        public int StockAvailable { get; set; } // Số lượng còn trong kho (để FE chặn tăng số lượng)
        public bool IsAvailable { get; set; } // Có đủ tồn kho để thanh toán hay không
        public string? AvailabilityMessage { get; set; }

        public decimal UnitPrice { get; set; } // Đơn giá hiện tại (Sau khi đã trừ khuyến mãi)
        public decimal TotalPrice { get; set; } // Tổng tiền của dòng này = UnitPrice * Quantity
    }
}
