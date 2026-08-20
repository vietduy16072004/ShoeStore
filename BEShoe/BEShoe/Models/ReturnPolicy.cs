namespace BEShoe.Models
{
    public class ReturnPolicy
    {
        public int ReturnPolicy_Id { get; set; }
        public int ReturnWindowDays { get; set; } = 5;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }
}
