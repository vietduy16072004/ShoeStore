namespace BEShoe.DTO
{
    public class ShipmentResponseDto
    {
        public long Shipment_Id { get; set; }
        public long Order_Id { get; set; }
        public string? CustomerName { get; set; }
        public string? CarrierName { get; set; }
        public string? TrackingCode { get; set; }
        public DateTime? ExpectedDeliveryTime { get; set; }
        public decimal ActualShippingFee { get; set; }
    }

    public class ShipmentTrackingDto : ShipmentResponseDto
    {
        public string? OrderAddress { get; set; }
        public string? OrderPhone { get; set; }
        public List<HistoryShippingDto> ShippingLogs { get; set; } = new List<HistoryShippingDto>();
    }

    public class HistoryShippingDto
    {
        public string? Status { get; set; }
        public string? Description { get; set; }
        public string? Location { get; set; }
        public DateTime Timestamp { get; set; }
    }
}