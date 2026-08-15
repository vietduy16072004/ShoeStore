using BEShoe.Data;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.Services.BackgroundServices
{
    public class VnpayCheckoutSessionCleanupService : BackgroundService
    {
        private const int BatchSize = 500;
        private static readonly TimeSpan CleanupInterval = TimeSpan.FromHours(1);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<VnpayCheckoutSessionCleanupService> _logger;

        public VnpayCheckoutSessionCleanupService(
            IServiceScopeFactory scopeFactory,
            ILogger<VnpayCheckoutSessionCleanupService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await CleanupExpiredSessionsAsync(stoppingToken);

                try
                {
                    await Task.Delay(CleanupInterval, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }

        private async Task CleanupExpiredSessionsAsync(CancellationToken stoppingToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var expirationThreshold = DateTime.UtcNow;
                var deletedCount = 0;

                while (!stoppingToken.IsCancellationRequested)
                {
                    var expiredSessions = await dbContext.VnpayCheckoutSessions
                        .Where(session => !session.IsCompleted && session.ExpiresAt < expirationThreshold)
                        .OrderBy(session => session.VnpayCheckoutSession_Id)
                        .Take(BatchSize)
                        .ToListAsync(stoppingToken);

                    if (expiredSessions.Count == 0)
                    {
                        break;
                    }

                    dbContext.VnpayCheckoutSessions.RemoveRange(expiredSessions);
                    await dbContext.SaveChangesAsync(stoppingToken);
                    deletedCount += expiredSessions.Count;
                }

                if (deletedCount > 0)
                {
                    _logger.LogInformation(
                        "Đã xóa {DeletedCount} phiên thanh toán VNPay chưa hoàn tất và đã hết hạn.",
                        deletedCount);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Ứng dụng đang dừng, không cần ghi nhận đây là lỗi dọn dẹp.
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Không thể dọn các phiên thanh toán VNPay đã hết hạn.");
            }
        }
    }
}
