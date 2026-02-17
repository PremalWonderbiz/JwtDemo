using RefreshTokenJwtDemo.Dtos;

namespace RefreshTokenJwtDemo.Interfaces
{
    public interface IUserRepository
    {
        Task<UserDto?> ValidateCredentialsAsync(string email, string password);
        Task<UserDto?> GetByIdAsync(string userId);
        Task<UserDto?> GetByEmailAsync(string email);
        Task<UserDto?> CreateUserAsync(string email, string password, string? firstName = null, string? lastName = null, string[]? roles = null);
        Task<bool> UpdatePasswordAsync(string userId, string currentPassword, string newPassword);
        Task<bool> UpdateUserRolesAsync(string userId, string[] roles);
        Task<bool> DeactivateUserAsync(string userId);
        Task<bool> UnlockAccountAsync(string userId);
    }
}
