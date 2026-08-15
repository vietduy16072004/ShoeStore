using BEShoe.Enums;

namespace BEShoe.Models
{
    public class ReturnRequest
    {
        public long ReturnRequest_Id { get; set; }
        public long Order_Id { get; set; }
        public Guid User_Id { get; set; }
        public ReturnStatus Status { get; set; } = ReturnStatus.Requested;
        public string Reason { get; set; } = string.Empty;
        public string? CustomerNote { get; set; }
        public string? AdminNote { get; set; }
        public DateTime RequestedAt { get; set; } = DateTime.Now;
        public DateTime? ReviewedAt { get; set; }
        public DateTime? ReceivedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public decimal RefundAmount { get; set; }
        public string? RefundMethod { get; set; }
        public string? RefundTransactionCode { get; set; }

        public Order Order { get; set; } = null!;
        public User User { get; set; } = null!;
        public ICollection<ReturnRequestItem> Items { get; set; } = new List<ReturnRequestItem>();
        public ICollection<ReturnRequestImage> Images { get; set; } = new List<ReturnRequestImage>();
    }
}
