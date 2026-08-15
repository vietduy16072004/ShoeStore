namespace BEShoe.Models
{
    public class WarrantyPolicy
    {
        public int WarrantyPolicy_Id { get; set; }
        public int WarrantyMonths { get; set; } = 6;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }
}
