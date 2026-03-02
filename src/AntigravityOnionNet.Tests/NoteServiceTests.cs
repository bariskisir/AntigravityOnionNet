using AntigravityOnionNet.Application.DTOs.Notes;
using AntigravityOnionNet.Application.Services;
using AntigravityOnionNet.Domain.Entities;
using AntigravityOnionNet.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Moq;

namespace AntigravityOnionNet.Tests
{
    public class NoteServiceTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly Mock<INoteRepository> _noteRepoMock;
        private readonly Mock<ILogger<NoteService>> _loggerMock;
        private readonly NoteService _noteService;
        private readonly Guid _userId = Guid.NewGuid();

        public NoteServiceTests()
        {
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _noteRepoMock = new Mock<INoteRepository>();
            _loggerMock = new Mock<ILogger<NoteService>>();

            _unitOfWorkMock.Setup(u => u.Notes).Returns(_noteRepoMock.Object);

            _noteService = new NoteService(_unitOfWorkMock.Object, _loggerMock.Object);
        }

        [Fact]
        public async Task GetAllByUserIdAsync_ShouldReturnUserNotes()
        {
            // Arrange
            var notes = new List<Note>
            {
                new Note { Id = Guid.NewGuid(), Title = "Note 1", Content = "Content 1", UserId = _userId, CreatedAt = DateTime.UtcNow },
                new Note { Id = Guid.NewGuid(), Title = "Note 2", Content = "Content 2", UserId = _userId, CreatedAt = DateTime.UtcNow }
            };
            _noteRepoMock.Setup(r => r.GetByUserIdAsync(_userId)).ReturnsAsync(notes);

            // Act
            var result = (await _noteService.GetAllByUserIdAsync(_userId)).ToList();

            // Assert
            Assert.Equal(2, result.Count);
            Assert.Equal("Note 1", result[0].Title);
            Assert.Equal("Note 2", result[1].Title);
        }

