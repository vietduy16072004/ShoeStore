using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
    {
        public void Configure(EntityTypeBuilder<RolePermission> builder)
        {
            // Cấu hình Khóa chính kép (Composite Key)
            builder.HasKey(rp => new { rp.Role_Id, rp.Permission_Id });

            // Cấu hình Khóa ngoại liên kết tới bảng Role
            builder.HasOne(rp => rp.Role)
                .WithMany(r => r.RolePermissions)
                .HasForeignKey(rp => rp.Role_Id)
                .OnDelete(DeleteBehavior.Cascade); // Xóa Role thì tự động xóa quyền của Role đó

            // Cấu hình Khóa ngoại liên kết tới bảng Permission
            builder.HasOne(rp => rp.Permission)
                .WithMany(p => p.RolePermissions)
                .HasForeignKey(rp => rp.Permission_Id)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}