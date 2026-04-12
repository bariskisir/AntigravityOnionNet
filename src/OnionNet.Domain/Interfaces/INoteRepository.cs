using OnionNet.Domain.Entities;

namespace OnionNet.Domain.Interfaces
{
    public interface INoteRepository : IRepository<Note>
    {
        Task<IEnumerable<Note>> GetByUserIdAsync(Guid userId);
    }
}