        [Fact]
        public async Task GetAllByUserIdAsync_WithNoNotes_ShouldReturnEmptyList()
        {
            // Arrange
            _noteRepoMock.Setup(r => r.GetByUserIdAsync(_userId)).ReturnsAsync(new List<Note>());

            // Act
            var result = (await _noteService.GetAllByUserIdAsync(_userId)).ToList();

            // Assert
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetByIdAsync_WithValidNoteAndUser_ShouldReturnNote()
        {
            // Arrange
            var noteId = Guid.NewGuid();
            var note = new Note
            {
                Id = noteId,
                Title = "Test Note",
                Content = "Test Content",
                UserId = _userId,
                CreatedAt = DateTime.UtcNow
            };
            _noteRepoMock.Setup(r => r.GetByIdAsync(noteId)).ReturnsAsync(note);

            // Act
            var result = await _noteService.GetByIdAsync(noteId, _userId);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Test Note", result!.Title);
            Assert.Equal("Test Content", result.Content);
        }

        [Fact]
        public async Task GetByIdAsync_WithNonExistentNote_ShouldReturnNull()
        {
            // Arrange
            var noteId = Guid.NewGuid();
            _noteRepoMock.Setup(r => r.GetByIdAsync(noteId)).ReturnsAsync((Note?)null);

            // Act
            var result = await _noteService.GetByIdAsync(noteId, _userId);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task GetByIdAsync_WithDifferentUserId_ShouldReturnNull()
        {
            // Arrange
            var noteId = Guid.NewGuid();
            var note = new Note
            {
                Id = noteId,
                Title = "Other User Note",
                Content = "Content",
                UserId = Guid.NewGuid(), // Different user
                CreatedAt = DateTime.UtcNow
            };
            _noteRepoMock.Setup(r => r.GetByIdAsync(noteId)).ReturnsAsync(note);

            // Act
            var result = await _noteService.GetByIdAsync(noteId, _userId);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task CreateAsync_ShouldCreateAndReturnNote()
        {
            // Arrange
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);
            var request = new CreateNoteRequest { Title = "New Note", Content = "New Content" };

            // Act
            var result = await _noteService.CreateAsync(_userId, request);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("New Note", result.Title);
            Assert.Equal("New Content", result.Content);
            Assert.NotEqual(Guid.Empty, result.Id);
            _noteRepoMock.Verify(r => r.AddAsync(It.Is<Note>(n =>
                n.Title == "New Note" &&
                n.Content == "New Content" &&
                n.UserId == _userId
            )), Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_WithValidNoteAndUser_ShouldUpdateAndReturn()
        {
            // Arrange
            var noteId = Guid.NewGuid();
            var existingNote = new Note
            {
                Id = noteId,
                Title = "Old Title",
                Content = "Old Content",
                UserId = _userId,
                CreatedAt = DateTime.UtcNow
            };
            _noteRepoMock.Setup(r => r.GetByIdAsync(noteId)).ReturnsAsync(existingNote);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

            var request = new UpdateNoteRequest { Title = "Updated Title", Content = "Updated Content" };

            // Act
            var result = await _noteService.UpdateAsync(noteId, _userId, request);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Updated Title", result!.Title);
            Assert.Equal("Updated Content", result.Content);
            Assert.NotNull(result.UpdatedAt);
            _noteRepoMock.Verify(r => r.Update(It.IsAny<Note>()), Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_WithNonExistentNote_ShouldReturnNull()
        {
            // Arrange
            var noteId = Guid.NewGuid();
            _noteRepoMock.Setup(r => r.GetByIdAsync(noteId)).ReturnsAsync((Note?)null);

            var request = new UpdateNoteRequest { Title = "Updated", Content = "Updated" };

            // Act
            var result = await _noteService.UpdateAsync(noteId, _userId, request);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task UpdateAsync_WithDifferentUserId_ShouldReturnNull()
        {
            // Arrange
            var noteId = Guid.NewGuid();
            var note = new Note { Id = noteId, UserId = Guid.NewGuid(), CreatedAt = DateTime.UtcNow };
            _noteRepoMock.Setup(r => r.GetByIdAsync(noteId)).ReturnsAsync(note);

            var request = new UpdateNoteRequest { Title = "Hacked", Content = "Hacked" };

            // Act
            var result = await _noteService.UpdateAsync(noteId, _userId, request);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task DeleteAsync_WithValidNoteAndUser_ShouldSoftDelete()
        {
            // Arrange
            var noteId = Guid.NewGuid();
            var note = new Note { Id = noteId, UserId = _userId, CreatedAt = DateTime.UtcNow };
            _noteRepoMock.Setup(r => r.GetByIdAsync(noteId)).ReturnsAsync(note);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

            // Act
            var result = await _noteService.DeleteAsync(noteId, _userId);

            // Assert
            Assert.True(result);
            _noteRepoMock.Verify(r => r.SoftDelete(It.Is<Note>(n => n.Id == noteId)), Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task DeleteAsync_WithNonExistentNote_ShouldReturnFalse()
        {
            // Arrange
            var noteId = Guid.NewGuid();
            _noteRepoMock.Setup(r => r.GetByIdAsync(noteId)).ReturnsAsync((Note?)null);

            // Act
            var result = await _noteService.DeleteAsync(noteId, _userId);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task DeleteAsync_WithDifferentUserId_ShouldReturnFalse()
        {
            // Arrange
            var noteId = Guid.NewGuid();
            var note = new Note { Id = noteId, UserId = Guid.NewGuid(), CreatedAt = DateTime.UtcNow };
            _noteRepoMock.Setup(r => r.GetByIdAsync(noteId)).ReturnsAsync(note);

            // Act
            var result = await _noteService.DeleteAsync(noteId, _userId);

            // Assert
            Assert.False(result);
        }
    }
}
