namespace BEShoe.Models
{
    public class UserVoucher
    {
        public long UserVoucher_Id { get; set; }
        public int Voucher_Id { get; set; }
        public Guid User_Id { get; set; }
        public DateTime AssignedAt { get; set; }
        public DateTime? EmailSentAt { get; set; }
        public bool IsActive { get; set; } = true;

        public Voucher Voucher { get; set; } = null!;
        public User User { get; set; } = null!;
    }
}
