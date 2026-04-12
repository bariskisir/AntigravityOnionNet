using OnionNet.Domain.Entities;

namespace OnionNet.Domain.Interfaces
{
    public interface IRefreshTokenRepository : IRepository<RefreshToken>
    {
        Task<IEnumerable<RefreshToken>> GetActiveTokensByUserIdAsync(Guid userId);
    }
}
