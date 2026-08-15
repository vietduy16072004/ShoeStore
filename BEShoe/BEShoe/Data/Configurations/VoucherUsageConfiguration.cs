using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class VoucherUsageConfiguration : IEntityTypeConfiguration<VoucherUsage>
    {
        public void Configure(EntityTypeBuilder<VoucherUsage> builder)
        {
            builder.HasKey(usage => usage.VoucherUsage_Id);
            builder.HasIndex(usage => usage.Order_Id).IsUnique();
            builder.Property(usage => usage.DiscountAmount).HasPrecision(18, 2);

            builder.HasOne(usage => usage.Voucher)
                .WithMany(voucher => voucher.VoucherUsages)
                .HasForeignKey(usage => usage.Voucher_Id)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(usage => usage.Order)
                .WithOne(order => order.VoucherUsage)
                .HasForeignKey<VoucherUsage>(usage => usage.Order_Id)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(usage => usage.User)
                .WithMany()
                .HasForeignKey(usage => usage.User_Id)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
