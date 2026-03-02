using AntigravityOnionNet.Domain.Entities;

namespace AntigravityOnionNet.Domain.Interfaces
{
    public interface INoteRepository : IRepository<Note>
    {
        Task<IEnumerable<Note>> GetByUserIdAsync(Guid userId);
    }
}
