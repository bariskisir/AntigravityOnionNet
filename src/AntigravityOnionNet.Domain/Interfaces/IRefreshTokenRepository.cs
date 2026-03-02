using AntigravityOnionNet.Domain.Entities;

namespace AntigravityOnionNet.Domain.Interfaces
{
    public interface IRefreshTokenRepository : IRepository<RefreshToken>
    {
        Task<IEnumerable<RefreshToken>> GetActiveTokensByUserIdAsync(Guid userId);
    }
}
