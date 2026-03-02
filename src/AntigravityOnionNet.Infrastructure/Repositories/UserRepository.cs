using AntigravityOnionNet.Domain.Entities;
using AntigravityOnionNet.Domain.Interfaces;
using AntigravityOnionNet.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AntigravityOnionNet.Infrastructure.Repositories
{
    public class UserRepository : Repository<User>, IUserRepository
    {
        public UserRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<User?> GetByUsernameAsync(string username)
        {
            return await _dbSet.FirstOrDefaultAsync(u => u.Username == username);
        }
    }
}
