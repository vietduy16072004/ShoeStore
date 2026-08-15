using System;
using System.ComponentModel.DataAnnotations;

namespace BEShoe.DTO
{
    // DTO để trả về danh sách/chi tiết (Tuyệt đối không chứa Password)
    public class UserResponseDto
    {
        public Guid User_Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Fullname { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Address { get; set; }
        public bool IsActive { get; set; }
        public int? Role_Id { get; set; }
        public string Role { get; set; } = string.Empty;
    }

    // DTO dùng khi Admin thêm người dùng mới
    public class UserCreateDto
    {
        [Required(ErrorMessage = "Tên đăng nhập là bắt buộc")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mật khẩu là bắt buộc")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Họ tên là bắt buộc")]
        public string Fullname { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email là bắt buộc")]
        [EmailAddress(ErrorMessage = "Định dạng Email không hợp lệ")]
        public string Email { get; set; } = string.Empty;

        public string? Phone { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Address { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn vai trò hợp lệ")]
        public int Role_Id { get; set; }
    }

    // DTO dùng khi Admin sửa thông tin người dùng (Không cho sửa Username và Password ở đây)
    public class UserUpdateDto
    {
        [Required(ErrorMessage = "Họ tên là bắt buộc")]
        public string Fullname { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email là bắt buộc")]
        [EmailAddress(ErrorMessage = "Định dạng Email không hợp lệ")]
        public string Email { get; set; } = string.Empty;

        public string? Phone { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Address { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn vai trò hợp lệ")]
        public int Role_Id { get; set; }
    }
}
