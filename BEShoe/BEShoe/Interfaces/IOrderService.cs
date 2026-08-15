using BEShoe.DTO;
using BEShoe.Enums;

namespace BEShoe.Interfaces
{
    public interface IOrderService
    {
        // Nhóm chức năng Admin
        Task<IEnumerable<OrderListResponseDto>> GetAdminOrdersAsync(string? searchString, DateTime? fromDate, DateTime? toDate);
        Task<(bool Success, string Message, OrderDetailResponseDto? Data)> GetOrderDetailAsync(long orderId, Guid? userId = null);
        Task<(bool Success, string Message)> PushToGHNAsync(long orderId);
        Task<(bool Success, string Message)> UpdateStatusAsync(long orderId, Status newStatus);

        // Nhóm chức năng User
        Task<IEnumerable<OrderListResponseDto>> GetUserOrdersHistoryAsync(Guid userId, DateTime? fromDate, DateTime? toDate);
        Task<(bool Success, string Message)> CancelOrderAsync(long orderId, Guid userId);
    }
}
