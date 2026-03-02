using AntigravityOnionNet.Domain.Entities;
using AntigravityOnionNet.Domain.Interfaces;
using AntigravityOnionNet.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AntigravityOnionNet.Infrastructure.Repositories
{
    public class NoteRepository : Repository<Note>, INoteRepository
    {
        public NoteRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<Note>> GetByUserIdAsync(Guid userId)
        {
            return await _dbSet.Where(n => n.UserId == userId).OrderByDescending(n => n.CreatedAt).ToListAsync();
        }
    }
}
