using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class VnpayCheckoutSessionConfiguration : IEntityTypeConfiguration<VnpayCheckoutSession>
    {
        public void Configure(EntityTypeBuilder<VnpayCheckoutSession> builder)
        {
            builder.HasKey(session => session.VnpayCheckoutSession_Id);

            builder.HasIndex(session => session.PaymentId).IsUnique();
            builder.HasIndex(session => session.TransactionNo);
            builder.Property(session => session.TransactionDate).HasMaxLength(14).IsRequired();

            builder.Property(session => session.CheckoutMode).HasMaxLength(20).IsRequired();
            builder.Property(session => session.Fullname).HasMaxLength(200).IsRequired();
            builder.Property(session => session.PhoneNumber).HasMaxLength(20).IsRequired();
            builder.Property(session => session.Email).HasMaxLength(256).IsRequired();
            builder.Property(session => session.Address).HasMaxLength(500).IsRequired();
            builder.Property(session => session.WardCode).HasMaxLength(50).IsRequired();
            builder.Property(session => session.ItemsJson).IsRequired();
            builder.Property(session => session.Totalprice).HasPrecision(18, 2);
            builder.Property(session => session.ShippingFee).HasPrecision(18, 2);
            builder.Property(session => session.Subtotal).HasPrecision(18, 2);
            builder.Property(session => session.VoucherDiscount).HasPrecision(18, 2);
            builder.Property(session => session.VoucherCode).HasMaxLength(50);

            builder.HasOne(session => session.Voucher)
                .WithMany()
                .HasForeignKey(session => session.Voucher_Id)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
