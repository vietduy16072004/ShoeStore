namespace BEShoe.DTO
{
    public class OrderConfirmationEmailDto
    {
        public string RecipientEmail { get; set; } = string.Empty;
        public string RecipientName { get; set; } = string.Empty;
        public long OrderId { get; set; }
        public DateTime OrderDate { get; set; }
        public int WarrantyMonths { get; set; }
        public DateTime WarrantyExpiresAt { get; set; }
        public string Address { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public decimal ShippingFee { get; set; }
        public string? VoucherCode { get; set; }
        public decimal VoucherDiscount { get; set; }
        public decimal TotalPrice { get; set; }
        public IReadOnlyCollection<OrderConfirmationItemDto> Items { get; set; } = Array.Empty<OrderConfirmationItemDto>();
    }

    public class OrderConfirmationItemDto
    {
        public string ProductName { get; set; } = string.Empty;
        public string SizeName { get; set; } = string.Empty;
        public string VariantName { get; set; } = string.Empty;
        public int ReturnWindowDays { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }

    public class TemporaryPasswordEmailDto
    {
        public string RecipientEmail { get; set; } = string.Empty;
        public string RecipientName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string TemporaryPassword { get; set; } = string.Empty;
        public DateTime ExpiresAtUtc { get; set; }
    }

    public class VoucherAssignmentEmailDto
    {
        public string RecipientEmail { get; set; } = string.Empty;
        public string RecipientName { get; set; } = string.Empty;
        public IReadOnlyCollection<VoucherAssignmentItemDto> Vouchers { get; set; } = Array.Empty<VoucherAssignmentItemDto>();
    }

    public class VoucherAssignmentItemDto
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string DiscountDisplay { get; set; } = string.Empty;
        public decimal MinOrderValue { get; set; }
        public decimal? MaxDiscountAmount { get; set; }
        public DateTime EndDate { get; set; }
    }
}
