using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Interfaces;
using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BEShoe.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext _context;

        public UserService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<UserResponseDto>> GetAllAsync()
        {
            return await _context.Users
                .OrderByDescending(u => u.User_Id)
                .Select(u => new UserResponseDto
                {
                    User_Id = u.User_Id,
                    Username = u.Username,
                    Fullname = u.Fullname,
                    Email = u.Email,
                    Phone = u.Phone,
                    DateOfBirth = u.DateOfBirth,
                    Address = u.Address,
                    IsActive = u.IsActive,
                    Role_Id = u.Role_Id,
                    Role = u.Role != null ? u.Role.Role_Name : string.Empty
                }).ToListAsync();
        }

        public async Task<UserResponseDto?> GetByIdAsync(Guid id)
        {
            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.User_Id == id);
            if (user == null) return null;

            return new UserResponseDto
            {
                User_Id = user.User_Id,
                Username = user.Username,
                Fullname = user.Fullname,
                Email = user.Email,
                Phone = user.Phone,
                DateOfBirth = user.DateOfBirth,
                Address = user.Address,
                IsActive = user.IsActive,
                Role_Id = user.Role_Id,
                Role = user.Role?.Role_Name ?? string.Empty
            };
        }

        public async Task<(bool Success, string Message)> CreateAsync(UserCreateDto dto)
        {
            if (await _context.Users.AnyAsync(u => u.Username == dto.Username))
                return (false, "Tên đăng nhập đã tồn tại!");

            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                return (false, "Email này đã được sử dụng!");

            var role = await _context.Roles.FirstOrDefaultAsync(
                item => item.Role_Id == dto.Role_Id && item.IsActive);

            if (role == null)
                return (false, "Vai trò đã chọn không tồn tại hoặc đã ngừng hoạt động!");

            var user = new User
            {
                User_Id = Guid.NewGuid(),
                Username = dto.Username,
                Password = dto.Password,
                Fullname = dto.Fullname,
                Email = dto.Email,
                Phone = dto.Phone,
                DateOfBirth = dto.DateOfBirth,
                Address = dto.Address,
                IsActive = true,
                Role_Id = role.Role_Id,
                Role = role
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return (true, "Thêm tài khoản thành công!");
        }

        public async Task<(bool Success, string Message)> UpdateAsync(Guid id, UserUpdateDto dto)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return (false, "Không tìm thấy người dùng!");

            // Kiểm tra xem Email mới nhập có bị trùng với người khác không
            if (await _context.Users.AnyAsync(u => u.Email == dto.Email && u.User_Id != id))
                return (false, "Email đã được sử dụng bởi tài khoản khác!");

            var role = await _context.Roles.FirstOrDefaultAsync(
                item => item.Role_Id == dto.Role_Id && item.IsActive);

            if (role == null)
                return (false, "Vai trò đã chọn không tồn tại hoặc đã ngừng hoạt động!");

            user.Fullname = dto.Fullname;
            user.Email = dto.Email;
            user.Phone = dto.Phone;
            user.DateOfBirth = dto.DateOfBirth;
            user.Address = dto.Address;
            user.Role_Id = role.Role_Id;
            user.Role = role;

            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            return (true, "Cập nhật tài khoản thành công!");
        }

        public async Task<(bool Success, string Message)> DeactivateAsync(Guid id)
        {
            var user = await _context.Users.FindAsync(id);

            if (user == null) return (false, "Không tìm thấy người dùng!");

            if (!user.IsActive)
                return (false, "Tài khoản này đã bị vô hiệu hóa trước đó.");

            user.IsActive = false;
            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            return (true, "Đã vô hiệu hóa tài khoản thành công.");
        }

        public async Task<(bool Success, string Message)> ActivateAsync(Guid id)
        {
            var user = await _context.Users.FindAsync(id);

            if (user == null) return (false, "Không tìm thấy người dùng!");

            if (user.IsActive)
                return (false, "Tài khoản này đang hoạt động.");

            user.IsActive = true;
            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            return (true, "Đã kích hoạt lại tài khoản thành công.");
        }
    }
}
