namespace BEShoe.DTO
{
    public class VnpayRefundRequestDto
    {
        public long OrderId { get; set; }
        public string RequestId { get; set; } = string.Empty;
        public string MerchantTransactionReference { get; set; } = string.Empty;
        public string VnpayTransactionNo { get; set; } = string.Empty;
        public string TransactionDate { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
    }

    public class VnpayRefundResultDto
    {
        public bool Accepted { get; set; }
        public string ResponseCode { get; set; } = string.Empty;
        public string TransactionStatus { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? RefundTransactionNo { get; set; }
    }
}
