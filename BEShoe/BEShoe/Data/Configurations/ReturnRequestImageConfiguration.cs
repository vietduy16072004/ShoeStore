using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class ReturnRequestImageConfiguration : IEntityTypeConfiguration<ReturnRequestImage>
    {
        public void Configure(EntityTypeBuilder<ReturnRequestImage> builder)
        {
            builder.HasKey(image => image.ReturnRequestImage_Id);
            builder.Property(image => image.ImagePath).HasMaxLength(500).IsRequired();

            builder.HasOne(image => image.ReturnRequest)
                .WithMany(request => request.Images)
                .HasForeignKey(image => image.ReturnRequest_Id)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
