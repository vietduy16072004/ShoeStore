using BEShoe.DTO;

namespace BEShoe.Interfaces
{
    public interface IVoucherService
    {
        Task<IEnumerable<VoucherResponseDto>> GetAllAsync();
        Task<IEnumerable<VoucherResponseDto>> GetPublicAsync(bool homeOnly = false);
        Task<IEnumerable<VoucherResponseDto>> GetAvailableAsync(Guid? userId);
        Task<(bool Success, string Message, VoucherDetailResponseDto? Data)> GetByIdAsync(int id);
        Task<(bool Success, string Message)> CreateAsync(VoucherRequestDto dto);
        Task<(bool Success, string Message)> UpdateAsync(int id, VoucherRequestDto dto);
        Task<(bool Success, string Message)> DeleteOrDeactivateAsync(int id);
        Task<VoucherDistributionResultDto> DistributeAsync(VoucherDistributionRequestDto dto);
        Task<VoucherValidationResponseDto> ValidateAsync(Guid? userId, VoucherValidationRequestDto dto);
        Task<VoucherApplicationResult> ValidateForOrderAsync(Guid? userId, string code, decimal subtotal);
    }
}
