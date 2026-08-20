namespace BEShoe.DTO
{
    // DTO nhận dữ liệu lọc từ Frontend
    public class RevenueReportRequestDto
    {
        [System.ComponentModel.DataAnnotations.Range(1, 12, ErrorMessage = "Tháng phải nằm trong khoảng từ 1 đến 12.")]
        public int? Month { get; set; }

        [System.ComponentModel.DataAnnotations.Range(1, 4, ErrorMessage = "Quý phải nằm trong khoảng từ 1 đến 4.")]
        public int? Quarter { get; set; }

        public int? Year { get; set; }
    }

    // DTO đóng gói file trả về
    public class ExportFileResponseDto
    {
        public byte[] FileContent { get; set; }
        public string ContentType { get; set; }
        public string FileName { get; set; }
    }

    public class RevenuePointDto
    {
        public string Label { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public decimal Revenue { get; set; }
        public int OrderCount { get; set; }
    }

    public class StatusCountDto
    {
        public string Status { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class TopProductReportDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string BrandName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public int QuantitySold { get; set; }
        public decimal Revenue { get; set; }
    }

    public class RecentOrderReportDto
    {
        public long OrderId { get; set; }
        public DateTime OrderDate { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string StatusLabel { get; set; } = string.Empty;
        public decimal TotalPrice { get; set; }
    }

    public class DashboardReportResponseDto
    {
        public int Month { get; set; }
        public int? Quarter { get; set; }
        public int Year { get; set; }
        public decimal TotalRevenue { get; set; }
        public int TotalOrders { get; set; }
        public int SuccessOrders { get; set; }
        public int PendingOrders { get; set; }
        public int ShippingOrders { get; set; }
        public int CanceledOrders { get; set; }
        public int TotalProductsSold { get; set; }
        public decimal AverageOrderValue { get; set; }
        public List<RevenuePointDto> DailyRevenue { get; set; } = new();
        public List<StatusCountDto> StatusCounts { get; set; } = new();
        public List<TopProductReportDto> TopProducts { get; set; } = new();
        public List<RecentOrderReportDto> RecentOrders { get; set; } = new();
    }
}
