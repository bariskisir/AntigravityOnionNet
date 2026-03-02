using AntigravityOnionNet.Domain.Entities;

namespace AntigravityOnionNet.Domain.Interfaces
{
    public interface IUserRepository : IRepository<User>
    {
        Task<User?> GetByUsernameAsync(string username);
    }
}
