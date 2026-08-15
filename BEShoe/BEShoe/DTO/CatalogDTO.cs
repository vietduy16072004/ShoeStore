namespace BEShoe.DTO
{
    public class ProductCatalogDto
    {
        public int Product_Id { get; set; }
        public string Product_Name { get; set; } = string.Empty;
        public decimal OriginalPrice { get; set; }
        public decimal FinalPrice { get; set; } // Giá sau khi đã tính toán logic giảm giá
        public int DiscountPercent { get; set; } // % Giảm thực tế
        public string? ImageUrl { get; set; }
        public string? Category_Name { get; set; }
        public string? Brand_Name { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class PagedResponseDto<T>
    {
        public List<T> Items { get; set; } = new List<T>();
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
        public int TotalItems { get; set; }
        public int PageSize { get; set; }
    }
}
