using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AntigravityOnionNet.Application.DTOs.Auth;
using AntigravityOnionNet.Application.Helpers;
using AntigravityOnionNet.Application.Interfaces;
using AntigravityOnionNet.Application.Settings;
using AntigravityOnionNet.Domain.Entities;
using AntigravityOnionNet.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AntigravityOnionNet.Application.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly JwtSettings _jwtSettings;
        private readonly ILogger<AuthService> _logger;

        public AuthService(IUnitOfWork unitOfWork, IOptions<JwtSettings> jwtSettings, ILogger<AuthService> logger)
        {
            _unitOfWork = unitOfWork;
            _jwtSettings = jwtSettings.Value;
            _logger = logger;
        }

        public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
        {
            _logger.LogInformation("Attempting to register user: {Username}", request.Username);

            var existingUser = await _unitOfWork.Users.GetByUsernameAsync(request.Username);
            if (existingUser != null)
            {
                _logger.LogWarning("Registration failed: username '{Username}' already exists", request.Username);
                throw new InvalidOperationException("Username already exists.");
            }

            var (hash, salt) = PasswordHasher.HashPassword(request.Password);

            var user = new User
            {
                Id = Guid.NewGuid(),
                Username = request.Username,
                PasswordHash = hash,
                PasswordSalt = salt,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Users.AddAsync(user);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("User '{Username}' registered successfully with Id: {UserId}", user.Username, user.Id);

            var authResponse = await GenerateAuthResponseAsync(user);
            return authResponse;
        }

        public async Task<AuthResponse> LoginAsync(LoginRequest request)
        {
            _logger.LogInformation("Login attempt for user: {Username}", request.Username);

            var user = await _unitOfWork.Users.GetByUsernameAsync(request.Username);
            if (user == null)
            {
                _logger.LogWarning("Login failed: user '{Username}' not found", request.Username);
                throw new UnauthorizedAccessException("Invalid username or password.");
            }

            if (!PasswordHasher.VerifyPassword(request.Password, user.PasswordHash, user.PasswordSalt))
            {
                _logger.LogWarning("Login failed: invalid password for user '{Username}'", request.Username);
                throw new UnauthorizedAccessException("Invalid username or password.");
            }

            _logger.LogInformation("User '{Username}' logged in successfully", request.Username);

            var authResponse = await GenerateAuthResponseAsync(user);
            return authResponse;
        }

        public async Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request)
        {
            _logger.LogInformation("Refresh token attempt");

            var tokenHash = PasswordHasher.HashToken(request.RefreshToken);

            var allTokens = await _unitOfWork.RefreshTokens.GetAllAsync();
            var storedToken = allTokens.FirstOrDefault(t =>
                t.TokenHash == tokenHash && !t.IsRevoked && t.ExpiresAt > DateTime.UtcNow);

            if (storedToken == null)
            {
                _logger.LogWarning("Refresh token validation failed: token not found or expired");
                throw new UnauthorizedAccessException("Invalid or expired refresh token.");
            }

            storedToken.IsRevoked = true;
            storedToken.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.RefreshTokens.Update(storedToken);

            var user = await _unitOfWork.Users.GetByIdAsync(storedToken.UserId);
            if (user == null)
            {
                _logger.LogWarning("Refresh token validation failed: user not found for token");
                throw new UnauthorizedAccessException("User not found.");
            }

            _logger.LogInformation("Refresh token validated for user '{Username}', issuing new tokens", user.Username);

            var authResponse = await GenerateAuthResponseAsync(user);
            return authResponse;
        }

        private async Task<AuthResponse> GenerateAuthResponseAsync(User user)
        {
            var accessToken = GenerateAccessToken(user);
            var refreshToken = GenerateRefreshToken();
            var refreshTokenHash = PasswordHasher.HashToken(refreshToken);

            var refreshTokenEntity = new RefreshToken
            {
                Id = Guid.NewGuid(),
                TokenHash = refreshTokenHash,
                ExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays),
                IsRevoked = false,
                UserId = user.Id,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.RefreshTokens.AddAsync(refreshTokenEntity);
            await _unitOfWork.SaveChangesAsync();

            return new AuthResponse
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                AccessTokenExpiration = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes)
            };
        }

        private string GenerateAccessToken(User user)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Secret));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: _jwtSettings.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private static string GenerateRefreshToken()
        {
            var randomBytes = new byte[64];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
            }
            return Convert.ToBase64String(randomBytes);
        }
    }
}
