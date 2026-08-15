using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class RoleConfiguration : IEntityTypeConfiguration<Role>
    {
        public void Configure(EntityTypeBuilder<Role> builder)
        {
            builder.HasKey(r => r.Role_Id);

            // Cấu hình quan hệ với bảng Users (1 Role -> Nhiều User)
            builder.HasMany(r => r.Users)
                .WithOne(u => u.Role)
                .HasForeignKey(u => u.Role_Id)
                .OnDelete(DeleteBehavior.SetNull); // Khi xóa Role, các User thuộc Role đó sẽ chuyển Role_Id thành Null (Tránh xóa nhầm tài khoản nhân viên)

            builder.HasData(
                new Role
                {
                    Role_Id = 1,
                    Role_Name = "Customer",
                    Description = "Khách hàng",
                    IsActive = true
                },
                new Role
                {
                    Role_Id = 2,
                    Role_Name = "Admin",
                    Description = "Quản trị viên",
                    IsActive = true
                });
        }
    }
}
