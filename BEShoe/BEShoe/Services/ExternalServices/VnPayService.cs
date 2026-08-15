using Microsoft.AspNetCore.Http;
using BEShoe.Interfaces;
using VNPAY;
using VNPAY.Models;
using VNPAY.Models.Enums;

namespace BEShoe.Services.ExternalServices
{
    public class VnPayService : IVnPayService
    {
        private readonly IVnpayClient _vnpayClient;

        public VnPayService(IVnpayClient vnpayClient)
        {
            _vnpayClient = vnpayClient;
        }

        public PaymentUrlDetail CreatePaymentUrl(decimal totalAmount)
        {
            var paymentRequest = new VnpayPaymentRequest
            {
                Description = "Thanh toan don hang BEShoe",
                Money = (double)totalAmount,
                Language = DisplayLanguage.Vietnamese
            };

            return _vnpayClient.CreatePaymentUrl(paymentRequest);
        }

        public VnpayPaymentResult GetPaymentResult(HttpRequest request)
        {
            return _vnpayClient.GetPaymentResult(request);
        }
    }
}
