using BEShoe.DTO;
using BEShoe.Enums;

namespace BEShoe.Interfaces
{
    public interface IReturnService
    {
        Task<ReturnPolicyResponseDto> GetPolicyAsync();
        Task<(bool Success, string Message, ReturnPolicyResponseDto? Data)> UpdatePolicyAsync(UpdateReturnPolicyDto dto);
        Task<(bool Success, string Message, ReturnEligibilityResponseDto? Data)> GetEligibilityAsync(long orderId, Guid userId);
        Task<(bool Success, string Message, long? RequestId)> CreateAsync(CreateReturnRequestDto dto, Guid userId);
        Task<IEnumerable<ReturnRequestListResponseDto>> GetUserRequestsAsync(Guid userId);
        Task<(bool Success, string Message, ReturnRequestDetailResponseDto? Data)> GetDetailAsync(long requestId, Guid? userId = null);
        Task<(bool Success, string Message)> CancelAsync(long requestId, Guid userId);
        Task<IEnumerable<ReturnRequestListResponseDto>> GetAdminRequestsAsync(ReturnStatus? status);
        Task<(bool Success, string Message)> ReviewAsync(long requestId, ReviewReturnRequestDto dto);
        Task<(bool Success, string Message)> UpdateStatusAsync(long requestId, UpdateReturnStatusDto dto);
    }
}
