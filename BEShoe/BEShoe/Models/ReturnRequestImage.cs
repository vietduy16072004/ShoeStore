namespace BEShoe.Models
{
    public class ReturnRequestImage
    {
        public long ReturnRequestImage_Id { get; set; }
        public long ReturnRequest_Id { get; set; }
        public string ImagePath { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; } = DateTime.Now;

        public ReturnRequest ReturnRequest { get; set; } = null!;
    }
}
