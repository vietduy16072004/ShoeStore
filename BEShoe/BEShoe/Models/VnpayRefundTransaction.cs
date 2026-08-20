using BEShoe.Enums;

namespace BEShoe.Models
{
    public class VnpayRefundTransaction
    {
        public long VnpayRefundTransaction_Id { get; set; }
        public long Order_Id { get; set; }
        public string RequestId { get; set; } = string.Empty;
        public string MerchantTransactionReference { get; set; } = string.Empty;
        public string VnpayPaymentTransactionNo { get; set; } = string.Empty;
        public string? VnpayRefundTransactionNo { get; set; }
        public decimal Amount { get; set; }
        public string TransactionType { get; set; } = "02";
        public VnpayRefundStatus Status { get; set; } = VnpayRefundStatus.Pending;
        public string? ResponseCode { get; set; }
        public string? TransactionStatus { get; set; }
        public string? ResponseMessage { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime RequestedAt { get; set; }
        public DateTime? ProcessedAt { get; set; }

        public Order? Order { get; set; }
    }
}
