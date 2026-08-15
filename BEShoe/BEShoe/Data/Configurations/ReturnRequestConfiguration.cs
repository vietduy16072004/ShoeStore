using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class ReturnRequestConfiguration : IEntityTypeConfiguration<ReturnRequest>
    {
        public void Configure(EntityTypeBuilder<ReturnRequest> builder)
        {
            builder.HasKey(request => request.ReturnRequest_Id);
            builder.Property(request => request.Reason).HasMaxLength(500).IsRequired();
            builder.Property(request => request.CustomerNote).HasMaxLength(1000);
            builder.Property(request => request.AdminNote).HasMaxLength(1000);
            builder.Property(request => request.RefundMethod).HasMaxLength(50);
            builder.Property(request => request.RefundTransactionCode).HasMaxLength(100);
            builder.Property(request => request.RefundAmount).HasPrecision(18, 2);
            builder.HasIndex(request => new { request.User_Id, request.Status });
            builder.HasIndex(request => new { request.Order_Id, request.Status });

            builder.HasOne(request => request.Order)
                .WithMany(order => order.ReturnRequests)
                .HasForeignKey(request => request.Order_Id)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(request => request.User)
                .WithMany(user => user.ReturnRequests)
                .HasForeignKey(request => request.User_Id)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
