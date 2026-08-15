using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class ReturnRequestItemConfiguration : IEntityTypeConfiguration<ReturnRequestItem>
    {
        public void Configure(EntityTypeBuilder<ReturnRequestItem> builder)
        {
            builder.HasKey(item => item.ReturnRequestItem_Id);
            builder.Property(item => item.AdminNote).HasMaxLength(1000);
            builder.Property(item => item.RefundAmount).HasPrecision(18, 2);
            builder.HasIndex(item => new { item.ReturnRequest_Id, item.OrderDetail_Id }).IsUnique();
            builder.HasCheckConstraint("CK_ReturnRequestItem_RequestedQuantity", "[RequestedQuantity] > 0");
            builder.HasCheckConstraint("CK_ReturnRequestItem_ApprovedQuantity", "[ApprovedQuantity] >= 0 AND [ApprovedQuantity] <= [RequestedQuantity]");
            builder.HasCheckConstraint("CK_ReturnRequestItem_RestockQuantity", "[RestockQuantity] >= 0 AND [RestockQuantity] <= [ApprovedQuantity]");
            builder.HasCheckConstraint("CK_ReturnRequestItem_ReplacementQuantity", "[ReplacementQuantity] >= 0 AND [ReplacementQuantity] <= [ApprovedQuantity]");

            builder.HasOne(item => item.ReturnRequest)
                .WithMany(request => request.Items)
                .HasForeignKey(item => item.ReturnRequest_Id)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(item => item.OrderDetail)
                .WithMany(orderDetail => orderDetail.ReturnRequestItems)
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
