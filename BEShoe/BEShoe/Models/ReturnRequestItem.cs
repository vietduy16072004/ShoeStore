using BEShoe.Enums;

namespace BEShoe.Models
{
    public class ReturnRequestItem
    {
        public long ReturnRequestItem_Id { get; set; }
        public long ReturnRequest_Id { get; set; }
        public int OrderDetail_Id { get; set; }
        public int RequestedQuantity { get; set; }
        public int ApprovedQuantity { get; set; }
        public int RestockQuantity { get; set; }
        public decimal RefundAmount { get; set; }
        public ReturnStatus Status { get; set; } = ReturnStatus.Requested;
        public ReturnResolution Resolution { get; set; } = ReturnResolution.None;
        public string? AdminNote { get; set; }
        public bool StockRestored { get; set; }
        public int? ReplacementProductDetail_Id { get; set; }
        public int ReplacementQuantity { get; set; }
        public bool ReplacementStockDeducted { get; set; }

        public ReturnRequest ReturnRequest { get; set; } = null!;
        public OrderDetail OrderDetail { get; set; } = null!;
        public ProductDetail? ReplacementProductDetail { get; set; }
    }
}
