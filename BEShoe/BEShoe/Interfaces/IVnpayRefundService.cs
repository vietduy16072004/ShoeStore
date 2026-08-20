using BEShoe.DTO;

namespace BEShoe.Interfaces
{
    public interface IVnpayRefundService
    {
        Task<VnpayRefundResultDto> RefundFullPaymentAsync(VnpayRefundRequestDto request);
    }
}
