using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class VoucherConfiguration : IEntityTypeConfiguration<Voucher>
    {
        public void Configure(EntityTypeBuilder<Voucher> builder)
        {
            builder.HasKey(voucher => voucher.Voucher_Id);
            builder.HasIndex(voucher => voucher.Code).IsUnique();

            builder.Property(voucher => voucher.Code).HasMaxLength(50).IsRequired();
            builder.Property(voucher => voucher.Name).HasMaxLength(200).IsRequired();
            builder.Property(voucher => voucher.Description).HasMaxLength(1000);
            builder.Property(voucher => voucher.DiscountValue).HasPrecision(18, 2);
            builder.Property(voucher => voucher.MaxDiscountAmount).HasPrecision(18, 2);
            builder.Property(voucher => voucher.MinOrderValue).HasPrecision(18, 2);
        }
    }
}
