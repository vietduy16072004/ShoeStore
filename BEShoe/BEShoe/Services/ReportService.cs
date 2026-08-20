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
            var period = ResolvePeriod(request);

            var periodOrders = await _context.Orders
                .AsNoTracking()
                .Where(o => o.OrderDate >= period.StartDate && o.OrderDate < period.EndDate)
                .ToListAsync();

            var successOrders = periodOrders
                .Where(o => o.Status == Status.Success)
                .ToList();

            var revenuePoints = BuildRevenuePoints(successOrders, period);

            var statusCounts = Enum.GetValues<Status>()
                .Select(status => new StatusCountDto
                {
                    Status = status.ToString(),
                    Label = GetStatusLabel(status),
                    Count = periodOrders.Count(o => o.Status == status)
                })
                .ToList();

            var productSales = await _context.OrderDetails
                .AsNoTracking()
                .Where(od => od.Order != null
                    && od.Order.OrderDate >= period.StartDate
                    && od.Order.OrderDate < period.EndDate
                    && od.Order.Status == Status.Success
                    && od.ProductDetails != null
                    && od.ProductDetails.Product != null)
                .Select(od => new
                {
                    ProductId = od.ProductDetails!.Product!.Product_Id,
                    ProductName = od.ProductDetails.Product.Product_Name ?? "",
                    ImageUrl = od.ProductDetails.Product.ImageUrl ?? "",
                    BrandName = od.ProductDetails.Product.Brand != null
                        ? od.ProductDetails.Product.Brand.Brand_Name ?? ""
                        : "",
                    CategoryName = od.ProductDetails.Product.Category != null
                        ? od.ProductDetails.Product.Category.Category_Name ?? ""
                        : "",
                    od.Quantity,
                    od.Price
                })
                .ToListAsync();

            var topProducts = productSales
                .GroupBy(item => new
                {
                    item.ProductId,
                    item.ProductName,
                    item.ImageUrl,
                    item.BrandName,
                    item.CategoryName
                })
                .Select(group => new TopProductReportDto
                {
                    ProductId = group.Key.ProductId,
                    ProductName = group.Key.ProductName,
                    BrandName = group.Key.BrandName,
                    CategoryName = group.Key.CategoryName,
                    ImageUrl = group.Key.ImageUrl,
                    QuantitySold = group.Sum(item => item.Quantity),
                    Revenue = group.Sum(item => item.Price * item.Quantity)
                })
                .OrderByDescending(item => item.QuantitySold)
                .ThenByDescending(item => item.Revenue)
                .Take(5)
                .ToList();

            var recentOrders = periodOrders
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
                Month = period.StartDate.Month,
                Quarter = period.Quarter,
                Year = period.Year,
                TotalRevenue = totalRevenue,
                TotalOrders = periodOrders.Count,
                SuccessOrders = successOrderCount,
                PendingOrders = periodOrders.Count(o => o.Status == Status.Pending || o.Status == Status.InProgress),
                ShippingOrders = periodOrders.Count(o => o.Status == Status.Shipping),
                CanceledOrders = periodOrders.Count(o => o.Status == Status.Canceled || o.Status == Status.Failed),
                TotalProductsSold = topProducts.Sum(p => p.QuantitySold),
                AverageOrderValue = successOrderCount > 0 ? totalRevenue / successOrderCount : 0,
                DailyRevenue = revenuePoints,
                StatusCounts = statusCounts,
                TopProducts = topProducts,
                RecentOrders = recentOrders
            };
        }

        public async Task<ExportFileResponseDto> GenerateRevenueReportAsync(RevenueReportRequestDto request)
        {
            var period = ResolvePeriod(request);

            var orders = await _context.Orders
                .Where(o => o.OrderDate >= period.StartDate
                         && o.OrderDate < period.EndDate
                         && o.Status == Status.Success)
                .OrderBy(o => o.OrderDate)
                .ToListAsync();

            // 3. Khởi tạo file Excel bằng ClosedXML
            using var workbook = new XLWorkbook();

            // Tạo một Sheet mới
            var periodCode = period.Quarter.HasValue
                ? $"Q{period.Quarter}_{period.Year}"
                : $"T{period.StartDate.Month}_{period.Year}";
            var worksheet = workbook.Worksheets.Add($"DoanhThu_{periodCode}");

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
                FileName = $"BaoCaoDoanhThu_{periodCode}_{DateTime.Now:yyyyMMddHHmmss}.xlsx"
            };
        }

        private static ReportPeriod ResolvePeriod(RevenueReportRequestDto request)
        {
            var targetYear = request.Year ?? DateTime.Now.Year;

            if (request.Quarter.HasValue)
            {
                var firstMonth = (request.Quarter.Value - 1) * 3 + 1;
                var startDate = new DateTime(targetYear, firstMonth, 1);
                return new ReportPeriod(startDate, startDate.AddMonths(3), targetYear, request.Quarter);
            }

            var targetMonth = request.Month ?? DateTime.Now.Month;
            var monthStart = new DateTime(targetYear, targetMonth, 1);
            return new ReportPeriod(monthStart, monthStart.AddMonths(1), targetYear, null);
        }

        private static List<RevenuePointDto> BuildRevenuePoints(
            IReadOnlyCollection<BEShoe.Models.Order> successOrders,
            ReportPeriod period)
        {
            if (period.Quarter.HasValue)
            {
                var monthlyGroups = successOrders
                    .GroupBy(order => new DateTime(order.OrderDate.Year, order.OrderDate.Month, 1))
                    .ToDictionary(
                        group => group.Key,
                        group => new
                        {
                            Revenue = group.Sum(order => order.Totalprice),
                            OrderCount = group.Count()
                        });

                return Enumerable.Range(0, 3)
                    .Select(offset =>
                    {
                        var month = period.StartDate.AddMonths(offset);
                        monthlyGroups.TryGetValue(month, out var value);

                        return new RevenuePointDto
                        {
                            Date = month,
                            Label = $"T{month.Month}",
                            Revenue = value?.Revenue ?? 0,
                            OrderCount = value?.OrderCount ?? 0
                        };
                    })
                    .ToList();
            }

            var dailyGroups = successOrders
                .GroupBy(order => order.OrderDate.Date)
                .ToDictionary(
                    group => group.Key,
                    group => new
                    {
                        Revenue = group.Sum(order => order.Totalprice),
                        OrderCount = group.Count()
                    });

            var daysInMonth = DateTime.DaysInMonth(period.Year, period.StartDate.Month);
            return Enumerable.Range(1, daysInMonth)
                .Select(day =>
                {
                    var date = new DateTime(period.Year, period.StartDate.Month, day);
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
        }

        private sealed record ReportPeriod(
            DateTime StartDate,
            DateTime EndDate,
            int Year,
            int? Quarter);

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
