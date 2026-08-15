using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.Interfaces;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.Services
{
    public class ReportService : IReportService
    {
        private readonly ApplicationDbContext _context;

        public ReportService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<DashboardReportResponseDto> GetDashboardReportAsync(RevenueReportRequestDto request)
        {
            int targetMonth = request.Month ?? DateTime.Now.Month;
            int targetYear = request.Year ?? DateTime.Now.Year;
            int daysInMonth = DateTime.DaysInMonth(targetYear, targetMonth);

            var monthlyOrders = await _context.Orders
                .AsNoTracking()
                .Where(o => o.OrderDate.Month == targetMonth && o.OrderDate.Year == targetYear)
                .ToListAsync();

            var successOrders = monthlyOrders
                .Where(o => o.Status == Status.Success)
                .ToList();

            var dailyGroups = successOrders
                .GroupBy(o => o.OrderDate.Date)
                .ToDictionary(
                    group => group.Key,
                    group => new
                    {
                        Revenue = group.Sum(o => o.Totalprice),
                        OrderCount = group.Count()
                    });

            var dailyRevenue = Enumerable.Range(1, daysInMonth)
                .Select(day =>
                {
                    var date = new DateTime(targetYear, targetMonth, day);
                    dailyGroups.TryGetValue(date, out var value);

                    return new RevenuePointDto
                    {
                        Date = date,
                        Label = day.ToString("00"),
                        Revenue = value?.Revenue ?? 0,
                        OrderCount = value?.OrderCount ?? 0
                    };
                })
                .ToList();

            var statusCounts = Enum.GetValues<Status>()
                .Select(status => new StatusCountDto
                {
                    Status = status.ToString(),
                    Label = GetStatusLabel(status),
                    Count = monthlyOrders.Count(o => o.Status == status)
                })
                .ToList();

            var topProducts = await _context.OrderDetails
                .AsNoTracking()
                .Include(od => od.Order)
                .Include(od => od.ProductDetails)
                    .ThenInclude(pd => pd.Product)
                        .ThenInclude(p => p.Brand)
                .Include(od => od.ProductDetails)
                    .ThenInclude(pd => pd.Product)
                        .ThenInclude(p => p.Category)
                .Where(od => od.Order != null
                    && od.Order.OrderDate.Month == targetMonth
                    && od.Order.OrderDate.Year == targetYear
                    && od.Order.Status == Status.Success)
                .GroupBy(od => new
                {
                    od.ProductDetails!.Product!.Product_Id,
                    od.ProductDetails.Product.Product_Name,
                    od.ProductDetails.Product.ImageUrl,
                    BrandName = od.ProductDetails.Product.Brand != null ? od.ProductDetails.Product.Brand.Brand_Name : "",
                    CategoryName = od.ProductDetails.Product.Category != null ? od.ProductDetails.Product.Category.Category_Name : ""
                })
                .Select(group => new TopProductReportDto
                {
                    ProductId = group.Key.Product_Id,
                    ProductName = group.Key.Product_Name,
                    BrandName = group.Key.BrandName,
                    CategoryName = group.Key.CategoryName,
                    ImageUrl = group.Key.ImageUrl,
                    QuantitySold = group.Sum(od => od.Quantity),
                    Revenue = group.Sum(od => od.Price * od.Quantity)
                })
                .OrderByDescending(item => item.QuantitySold)
                .ThenByDescending(item => item.Revenue)
                .Take(5)
                .ToListAsync();

            var recentOrders = monthlyOrders
                .OrderByDescending(o => o.OrderDate)
                .Take(6)
                .Select(o => new RecentOrderReportDto
                {
                    OrderId = o.Order_Id,
                    OrderDate = o.OrderDate,
                    CustomerName = o.Fullname ?? "Khách lẻ",
                    Status = o.Status.ToString(),
                    StatusLabel = GetStatusLabel(o.Status),
                    TotalPrice = o.Totalprice
                })
                .ToList();

            decimal totalRevenue = successOrders.Sum(o => o.Totalprice);
            int successOrderCount = successOrders.Count;

            return new DashboardReportResponseDto
            {
                Month = targetMonth,
                Year = targetYear,
                TotalRevenue = totalRevenue,
                TotalOrders = monthlyOrders.Count,
                SuccessOrders = successOrderCount,
                PendingOrders = monthlyOrders.Count(o => o.Status == Status.Pending || o.Status == Status.InProgress),
                ShippingOrders = monthlyOrders.Count(o => o.Status == Status.Shipping),
                CanceledOrders = monthlyOrders.Count(o => o.Status == Status.Canceled || o.Status == Status.Failed),
                TotalProductsSold = topProducts.Sum(p => p.QuantitySold),
                AverageOrderValue = successOrderCount > 0 ? totalRevenue / successOrderCount : 0,
                DailyRevenue = dailyRevenue,
                StatusCounts = statusCounts,
                TopProducts = topProducts,
                RecentOrders = recentOrders
            };
        }

        public async Task<ExportFileResponseDto> GenerateRevenueReportAsync(RevenueReportRequestDto request)
        {
            // 1. Xử lý logic DTO (Lấy tháng/năm từ Request, nếu không có thì lấy hiện tại)
            int targetMonth = request.Month ?? DateTime.Now.Month;
            int targetYear = request.Year ?? DateTime.Now.Year;

            // 2. Truy vấn dữ liệu từ bảng Order (Chỉ lấy các đơn hàng Success)
            var orders = await _context.Orders
                .Where(o => o.OrderDate.Month == targetMonth
                         && o.OrderDate.Year == targetYear
                         && o.Status == Status.Success) // Truy vấn theo Enum Status
                .OrderBy(o => o.OrderDate)
                .ToListAsync();

            // 3. Khởi tạo file Excel bằng ClosedXML
            using var workbook = new XLWorkbook();

            // Tạo một Sheet mới
            var worksheet = workbook.Worksheets.Add($"DoanhThu_T{targetMonth}_{targetYear}");

            // --- TẠO TIÊU ĐỀ CỘT (HEADERS) ---
            worksheet.Cell(1, 1).Value = "Mã Đơn Hàng";
            worksheet.Cell(1, 2).Value = "Ngày Đặt";
            worksheet.Cell(1, 3).Value = "Tên Khách Hàng";
            worksheet.Cell(1, 4).Value = "Số Điện Thoại";
            worksheet.Cell(1, 5).Value = "Phí Vận Chuyển";
            worksheet.Cell(1, 6).Value = "Tổng Tiền (VNĐ)";

            // Format trang trí cho dòng Tiêu đề (In đậm, nền xám nhạt, căn giữa)
            var headerRow = worksheet.Range("A1:F1");
            headerRow.Style.Font.Bold = true;
            headerRow.Style.Fill.BackgroundColor = XLColor.LightGray;
            headerRow.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // --- ĐỔ DỮ LIỆU TỪ DATABASE VÀO EXCEL ---
            int currentRow = 2; // Bắt đầu ghi dữ liệu từ dòng số 2
            decimal totalRevenue = 0;

            foreach (var order in orders)
            {
                worksheet.Cell(currentRow, 1).Value = order.Order_Id;
                worksheet.Cell(currentRow, 2).Value = order.OrderDate.ToString("dd/MM/yyyy HH:mm");
                worksheet.Cell(currentRow, 3).Value = order.Fullname ?? "Khách lẻ";
                worksheet.Cell(currentRow, 4).Value = order.PhoneNumber ?? "";

                // Format cột phí vận chuyển
                worksheet.Cell(currentRow, 5).Value = order.ShippingFee;
                worksheet.Cell(currentRow, 5).Style.NumberFormat.Format = "#,##0";

                // Format cột tổng tiền
                worksheet.Cell(currentRow, 6).Value = order.Totalprice;
                worksheet.Cell(currentRow, 6).Style.NumberFormat.Format = "#,##0";

                totalRevenue += order.Totalprice;
                currentRow++;
            }

            // --- DÒNG TỔNG KẾT CUỐI CÙNG ---
            worksheet.Cell(currentRow, 5).Value = "TỔNG CỘNG:";
            worksheet.Cell(currentRow, 5).Style.Font.Bold = true;

            worksheet.Cell(currentRow, 6).Value = totalRevenue;
            worksheet.Cell(currentRow, 6).Style.Font.Bold = true;
            worksheet.Cell(currentRow, 6).Style.NumberFormat.Format = "#,##0";
            worksheet.Cell(currentRow, 6).Style.Font.FontColor = XLColor.Red;

            // Tự động căn chỉnh độ rộng các cột cho đẹp để vừa với nội dung text bên trong
            worksheet.Columns().AdjustToContents();

            // 4. Trả về Response DTO thay vì trả về mảng byte thuần
            using var stream = new MemoryStream();
            workbook.SaveAs(stream); // Lưu workbook vào bộ nhớ tạm (stream)

            return new ExportFileResponseDto
            {
                FileContent = stream.ToArray(), // Chuyển stream thành mảng byte
                ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                FileName = $"BaoCaoDoanhThu_{targetMonth}_{targetYear}_{DateTime.Now:yyyyMMddHHmmss}.xlsx"
            };
        }

        private static string GetStatusLabel(Status status)
        {
            return status switch
            {
                Status.Pending => "Chờ thanh toán",
                Status.Failed => "Thanh toán lỗi",
                Status.InProgress => "Chờ xác nhận",
                Status.Confirmed => "Đã xác nhận",
                Status.Shipping => "Đang giao",
                Status.Success => "Hoàn thành",
                Status.Canceled => "Đã hủy",
                _ => status.ToString()
            };
        }
    }
}
