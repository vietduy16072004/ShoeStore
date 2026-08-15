using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class ProductCommentConfiguration : IEntityTypeConfiguration<ProductComment>
    {
        public void Configure(EntityTypeBuilder<ProductComment> builder)
        {
            builder.HasKey(pc => pc.Comment_Id);

            builder.HasOne(pc => pc.AppUser)
                .WithMany(u => u.ProductComments)
                .HasForeignKey(pc => pc.User_Id)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(pc => pc.Product)
                .WithMany(p => p.ProductComments)
                .HasForeignKey(pc => pc.Product_Id)
                .OnDelete(DeleteBehavior.Cascade);

        }
    }
}
