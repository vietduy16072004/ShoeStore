using BEShoe.DTO;
using BEShoe.Enums;

namespace BEShoe.Interfaces
{
    public interface IWarrantyService
    {
        Task<WarrantyPolicyResponseDto> GetPolicyAsync();
        Task<(bool Success, string Message, WarrantyPolicyResponseDto? Data)> UpdatePolicyAsync(UpdateWarrantyPolicyDto dto);
        Task<(bool Success, string Message, WarrantyEligibilityResponseDto? Data)> GetEligibilityAsync(long orderId, Guid userId);
        Task<(bool Success, string Message, long? RequestId)> CreateAsync(CreateWarrantyRequestDto dto, Guid userId);
        Task<IEnumerable<WarrantyRequestListResponseDto>> GetUserRequestsAsync(Guid userId);
        Task<(bool Success, string Message, WarrantyRequestDetailResponseDto? Data)> GetDetailAsync(long requestId, Guid? userId = null);
        Task<(bool Success, string Message)> CancelAsync(long requestId, Guid userId);
        Task<IEnumerable<WarrantyRequestListResponseDto>> GetAdminRequestsAsync(WarrantyStatus? status);
        Task<(bool Success, string Message)> ReviewAsync(long requestId, ReviewWarrantyRequestDto dto);
        Task<(bool Success, string Message)> UpdateStatusAsync(long requestId, UpdateWarrantyStatusDto dto);
    }
}
