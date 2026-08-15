using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace BEShoe.DTO
{
    public class ProductDetailRequestDto
    {
        public int ProductDetail_Id { get; set; }

        [Required(ErrorMessage = "Thiếu thông tin sản phẩm gốc")]
        [Range(1, int.MaxValue, ErrorMessage = "ID Sản phẩm không hợp lệ")]
        public int Product_Id { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn Size")]
        [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn Size hợp lệ")]
        public int Size_Id { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn Màu/Biến thể")]
        [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn Màu hợp lệ")]
        public int Variants_Id { get; set; }

        [Required(ErrorMessage = "Số lượng là bắt buộc")]
        [Range(0, int.MaxValue, ErrorMessage = "Số lượng không được là số âm")]
        public int Quantity { get; set; }

        // Nhận tối đa 3 file ảnh
        public List<IFormFile>? ImageFiles { get; set; }
    }

    public class ProductDetailResponseDto
    {
        public int ProductDetail_Id { get; set; }
        public int Product_Id { get; set; }
        public string? Product_Name { get; set; }
        public decimal Price { get; set; }
        public int Discount { get; set; }
        public string? Size_Name { get; set; }
        public string? Variants_Name { get; set; }
        public int Quantity { get; set; }
        public List<ProductImageDto>? ProductImages { get; set; }
    }

    public class ProductImageDto
    {
        public int ProductImage_Id { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public int DisplayOrder { get; set; }
    }
}