using System.ComponentModel.DataAnnotations;

namespace BEShoe.DTO
{
    public class DiscountEventRequestDto
    {
        [Required(ErrorMessage = "Vui lòng nhập tên sự kiện")]
        [StringLength(200)]
        public string EventName { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        [Required]
        [Range(0, double.MaxValue, ErrorMessage = "Giá trị giảm không được là số âm.")]
        public double DiscountValue { get; set; }

        public int DiscountType { get; set; } = 1; // 1 = %, 2 = VNĐ

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        public bool IsActive { get; set; } = true;

        public List<int>? SelectedProductIds { get; set; }
    }

    public class DiscountEventResponseDto
    {
        public int Event_Id { get; set; }
        public string EventName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string DiscountDisplay { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool IsActive { get; set; }
        public int ProductCount { get; set; }
        public string StatusLabel { get; set; } = string.Empty;
    }

    // DTO dùng để trả về chi tiết 1 sự kiện (Bao gồm danh sách sản phẩm bên trong)
    public class DiscountEventDetailResponseDto : DiscountEventResponseDto
    {
        public List<ProductInEventDto>? Products { get; set; }
    }

    // DTO sản phẩm nằm trong sự kiện
    public class ProductInEventDto
    {
        public int Product_Id { get; set; }
        public string Product_Name { get; set; } = string.Empty;
        public decimal OriginalPrice { get; set; }
        public decimal FinalPrice { get; set; }
        public string? ImageUrl { get; set; }
        public string? Category_Name { get; set; }
    }
}
