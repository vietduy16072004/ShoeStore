using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class WarrantyRequestConfiguration : IEntityTypeConfiguration<WarrantyRequest>
    {
        public void Configure(EntityTypeBuilder<WarrantyRequest> builder)
        {
            builder.HasKey(request => request.WarrantyRequest_Id);
            builder.Property(request => request.Reason).HasMaxLength(500).IsRequired();
            builder.Property(request => request.CustomerNote).HasMaxLength(1000);
            builder.Property(request => request.AdminNote).HasMaxLength(1000);
            builder.HasIndex(request => new { request.User_Id, request.Status });
            builder.HasIndex(request => new { request.Order_Id, request.Status });

            builder.HasOne(request => request.Order)
                .WithMany(order => order.WarrantyRequests)
                .HasForeignKey(request => request.Order_Id)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(request => request.User)
                .WithMany(user => user.WarrantyRequests)
                .HasForeignKey(request => request.User_Id)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
