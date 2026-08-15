using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.HasKey(u => u.User_Id);
            builder.Property(u => u.IsActive)
                .HasDefaultValue(true)
                .ValueGeneratedNever();
            builder.Property(u => u.MustChangePassword)
                .HasDefaultValue(false)
                .ValueGeneratedNever();
        }
    }
}
