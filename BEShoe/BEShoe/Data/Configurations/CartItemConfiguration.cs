using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
    {
        public void Configure(EntityTypeBuilder<CartItem> builder)
        {
            builder.HasKey(c => c.Cart_Id);

            builder.HasOne(c => c.AppUser)
                .WithMany()
                .HasForeignKey(c => c.User_Id)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(c => c.ProductDetail)
                .WithMany(pd => pd.Carts)
                .HasForeignKey(c => c.ProductDetail_Id)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
