using BEShoe.DTO;

namespace BEShoe.Interfaces
{
    public interface IAuthService
    {
        Task<(bool Success, string Message, string? Token, string? Role, string? Username, Guid? UserId, string? Fullname, bool MustChangePassword)> LoginAsync(LoginRequestDto dto);
        Task<(bool Success, string Message, string? Token, string? Role, string? Username, Guid? UserId, string? Fullname, bool MustChangePassword)> LoginWithGoogleAsync(GoogleLoginRequestDto dto);
        Task<(bool Success, string Message)> RegisterAsync(RegisterRequestDto dto);
        Task<(bool Success, string Message)> ForgotPasswordAsync(ForgotPasswordDto dto);
        Task<UserProfileResponseDto?> GetProfileAsync(Guid userId);
        Task<(bool Success, string Message)> EditProfileAsync(Guid userId, UpdateProfileDto dto);
        Task<(bool Success, string Message)> ChangePasswordAsync(Guid userId, ChangePasswordDto dto);
    }
}
