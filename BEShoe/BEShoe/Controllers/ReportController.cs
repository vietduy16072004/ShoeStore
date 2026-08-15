using BEShoe.DTO;
using BEShoe.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using BEShoe.Interfaces;
using BEShoe.Attributes;

namespace BEShoe.Controllers
{
    [Route("api/admin/[controller]")]
    [ApiController]
    // [Authorize(Roles = "Admin")]
    [RequirePermission("VIEW_REPORT", "Xem Báo cáo Thống kê")]
    public class ReportController : ControllerBase
    {
        private readonly IReportService _reportService;

        public ReportController(IReportService reportService)
        {
            _reportService = reportService;
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboardReport([FromQuery] RevenueReportRequestDto requestDto)
        {
            var responseDto = await _reportService.GetDashboardReportAsync(requestDto);
            return Ok(new { success = true, data = responseDto });
        }

        [HttpGet("export-revenue")]
        public async Task<IActionResult> ExportRevenueReport([FromQuery] RevenueReportRequestDto requestDto)
        {
            // Controller giao DTO cho Service và nhận lại DTO kết quả
            var responseDto = await _reportService.GenerateRevenueReportAsync(requestDto);

            // Xuất file dựa trên các thuộc tính đã được Service chuẩn bị sẵn
            return File(
                responseDto.FileContent,
                responseDto.ContentType,
                responseDto.FileName
            );
        }
    }
}
