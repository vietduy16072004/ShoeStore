using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class UserVoucherConfiguration : IEntityTypeConfiguration<UserVoucher>
    {
        public void Configure(EntityTypeBuilder<UserVoucher> builder)
        {
            builder.HasKey(userVoucher => userVoucher.UserVoucher_Id);
            builder.HasIndex(userVoucher => new { userVoucher.Voucher_Id, userVoucher.User_Id }).IsUnique();

            builder.HasOne(userVoucher => userVoucher.Voucher)
                .WithMany(voucher => voucher.UserVouchers)
                .HasForeignKey(userVoucher => userVoucher.Voucher_Id)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(userVoucher => userVoucher.User)
                .WithMany()
                .HasForeignKey(userVoucher => userVoucher.User_Id)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
