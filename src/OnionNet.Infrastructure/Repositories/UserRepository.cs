using OnionNet.Domain.Entities;
using OnionNet.Domain.Interfaces;
using OnionNet.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace OnionNet.Infrastructure.Repositories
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
