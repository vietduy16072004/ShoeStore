using BEShoe.DTO;

namespace BEShoe.Interfaces
{
    public interface IReportService
    {
        Task<DashboardReportResponseDto> GetDashboardReportAsync(RevenueReportRequestDto request);
        Task<ExportFileResponseDto> GenerateRevenueReportAsync(RevenueReportRequestDto request);
    }
}
