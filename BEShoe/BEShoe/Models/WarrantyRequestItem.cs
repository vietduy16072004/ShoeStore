using BEShoe.Enums;

namespace BEShoe.Models
{
    public class WarrantyRequestItem
    {
        public long WarrantyRequestItem_Id { get; set; }
        public long WarrantyRequest_Id { get; set; }
        public int OrderDetail_Id { get; set; }
        public int RequestedQuantity { get; set; }
        public int ApprovedQuantity { get; set; }
        public WarrantyStatus Status { get; set; } = WarrantyStatus.Requested;
        public WarrantyResolution Resolution { get; set; } = WarrantyResolution.None;
        public string? AdminNote { get; set; }
        public int? ReplacementProductDetail_Id { get; set; }
        public int ReplacementQuantity { get; set; }
        public bool ReplacementStockDeducted { get; set; }

        public WarrantyRequest WarrantyRequest { get; set; } = null!;
        public OrderDetail OrderDetail { get; set; } = null!;
        public ProductDetail? ReplacementProductDetail { get; set; }
    }
}
