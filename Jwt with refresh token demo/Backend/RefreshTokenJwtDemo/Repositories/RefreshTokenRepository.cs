using Microsoft.EntityFrameworkCore;
using RefreshTokenJwtDemo.Data;
using RefreshTokenJwtDemo.Interfaces;
using RefreshTokenJwtDemo.Models;

namespace RefreshTokenJwtDemo.Repositories
{
    public class RefreshTokenRepository : IRefreshTokenRepository
    {
        private readonly ApplicationDbContext _context;

        public RefreshTokenRepository(ApplicationDbContext context) => _context = context;

        public async Task<RefreshToken?> GetByHashAsync(string tokenHash) =>
            await _context.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash);

        public async Task<List<RefreshToken>> GetByUserIdAsync(string userId) =>
            await _context.RefreshTokens.Where(t => t.UserId == userId).OrderByDescending(t => t.CreatedAt).ToListAsync();

        public async Task SaveAsync(RefreshToken token)
        {
            _context.RefreshTokens.Add(token);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(RefreshToken token)
        {
            _context.RefreshTokens.Update(token);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var token = await _context.RefreshTokens.FindAsync(id);
            if (token != null)
            {
                _context.RefreshTokens.Remove(token);
                await _context.SaveChangesAsync();
            }
        }

        public async Task DeleteExpiredTokensAsync()
        {
            var expiredTokens = await _context.RefreshTokens
                .Where(t => t.ExpiresAt < DateTime.UtcNow || t.IsRevoked)
                .ToListAsync();
            _context.RefreshTokens.RemoveRange(expiredTokens);
            await _context.SaveChangesAsync();
        }

        public async Task RevokeAllUserTokensAsync(string userId)
        {
            var tokens = await _context.RefreshTokens.Where(t => t.UserId == userId && !t.IsRevoked).ToListAsync();
            foreach (var token in tokens) token.IsRevoked = true;
            await _context.SaveChangesAsync();
        }
    }
}
