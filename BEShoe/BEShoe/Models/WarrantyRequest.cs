using BEShoe.Enums;

namespace BEShoe.Models
{
    public class WarrantyRequest
    {
        public long WarrantyRequest_Id { get; set; }
        public long Order_Id { get; set; }
        public Guid User_Id { get; set; }
        public WarrantyStatus Status { get; set; } = WarrantyStatus.Requested;
        public string Reason { get; set; } = string.Empty;
        public string? CustomerNote { get; set; }
        public string? AdminNote { get; set; }
        public DateTime RequestedAt { get; set; } = DateTime.Now;
        public DateTime? ReviewedAt { get; set; }
        public DateTime? ReceivedAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        public Order Order { get; set; } = null!;
        public User User { get; set; } = null!;
        public ICollection<WarrantyRequestItem> Items { get; set; } = new List<WarrantyRequestItem>();
        public ICollection<WarrantyRequestImage> Images { get; set; } = new List<WarrantyRequestImage>();
    }
}
