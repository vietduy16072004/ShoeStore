namespace BEShoe.Models
{
    public class EventDetail
    {
        public int Id { get; set; }

        public int Event_Id { get; set; }
        public DiscountEvent DiscountEvent { get; set; }

        public int Product_ID { get; set; }
        public Product Product { get; set; }

        public bool Status { get; set; } = true;
    }
}
