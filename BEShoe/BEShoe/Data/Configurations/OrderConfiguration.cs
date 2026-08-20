using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.HasKey(o => o.Order_Id);

            // Quan hệ User (1) - Order (N)
            builder.HasOne(o => o.AppUser)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.User_Id)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Property(order => order.Subtotal).HasPrecision(18, 2);
            builder.Property(order => order.ShippingFee).HasPrecision(18, 2);
            builder.Property(order => order.VoucherDiscount).HasPrecision(18, 2);
            builder.Property(order => order.Totalprice).HasPrecision(18, 2);
            builder.Property(order => order.VoucherCode).HasMaxLength(50);
            builder.Property(order => order.ReturnWindowDays).HasDefaultValue(5);
            builder.HasCheckConstraint(
                "CK_Order_ReturnWindowDays",
                "[ReturnWindowDays] >= 1 AND [ReturnWindowDays] <= 365");
            builder.Property(order => order.WarrantyMonths).HasDefaultValue(6);
            builder.HasCheckConstraint(
                "CK_Order_WarrantyMonths",
                "[WarrantyMonths] >= 1 AND [WarrantyMonths] <= 12");

            builder.HasOne(order => order.Voucher)
                .WithMany(voucher => voucher.Orders)
                .HasForeignKey(order => order.Voucher_Id)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
