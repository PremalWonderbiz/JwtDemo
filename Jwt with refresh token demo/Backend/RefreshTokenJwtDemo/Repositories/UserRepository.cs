using Microsoft.EntityFrameworkCore;
using RefreshTokenJwtDemo.Data;
using RefreshTokenJwtDemo.Dtos;
using RefreshTokenJwtDemo.Interfaces;
using RefreshTokenJwtDemo.Models;
using RefreshTokenJwtDemo.Services;

namespace RefreshTokenJwtDemo.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordService _passwordService;
        private readonly ILogger<UserRepository> _logger;
        private const int MaxFailedAttempts = 5;
        private const int LockoutMinutes = 15;

        public UserRepository(ApplicationDbContext context, PasswordService passwordService, ILogger<UserRepository> logger)
        {
            _context = context;
            _passwordService = passwordService;
            _logger = logger;
        }

        public async Task<UserDto?> ValidateCredentialsAsync(string email, string password)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());
            if (user == null || user.IsLockedOut() || !user.IsActive) return null;

            if (!_passwordService.VerifyPassword(password, user.PasswordHash))
            {
                await HandleFailedLoginAsync(user);
                return null;
            }

            await HandleSuccessfulLoginAsync(user);
            return MapToDto(user);
        }

        public async Task<UserDto?> GetByIdAsync(string userId)
        {
            var user = await _context.Users.FindAsync(userId);
            return user != null ? MapToDto(user) : null;
        }

        public async Task<UserDto?> GetByEmailAsync(string email)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());
            return user != null ? MapToDto(user) : null;
        }

        public async Task<UserDto?> CreateUserAsync(string email, string password, string? firstName = null, string? lastName = null, string[]? roles = null)
        {
            if (await _context.Users.AnyAsync(u => u.Email.ToLower() == email.ToLower()))
                return null;

            var (isValid, errorMessage) = _passwordService.ValidatePasswordStrength(password);
            if (!isValid) return null;

            var user = new User
            {
                Email = email.ToLower(),
                PasswordHash = _passwordService.HashPassword(password),
                FirstName = firstName,
                LastName = lastName
            };

            if (roles != null && roles.Length > 0)
                user.SetRoles(roles);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            _logger.LogInformation("User created: {UserId} - {Email}", user.Id, user.Email);
            return MapToDto(user);
        }

        public async Task<bool> UpdatePasswordAsync(string userId, string currentPassword, string newPassword)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null || !_passwordService.VerifyPassword(currentPassword, user.PasswordHash))
                return false;

            var (isValid, _) = _passwordService.ValidatePasswordStrength(newPassword);
            if (!isValid) return false;

            user.PasswordHash = _passwordService.HashPassword(newPassword);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateUserRolesAsync(string userId, string[] roles)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return false;
            user.SetRoles(roles);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeactivateUserAsync(string userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return false;
            user.IsActive = false;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UnlockAccountAsync(string userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return false;
            user.FailedLoginAttempts = 0;
            user.LockedOutUntil = null;
            await _context.SaveChangesAsync();
            return true;
        }

        private async Task HandleFailedLoginAsync(User user)
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= MaxFailedAttempts)
                user.LockedOutUntil = DateTime.UtcNow.AddMinutes(LockoutMinutes);
            await _context.SaveChangesAsync();
        }

        private async Task HandleSuccessfulLoginAsync(User user)
        {
            user.FailedLoginAttempts = 0;
            user.LockedOutUntil = null;
            user.LastLoginAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        private UserDto MapToDto(User user) => new UserDto
        {
            Id = user.Id,
            Email = user.Email,
            Roles = user.GetRoles(),
            FirstName = user.FirstName,
            LastName = user.LastName
        };
    }
}
