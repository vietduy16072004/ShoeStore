using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BEShoe.Models
{
    public class HistoryShipping
    {
        [Key]
        public long Id { get; set; }

        public long Shipment_Id { get; set; }
        [ForeignKey("Shipment_Id")]
        public Shipment Shipment { get; set; } = null!;

        public string? Status { get; set; } // Trạng thái từ GHN (Picking, Delivering...)
        public string? Description { get; set; } // Mô tả chi tiết
        public string? Location { get; set; } // Bưu cục hiện tại
        public DateTime Timestamp { get; set; } = DateTime.Now;
    }
}