using System.Security.Claims;
using AntigravityOnionNet.Application.DTOs.Notes;
using AntigravityOnionNet.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AntigravityOnionNet.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotesController : ControllerBase
    {
        private readonly INoteService _noteService;
        private readonly ILogger<NotesController> _logger;

        public NotesController(INoteService noteService, ILogger<NotesController> logger)
        {
            _noteService = noteService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var userId = GetUserId();
            _logger.LogInformation("GetAll notes for user: {UserId}", userId);
            var notes = await _noteService.GetAllByUserIdAsync(userId);
            return Ok(notes);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var userId = GetUserId();
            _logger.LogInformation("GetById note {NoteId} for user: {UserId}", id, userId);
            var note = await _noteService.GetByIdAsync(id, userId);
            if (note == null)
            {
                return NotFound(new { message = "Note not found." });
            }
            return Ok(note);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateNoteRequest request)
        {
            var userId = GetUserId();
            _logger.LogInformation("Create note for user: {UserId}", userId);
            var note = await _noteService.CreateAsync(userId, request);
            return CreatedAtAction(nameof(GetById), new { id = note.Id }, note);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateNoteRequest request)
        {
            var userId = GetUserId();
            _logger.LogInformation("Update note {NoteId} for user: {UserId}", id, userId);
            var note = await _noteService.UpdateAsync(id, userId, request);
            if (note == null)
            {
                return NotFound(new { message = "Note not found." });
            }
            return Ok(note);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var userId = GetUserId();
            _logger.LogInformation("Delete note {NoteId} for user: {UserId}", id, userId);
            var result = await _noteService.DeleteAsync(id, userId);
            if (!result)
            {
                return NotFound(new { message = "Note not found." });
            }
            return NoContent();
        }

        private Guid GetUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
            {
                throw new UnauthorizedAccessException("User ID not found in token.");
            }
            return Guid.Parse(userIdClaim);
        }
    }
}
