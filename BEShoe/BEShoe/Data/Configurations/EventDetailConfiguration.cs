using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class EventDetailConfiguration : IEntityTypeConfiguration<EventDetail>
    {
        public void Configure(EntityTypeBuilder<EventDetail> builder)
        {
            builder.HasKey(ed => ed.Id);

            builder.HasOne(ed => ed.DiscountEvent)
                .WithMany(de => de.EventDetails)
                .HasForeignKey(ed => ed.Event_Id)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(ed => ed.Product)
                .WithMany()
                .HasForeignKey(ed => ed.Product_ID)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
