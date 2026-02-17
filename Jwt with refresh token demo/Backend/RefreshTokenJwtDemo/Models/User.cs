using System.ComponentModel.DataAnnotations;

namespace RefreshTokenJwtDemo.Models
{
    public class User
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required, MaxLength(256), EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, MaxLength(256)]
        public string PasswordHash { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? FirstName { get; set; }

        [MaxLength(100)]
        public string? LastName { get; set; }

        [MaxLength(500)]
        public string Roles { get; set; } = "User";

        public bool IsActive { get; set; } = true;
        public bool EmailConfirmed { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastLoginAt { get; set; }
        public int FailedLoginAttempts { get; set; } = 0;
        public DateTime? LockedOutUntil { get; set; }

        public string[] GetRoles() =>
            string.IsNullOrEmpty(Roles)
                ? Array.Empty<string>()
                : Roles.Split(',', StringSplitOptions.RemoveEmptyEntries);

        public void SetRoles(string[] roles) => Roles = string.Join(',', roles);

        public bool IsLockedOut() =>
            LockedOutUntil.HasValue && LockedOutUntil.Value > DateTime.UtcNow;
    }
}

