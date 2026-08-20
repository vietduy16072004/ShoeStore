namespace BEShoe.Models
{
    public class VnpayCheckoutSession
    {
        public long VnpayCheckoutSession_Id { get; set; }
        public long PaymentId { get; set; }
        public string TransactionDate { get; set; } = string.Empty;
        public Guid? User_Id { get; set; }
        public string CheckoutMode { get; set; } = string.Empty;
        public string Fullname { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public int ProvinceId { get; set; }
        public int DistrictId { get; set; }
        public string WardCode { get; set; } = string.Empty;
        public decimal ShippingFee { get; set; }
        public decimal Subtotal { get; set; }
        public int? Voucher_Id { get; set; }
        public string? VoucherCode { get; set; }
        public decimal VoucherDiscount { get; set; }
        public string? Note { get; set; }
        public decimal Totalprice { get; set; }
        public string ItemsJson { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime? CompletedAt { get; set; }
        public long? Order_Id { get; set; }
        public string? TransactionNo { get; set; }

        public Voucher? Voucher { get; set; }
    }
}
