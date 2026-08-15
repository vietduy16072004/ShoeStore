using BEShoe.DTO;

namespace BEShoe.Interfaces
{
    public interface IUserService
    {
        Task<IEnumerable<UserResponseDto>> GetAllAsync();
        Task<UserResponseDto?> GetByIdAsync(Guid id);
        Task<(bool Success, string Message)> CreateAsync(UserCreateDto dto);
        Task<(bool Success, string Message)> UpdateAsync(Guid id, UserUpdateDto dto);
        Task<(bool Success, string Message)> DeactivateAsync(Guid id);
        Task<(bool Success, string Message)> ActivateAsync(Guid id);
    }
}
