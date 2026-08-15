using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class WarrantyRequestImageConfiguration : IEntityTypeConfiguration<WarrantyRequestImage>
    {
        public void Configure(EntityTypeBuilder<WarrantyRequestImage> builder)
        {
            builder.HasKey(image => image.WarrantyRequestImage_Id);
            builder.Property(image => image.ImagePath).HasMaxLength(500).IsRequired();

            builder.HasOne(image => image.WarrantyRequest)
                .WithMany(request => request.Images)
                .HasForeignKey(image => image.WarrantyRequest_Id)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
