namespace BEShoe.Models
{
    public class WarrantyRequestImage
    {
        public long WarrantyRequestImage_Id { get; set; }
        public long WarrantyRequest_Id { get; set; }
        public string ImagePath { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; } = DateTime.Now;

        public WarrantyRequest WarrantyRequest { get; set; } = null!;
    }
}
