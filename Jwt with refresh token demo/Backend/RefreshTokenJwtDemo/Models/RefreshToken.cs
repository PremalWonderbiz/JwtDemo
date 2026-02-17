using System.ComponentModel.DataAnnotations;

namespace RefreshTokenJwtDemo.Models
{
    public class RefreshToken
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(256)]
        public string TokenHash { get; set; } = string.Empty;

        [Required, MaxLength(128)]
        public string UserId { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime ExpiresAt { get; set; }
        public DateTime? UsedAt { get; set; }
        public bool IsRevoked { get; set; } = false;

        [MaxLength(256)]
        public string? DeviceInfo { get; set; }

        [MaxLength(45)]
        public string? IpAddress { get; set; }

        [MaxLength(256)]
        public string? ReplacedByTokenHash { get; set; }

        public bool IsValid() =>
            !IsRevoked && ExpiresAt > DateTime.UtcNow && UsedAt == null;

        public bool IsExpired() => DateTime.UtcNow >= ExpiresAt;
    }
}
