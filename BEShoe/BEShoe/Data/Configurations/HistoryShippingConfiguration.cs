using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class HistoryShippingConfiguration : IEntityTypeConfiguration<HistoryShipping>
    {
        public void Configure(EntityTypeBuilder<HistoryShipping> builder)
        {
            builder.HasKey(h => h.Id);

            builder.HasOne(h => h.Shipment)
                .WithMany(s => s.ShippingLogs)
                .HasForeignKey(h => h.Shipment_Id)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
