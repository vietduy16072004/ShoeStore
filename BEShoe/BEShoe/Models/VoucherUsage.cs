namespace BEShoe.Models
{
    public class VoucherUsage
    {
        public long VoucherUsage_Id { get; set; }
        public int Voucher_Id { get; set; }
        public long Order_Id { get; set; }
        public Guid? User_Id { get; set; }
        public decimal DiscountAmount { get; set; }
        public DateTime UsedAt { get; set; }
        public bool IsReversed { get; set; }
        public DateTime? ReversedAt { get; set; }

        public Voucher Voucher { get; set; } = null!;
        public Order Order { get; set; } = null!;
        public User? User { get; set; }
    }
}
