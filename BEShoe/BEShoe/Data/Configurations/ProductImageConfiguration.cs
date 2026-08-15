using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
    {
        public void Configure(EntityTypeBuilder<ProductImage> builder)
        {
            builder.HasKey(pi => pi.ProductImage_Id);
            builder.Ignore(pi => pi.ImageUrl);

            builder.HasOne(pi => pi.ProductDetail)
                .WithMany(pd => pd.ProductImages)
                .HasForeignKey(pi => pi.ProductDetail_Id)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
