using BEShoe.Enums;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace BEShoe.DTO
{
    public class ProductRequestDto
    {
        public int Product_Id { get; set; }

        [Required(ErrorMessage = "Tên sản phẩm là bắt buộc")]
        [StringLength(200, ErrorMessage = "Tên sản phẩm không được vượt quá 200 ký tự")]
        public string Product_Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Giá sản phẩm là bắt buộc")]
        [Range(0, double.MaxValue, ErrorMessage = "Giá sản phẩm không được là số âm")]
        public decimal Price { get; set; }

        [Range(0, 100, ErrorMessage = "Mức giảm giá mặc định phải từ 0 đến 100%")]
        public int Discount { get; set; }

        public string Description { get; set; } = string.Empty;

        public StatusProduct Status { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn danh mục")]
        [Range(1, int.MaxValue, ErrorMessage = "Danh mục không hợp lệ")]
        public int Category_Id { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn thương hiệu")]
        [Range(1, int.MaxValue, ErrorMessage = "Thương hiệu không hợp lệ")]
        public int Brand_Id { get; set; }

        // IFormFile dùng để nhận file từ FE gửi lên
        public IFormFile? ImageFile { get; set; }
    }
    public class ProductResponseDto
    {
        public int Product_Id { get; set; }
        public string Product_Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Discount { get; set; }
        public decimal FinalPrice { get; set; } // Giá sau giảm
        public string Description { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public string Status { get; set; } = string.Empty;
        public int Category_Id { get; set; }
        public string? Category_Name { get; set; }
        public int Brand_Id { get; set; }
        public string? Brand_Name { get; set; }

        public List<ProductImageDto>? DisplayImages { get; set; }

        public List<object>? AvailableSizes { get; set; }
        public List<object>? AvailableVariants { get; set; }
        public object? ProductDetailsJson { get; set; }
    }
}