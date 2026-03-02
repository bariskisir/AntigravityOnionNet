using AntigravityOnionNet.Application.DTOs.Notes;
using AntigravityOnionNet.Application.Interfaces;
using AntigravityOnionNet.API.Protos;
using Grpc.Core;

namespace AntigravityOnionNet.API.GrpcServices
{
    public class NotesGrpcService : NotesGrpc.NotesGrpcBase
    {
        private readonly INoteService _noteService;
        private readonly ILogger<NotesGrpcService> _logger;

        public NotesGrpcService(INoteService noteService, ILogger<NotesGrpcService> logger)
        {
            _noteService = noteService;
            _logger = logger;
        }

        public override async Task<NotesListResponse> GetAll(GetAllNotesRequest request, ServerCallContext context)
        {
            _logger.LogInformation("gRPC GetAll notes for user: {UserId}", request.UserId);

            var userId = Guid.Parse(request.UserId);
            var notes = await _noteService.GetAllByUserIdAsync(userId);

            var response = new NotesListResponse();
            foreach (var note in notes)
            {
                response.Notes.Add(MapToGrpcResponse(note));
            }

            return response;
        }

        public override async Task<NoteItemResponse> GetById(GetNoteByIdRequest request, ServerCallContext context)
        {
            _logger.LogInformation("gRPC GetById note: {NoteId}", request.NoteId);

            var noteId = Guid.Parse(request.NoteId);
            var userId = Guid.Parse(request.UserId);
            var note = await _noteService.GetByIdAsync(noteId, userId);

            if (note == null)
            {
                throw new RpcException(new Status(StatusCode.NotFound, "Note not found."));
            }

            return MapToGrpcResponse(note);
        }

        public override async Task<NoteItemResponse> Create(CreateNoteGrpcRequest request, ServerCallContext context)
        {
            _logger.LogInformation("gRPC Create note for user: {UserId}", request.UserId);

            var userId = Guid.Parse(request.UserId);
            var note = await _noteService.CreateAsync(userId, new CreateNoteRequest
            {
                Title = request.Title,
                Content = request.Content
            });

            return MapToGrpcResponse(note);
        }

        public override async Task<NoteItemResponse> Update(UpdateNoteGrpcRequest request, ServerCallContext context)
        {
            _logger.LogInformation("gRPC Update note: {NoteId}", request.NoteId);

            var noteId = Guid.Parse(request.NoteId);
            var userId = Guid.Parse(request.UserId);
            var note = await _noteService.UpdateAsync(noteId, userId, new UpdateNoteRequest
            {
                Title = request.Title,
                Content = request.Content
            });

            if (note == null)
            {
                throw new RpcException(new Status(StatusCode.NotFound, "Note not found."));
            }

            return MapToGrpcResponse(note);
        }

        public override async Task<DeleteNoteResponse> Delete(DeleteNoteRequest request, ServerCallContext context)
        {
            _logger.LogInformation("gRPC Delete note: {NoteId}", request.NoteId);

            var noteId = Guid.Parse(request.NoteId);
            var userId = Guid.Parse(request.UserId);
            var result = await _noteService.DeleteAsync(noteId, userId);

            if (!result)
            {
                throw new RpcException(new Status(StatusCode.NotFound, "Note not found."));
            }

            return new DeleteNoteResponse { Success = true };
        }

        private static NoteItemResponse MapToGrpcResponse(NoteResponse note)
        {
            return new NoteItemResponse
            {
                Id = note.Id.ToString(),
                Title = note.Title,
                Content = note.Content,
                CreatedAt = note.CreatedAt.ToString("O"),
                UpdatedAt = note.UpdatedAt?.ToString("O") ?? string.Empty
            };
        }
    }
}
