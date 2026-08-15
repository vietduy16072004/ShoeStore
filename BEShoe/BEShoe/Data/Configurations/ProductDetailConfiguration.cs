using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class ProductDetailConfiguration : IEntityTypeConfiguration<ProductDetail>
    {
        public void Configure(EntityTypeBuilder<ProductDetail> builder)
        {
            builder.HasKey(pd => pd.ProductDetail_Id);

            builder.HasOne(pd => pd.Product)
                .WithMany(p => p.ProductDetails)
                .HasForeignKey(pd => pd.Product_Id)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(pd => pd.Size)
                .WithMany(s => s.ProductDetails)
                .HasForeignKey(pd => pd.Size_Id);

            builder.HasOne(pd => pd.Variant)
                .WithMany(v => v.ProductDetails)
                .HasForeignKey(pd => pd.Variants_Id);
        }
    }
}
