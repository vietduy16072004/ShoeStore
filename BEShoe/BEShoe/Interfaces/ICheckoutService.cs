using BEShoe.DTO;
using Microsoft.AspNetCore.Http;

namespace BEShoe.Interfaces
{
    public interface ICheckoutService
    {
        Task<CheckoutResponseDto> ProcessCheckoutAsync(Guid userId, CheckoutRequestDto dto);
        Task<CheckoutResponseDto> ProcessBuyNowAsync(Guid? userId, BuyNowCheckoutRequestDto dto);
        Task<VnpayReturnResultDto> ProcessVnpayReturnAsync(HttpRequest request);
    }
}
