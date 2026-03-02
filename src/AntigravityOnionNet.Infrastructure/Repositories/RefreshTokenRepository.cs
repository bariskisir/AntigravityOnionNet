using AntigravityOnionNet.Domain.Entities;
using AntigravityOnionNet.Domain.Interfaces;
using AntigravityOnionNet.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AntigravityOnionNet.Infrastructure.Repositories
{
    public class RefreshTokenRepository : Repository<RefreshToken>, IRefreshTokenRepository
    {
        public RefreshTokenRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<RefreshToken>> GetActiveTokensByUserIdAsync(Guid userId)
        {
            return await _dbSet
                .Where(t => t.UserId == userId && !t.IsRevoked && t.ExpiresAt > DateTime.UtcNow)
                .ToListAsync();
        }
    }
}
