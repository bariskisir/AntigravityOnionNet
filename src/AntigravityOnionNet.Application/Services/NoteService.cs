using AntigravityOnionNet.Application.DTOs.Notes;
using AntigravityOnionNet.Application.Interfaces;
using AntigravityOnionNet.Domain.Entities;
using AntigravityOnionNet.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace AntigravityOnionNet.Application.Services
{
    public class NoteService : INoteService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<NoteService> _logger;

        public NoteService(IUnitOfWork unitOfWork, ILogger<NoteService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<IEnumerable<NoteResponse>> GetAllByUserIdAsync(Guid userId)
        {
            _logger.LogInformation("Fetching all notes for user: {UserId}", userId);

            var notes = await _unitOfWork.Notes.GetByUserIdAsync(userId);
            return notes.Select(n => MapToResponse(n));
        }

        public async Task<NoteResponse?> GetByIdAsync(Guid noteId, Guid userId)
        {
            _logger.LogInformation("Fetching note {NoteId} for user {UserId}", noteId, userId);

            var note = await _unitOfWork.Notes.GetByIdAsync(noteId);
            if (note == null || note.UserId != userId)
            {
                _logger.LogWarning("Note {NoteId} not found or does not belong to user {UserId}", noteId, userId);
                return null;
            }

            return MapToResponse(note);
        }

        public async Task<NoteResponse> CreateAsync(Guid userId, CreateNoteRequest request)
        {
            _logger.LogInformation("Creating note for user: {UserId}", userId);

            var note = new Note
            {
                Id = Guid.NewGuid(),
                Title = request.Title,
                Content = request.Content,
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Notes.AddAsync(note);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Note {NoteId} created for user {UserId}", note.Id, userId);

            return MapToResponse(note);
        }

        public async Task<NoteResponse?> UpdateAsync(Guid noteId, Guid userId, UpdateNoteRequest request)
        {
            _logger.LogInformation("Updating note {NoteId} for user {UserId}", noteId, userId);

            var note = await _unitOfWork.Notes.GetByIdAsync(noteId);
            if (note == null || note.UserId != userId)
            {
                _logger.LogWarning("Note {NoteId} not found or does not belong to user {UserId}", noteId, userId);
                return null;
            }

            note.Title = request.Title;
            note.Content = request.Content;
            note.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Notes.Update(note);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Note {NoteId} updated successfully", noteId);

            return MapToResponse(note);
        }

        public async Task<bool> DeleteAsync(Guid noteId, Guid userId)
        {
            _logger.LogInformation("Soft deleting note {NoteId} for user {UserId}", noteId, userId);

            var note = await _unitOfWork.Notes.GetByIdAsync(noteId);
            if (note == null || note.UserId != userId)
            {
                _logger.LogWarning("Note {NoteId} not found or does not belong to user {UserId}", noteId, userId);
                return false;
            }

            _unitOfWork.Notes.SoftDelete(note);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Note {NoteId} soft deleted", noteId);

            return true;
        }

        private static NoteResponse MapToResponse(Note note)
        {
            return new NoteResponse
            {
                Id = note.Id,
                Title = note.Title,
                Content = note.Content,
                CreatedAt = note.CreatedAt,
                UpdatedAt = note.UpdatedAt
            };
        }
    }
}
