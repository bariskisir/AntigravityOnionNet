using AntigravityOnionNet.Application.DTOs.Notes;

namespace AntigravityOnionNet.Application.Interfaces
{
    /// <summary>
    /// Provides CRUD operations for user notes.
    /// All operations are scoped to the authenticated user, ensuring
    /// that users can only access and modify their own notes.
    /// Deletion is performed as a soft delete (IsDeleted = true).
    /// </summary>
    public interface INoteService
    {
        /// <summary>
        /// Retrieves all non-deleted notes belonging to the specified user,
        /// ordered by creation date (newest first).
        /// </summary>
        /// <param name="userId">The ID of the user whose notes to retrieve.</param>
        /// <returns>A collection of <see cref="NoteResponse"/> objects.</returns>
        Task<IEnumerable<NoteResponse>> GetAllByUserIdAsync(Guid userId);

        /// <summary>
        /// Retrieves a specific note by its ID, only if it belongs to the specified user.
        /// Returns null if the note does not exist or belongs to another user.
        /// </summary>
        /// <param name="noteId">The ID of the note to retrieve.</param>
        /// <param name="userId">The ID of the authenticated user.</param>
        /// <returns>A <see cref="NoteResponse"/> if found, or null if not found or unauthorized.</returns>
        Task<NoteResponse?> GetByIdAsync(Guid noteId, Guid userId);

        /// <summary>
        /// Creates a new note for the specified user with the given title and content.
        /// A new GUID is generated as the note ID, and CreatedAt is set to the current UTC time.
        /// </summary>
        /// <param name="userId">The ID of the user creating the note.</param>
        /// <param name="request">The note creation request containing title and content.</param>
        /// <returns>A <see cref="NoteResponse"/> representing the newly created note.</returns>
        Task<NoteResponse> CreateAsync(Guid userId, CreateNoteRequest request);

        /// <summary>
        /// Updates the title and content of an existing note.
        /// Only the note owner can update the note. Returns null if the note
        /// does not exist or belongs to another user.
        /// </summary>
        /// <param name="noteId">The ID of the note to update.</param>
        /// <param name="userId">The ID of the authenticated user.</param>
        /// <param name="request">The update request containing the new title and content.</param>
        /// <returns>A <see cref="NoteResponse"/> if updated, or null if not found or unauthorized.</returns>
        Task<NoteResponse?> UpdateAsync(Guid noteId, Guid userId, UpdateNoteRequest request);

        /// <summary>
        /// Performs a soft delete on a note by setting IsDeleted to true.
        /// The note remains in the database but is excluded from all queries
        /// due to the global query filter. Only the note owner can delete it.
        /// </summary>
        /// <param name="noteId">The ID of the note to soft-delete.</param>
        /// <param name="userId">The ID of the authenticated user.</param>
        /// <returns>True if the note was found and soft-deleted; false if not found or unauthorized.</returns>
        Task<bool> DeleteAsync(Guid noteId, Guid userId);
    }
}
