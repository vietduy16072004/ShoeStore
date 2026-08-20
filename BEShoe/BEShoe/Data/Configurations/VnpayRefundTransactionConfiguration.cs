using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class VnpayRefundTransactionConfiguration : IEntityTypeConfiguration<VnpayRefundTransaction>
    {
        public void Configure(EntityTypeBuilder<VnpayRefundTransaction> builder)
        {
            builder.HasKey(refund => refund.VnpayRefundTransaction_Id);
            builder.HasIndex(refund => refund.RequestId).IsUnique();
            builder.HasIndex(refund => refund.Order_Id);

            builder.Property(refund => refund.RequestId).HasMaxLength(32).IsRequired();
            builder.Property(refund => refund.MerchantTransactionReference).HasMaxLength(100).IsRequired();
            builder.Property(refund => refund.VnpayPaymentTransactionNo).HasMaxLength(15).IsRequired();
            builder.Property(refund => refund.VnpayRefundTransactionNo).HasMaxLength(15);
            builder.Property(refund => refund.Amount).HasPrecision(18, 2);
            builder.Property(refund => refund.TransactionType).HasMaxLength(2).IsRequired();
            builder.Property(refund => refund.ResponseCode).HasMaxLength(2);
            builder.Property(refund => refund.TransactionStatus).HasMaxLength(2);
            builder.Property(refund => refund.ResponseMessage).HasMaxLength(500);
            builder.Property(refund => refund.CreatedBy).HasMaxLength(245).IsRequired();

            builder.HasOne(refund => refund.Order)
                .WithMany(order => order.VnpayRefundTransactions)
                .HasForeignKey(refund => refund.Order_Id)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
