using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
    {
        public void Configure(EntityTypeBuilder<Shipment> builder)
        {
            builder.HasKey(s => s.Shipment_Id);

            builder.HasOne(s => s.Order)
                .WithOne(o => o.Shipment)
                .HasForeignKey<Shipment>(s => s.Order_Id)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(s => s.Carrier)
                .WithMany()
                .HasForeignKey(s => s.Carrier_Id)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
