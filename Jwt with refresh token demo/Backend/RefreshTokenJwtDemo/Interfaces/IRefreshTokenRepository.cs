using RefreshTokenJwtDemo.Models;

namespace RefreshTokenJwtDemo.Interfaces
{
    public interface IRefreshTokenRepository
    {
        Task<RefreshToken?> GetByHashAsync(string tokenHash);
        Task<List<RefreshToken>> GetByUserIdAsync(string userId);
        Task SaveAsync(RefreshToken token);
        Task UpdateAsync(RefreshToken token);
        Task DeleteAsync(int id);
        Task DeleteExpiredTokensAsync();
        Task RevokeAllUserTokensAsync(string userId);
    }
}
