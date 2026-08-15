using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BEShoe.Models
{
    public class Shipment
    {
        [Key]
        public long Shipment_Id { get; set; } // Primary Key

        public long Order_Id { get; set; } // Foreign Key to Order
        [ForeignKey("Order_Id")]
        public Order Order { get; set; } = null!;

        public int Carrier_Id { get; set; } // Foreign Key to Carrier
        [ForeignKey("Carrier_Id")]
        public Carrier Carrier { get; set; } = null!;

        public string? TrackingCode { get; set; } // Mã vận đơn GHN trả về
        public DateTime? ExpectedDeliveryTime { get; set; } // Thời gian giao dự kiến
        public decimal ActualShippingFee { get; set; } // Phí ship thực tế trả cho GHN

        // Navigation Log
        public List<HistoryShipping>? ShippingLogs { get; set; }
    }
}