using AntigravityOnionNet.Application.DTOs.Auth;
using AntigravityOnionNet.Application.Helpers;
using AntigravityOnionNet.Application.Services;
using AntigravityOnionNet.Application.Settings;
using AntigravityOnionNet.Domain.Entities;
using AntigravityOnionNet.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace AntigravityOnionNet.Tests
{
    public class AuthServiceTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly Mock<IUserRepository> _userRepoMock;
        private readonly Mock<IRefreshTokenRepository> _refreshTokenRepoMock;
        private readonly Mock<ILogger<AuthService>> _loggerMock;
        private readonly IOptions<JwtSettings> _jwtOptions;
        private readonly AuthService _authService;

        public AuthServiceTests()
        {
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _userRepoMock = new Mock<IUserRepository>();
            _refreshTokenRepoMock = new Mock<IRefreshTokenRepository>();
            _loggerMock = new Mock<ILogger<AuthService>>();

            _unitOfWorkMock.Setup(u => u.Users).Returns(_userRepoMock.Object);
            _unitOfWorkMock.Setup(u => u.RefreshTokens).Returns(_refreshTokenRepoMock.Object);

            _jwtOptions = Options.Create(new JwtSettings
            {
                Secret = "TestSecretKeyThatMustBeAtLeast32CharactersLong!",
                Issuer = "TestIssuer",
                Audience = "TestAudience",
                AccessTokenExpirationMinutes = 15,
                RefreshTokenExpirationDays = 7
            });

            _authService = new AuthService(_unitOfWorkMock.Object, _jwtOptions, _loggerMock.Object);
        }

        [Fact]
        public async Task RegisterAsync_WithNewUsername_ShouldReturnTokens()
        {
            // Arrange
            _userRepoMock.Setup(r => r.GetByUsernameAsync("newuser")).ReturnsAsync((User?)null);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

            var request = new RegisterRequest { Username = "newuser", Password = "TestPassword123" };

            // Act
            var result = await _authService.RegisterAsync(request);

            // Assert
            Assert.NotNull(result);
            Assert.False(string.IsNullOrEmpty(result.AccessToken));
            Assert.False(string.IsNullOrEmpty(result.RefreshToken));
            Assert.True(result.AccessTokenExpiration > DateTime.UtcNow);
            _userRepoMock.Verify(r => r.AddAsync(It.Is<User>(u => u.Username == "newuser")), Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Exactly(2));
        }

        [Fact]
        public async Task RegisterAsync_WithExistingUsername_ShouldThrowInvalidOperationException()
        {
            // Arrange
            var existingUser = new User { Id = Guid.NewGuid(), Username = "existinguser" };
            _userRepoMock.Setup(r => r.GetByUsernameAsync("existinguser")).ReturnsAsync(existingUser);

            var request = new RegisterRequest { Username = "existinguser", Password = "TestPassword123" };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _authService.RegisterAsync(request));
            Assert.Equal("Username already exists.", ex.Message);
        }

        [Fact]
        public async Task RegisterAsync_ShouldStoreHashedPassword()
        {
            // Arrange
            User? capturedUser = null;
            _userRepoMock.Setup(r => r.GetByUsernameAsync(It.IsAny<string>())).ReturnsAsync((User?)null);
            _userRepoMock.Setup(r => r.AddAsync(It.IsAny<User>())).Callback<User>(u => capturedUser = u);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

            var request = new RegisterRequest { Username = "hashtest", Password = "MyPassword123" };

            // Act
            await _authService.RegisterAsync(request);

            // Assert
            Assert.NotNull(capturedUser);
            Assert.NotEqual("MyPassword123", capturedUser!.PasswordHash);
            Assert.False(string.IsNullOrEmpty(capturedUser.PasswordSalt));
            Assert.True(PasswordHasher.VerifyPassword("MyPassword123", capturedUser.PasswordHash, capturedUser.PasswordSalt));
        }

        [Fact]
        public async Task LoginAsync_WithValidCredentials_ShouldReturnTokens()
        {
            // Arrange
            var (hash, salt) = PasswordHasher.HashPassword("CorrectPassword");
            var user = new User
            {
                Id = Guid.NewGuid(),
                Username = "loginuser",
                PasswordHash = hash,
                PasswordSalt = salt
            };
            _userRepoMock.Setup(r => r.GetByUsernameAsync("loginuser")).ReturnsAsync(user);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

            var request = new LoginRequest { Username = "loginuser", Password = "CorrectPassword" };

            // Act
            var result = await _authService.LoginAsync(request);

            // Assert
            Assert.NotNull(result);
            Assert.False(string.IsNullOrEmpty(result.AccessToken));
            Assert.False(string.IsNullOrEmpty(result.RefreshToken));
        }

        [Fact]
        public async Task LoginAsync_WithWrongPassword_ShouldThrowUnauthorizedAccessException()
        {
            // Arrange
            var (hash, salt) = PasswordHasher.HashPassword("CorrectPassword");
            var user = new User
            {
                Id = Guid.NewGuid(),
                Username = "loginuser",
                PasswordHash = hash,
                PasswordSalt = salt
            };
            _userRepoMock.Setup(r => r.GetByUsernameAsync("loginuser")).ReturnsAsync(user);

            var request = new LoginRequest { Username = "loginuser", Password = "WrongPassword" };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _authService.LoginAsync(request));
            Assert.Equal("Invalid username or password.", ex.Message);
        }

        [Fact]
        public async Task LoginAsync_WithNonExistentUsername_ShouldThrowUnauthorizedAccessException()
        {
            // Arrange
            _userRepoMock.Setup(r => r.GetByUsernameAsync("ghost")).ReturnsAsync((User?)null);

            var request = new LoginRequest { Username = "ghost", Password = "anything" };

            // Act & Assert
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _authService.LoginAsync(request));
        }

        [Fact]
        public async Task RefreshTokenAsync_WithValidToken_ShouldReturnNewTokens()
        {
            // Arrange
            var rawToken = "TestRefreshToken123";
            var tokenHash = PasswordHasher.HashToken(rawToken);
            var userId = Guid.NewGuid();

            var storedToken = new RefreshToken
            {
                Id = Guid.NewGuid(),
                TokenHash = tokenHash,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                IsRevoked = false,
                UserId = userId
            };

            var user = new User { Id = userId, Username = "refreshuser" };

            _refreshTokenRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<RefreshToken> { storedToken });
            _unitOfWorkMock.Setup(u => u.Users).Returns(_userRepoMock.Object);
            _userRepoMock.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync(user);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

            var request = new RefreshTokenRequest { RefreshToken = rawToken };

            // Act
            var result = await _authService.RefreshTokenAsync(request);

            // Assert
            Assert.NotNull(result);
            Assert.False(string.IsNullOrEmpty(result.AccessToken));
            Assert.True(storedToken.IsRevoked);
        }

        [Fact]
        public async Task RefreshTokenAsync_WithExpiredToken_ShouldThrowUnauthorizedAccessException()
        {
            // Arrange
            var rawToken = "ExpiredToken";
            var tokenHash = PasswordHasher.HashToken(rawToken);

            var storedToken = new RefreshToken
            {
                Id = Guid.NewGuid(),
                TokenHash = tokenHash,
                ExpiresAt = DateTime.UtcNow.AddDays(-1),
                IsRevoked = false,
                UserId = Guid.NewGuid()
            };

            _refreshTokenRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<RefreshToken> { storedToken });

            var request = new RefreshTokenRequest { RefreshToken = rawToken };

            // Act & Assert
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _authService.RefreshTokenAsync(request));
        }

        [Fact]
        public async Task RefreshTokenAsync_WithRevokedToken_ShouldThrowUnauthorizedAccessException()
        {
            // Arrange
            var rawToken = "RevokedToken";
            var tokenHash = PasswordHasher.HashToken(rawToken);

            var storedToken = new RefreshToken
            {
                Id = Guid.NewGuid(),
                TokenHash = tokenHash,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                IsRevoked = true,
                UserId = Guid.NewGuid()
            };

            _refreshTokenRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<RefreshToken> { storedToken });

            var request = new RefreshTokenRequest { RefreshToken = rawToken };

            // Act & Assert
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _authService.RefreshTokenAsync(request));
        }
    }
}
