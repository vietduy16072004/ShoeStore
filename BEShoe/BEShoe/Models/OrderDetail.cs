namespace BEShoe.Models
{
    public class OrderDetail
    {
        public int OrderDetail_Id { get; set; }
        public long Order_Id { get; set; }
        public int ProductDetail_Id { get; set; }
        public int Quantity { get; set; }
        public decimal Price { set; get; }
        public Order? Order { get; set; }
        public ProductDetail? ProductDetails { get; set; }
        public ICollection<ReturnRequestItem> ReturnRequestItems { get; set; } = new List<ReturnRequestItem>();
        public ICollection<WarrantyRequestItem> WarrantyRequestItems { get; set; } = new List<WarrantyRequestItem>();
    }
}
