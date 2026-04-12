using OnionNet.Domain.Entities;
using OnionNet.Domain.Interfaces;
using OnionNet.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace OnionNet.Infrastructure.Repositories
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
