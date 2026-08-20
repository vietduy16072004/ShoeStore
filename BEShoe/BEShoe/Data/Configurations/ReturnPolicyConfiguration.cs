using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class ReturnPolicyConfiguration : IEntityTypeConfiguration<ReturnPolicy>
    {
        public void Configure(EntityTypeBuilder<ReturnPolicy> builder)
        {
            builder.HasKey(policy => policy.ReturnPolicy_Id);
            builder.Property(policy => policy.ReturnWindowDays).HasDefaultValue(5);
            builder.HasCheckConstraint(
                "CK_ReturnPolicy_ReturnWindowDays",
                "[ReturnWindowDays] >= 1 AND [ReturnWindowDays] <= 365");

            builder.HasData(new ReturnPolicy
            {
                ReturnPolicy_Id = 1,
                ReturnWindowDays = 5,
                UpdatedAt = new DateTime(2026, 1, 1)
            });
        }
    }
}
