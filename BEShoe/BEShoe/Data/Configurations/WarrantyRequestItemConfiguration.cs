using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class WarrantyRequestItemConfiguration : IEntityTypeConfiguration<WarrantyRequestItem>
    {
        public void Configure(EntityTypeBuilder<WarrantyRequestItem> builder)
        {
            builder.HasKey(item => item.WarrantyRequestItem_Id);
            builder.Property(item => item.AdminNote).HasMaxLength(1000);
            builder.HasIndex(item => new { item.WarrantyRequest_Id, item.OrderDetail_Id }).IsUnique();
            builder.HasCheckConstraint("CK_WarrantyRequestItem_RequestedQuantity", "[RequestedQuantity] > 0");
            builder.HasCheckConstraint("CK_WarrantyRequestItem_ApprovedQuantity", "[ApprovedQuantity] >= 0 AND [ApprovedQuantity] <= [RequestedQuantity]");
            builder.HasCheckConstraint("CK_WarrantyRequestItem_ReplacementQuantity", "[ReplacementQuantity] >= 0 AND [ReplacementQuantity] <= [ApprovedQuantity]");

            builder.HasOne(item => item.WarrantyRequest)
                .WithMany(request => request.Items)
                .HasForeignKey(item => item.WarrantyRequest_Id)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(item => item.OrderDetail)
                .WithMany(orderDetail => orderDetail.WarrantyRequestItems)
                .HasForeignKey(item => item.OrderDetail_Id)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(item => item.ReplacementProductDetail)
                .WithMany()
                .HasForeignKey(item => item.ReplacementProductDetail_Id)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
