using Microsoft.AspNetCore.Http;
using VNPAY.Models;

namespace BEShoe.Interfaces
{
    public interface IVnPayService
    {
        PaymentUrlDetail CreatePaymentUrl(decimal totalAmount);
        VnpayPaymentResult GetPaymentResult(HttpRequest request);
    }
}
