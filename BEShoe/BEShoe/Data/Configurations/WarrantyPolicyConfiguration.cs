using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class WarrantyPolicyConfiguration : IEntityTypeConfiguration<WarrantyPolicy>
    {
        public void Configure(EntityTypeBuilder<WarrantyPolicy> builder)
        {
            builder.HasKey(policy => policy.WarrantyPolicy_Id);
            builder.Property(policy => policy.WarrantyMonths).HasDefaultValue(6);
            builder.HasCheckConstraint(
                "CK_WarrantyPolicy_WarrantyMonths",
                "[WarrantyMonths] >= 1 AND [WarrantyMonths] <= 12");

            builder.HasData(new WarrantyPolicy
            {
                WarrantyPolicy_Id = 1,
                WarrantyMonths = 6,
                UpdatedAt = new DateTime(2026, 1, 1)
            });
        }
    }
}
