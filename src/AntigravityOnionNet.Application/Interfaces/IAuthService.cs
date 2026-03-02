using AntigravityOnionNet.Application.DTOs.Auth;

namespace AntigravityOnionNet.Application.Interfaces
{
    /// <summary>
    /// Provides authentication operations including user registration,
    /// login, and JWT token refresh functionality.
    /// </summary>
    public interface IAuthService
    {
        /// <summary>
        /// Registers a new user with the given username and password.
        /// The password is salted and hashed using HMACSHA512 before storage.
        /// On success, returns an access token and refresh token pair.
        /// </summary>
        /// <param name="request">The registration request containing username and password.</param>
        /// <returns>An <see cref="AuthResponse"/> containing access and refresh tokens.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the username already exists.</exception>
        Task<AuthResponse> RegisterAsync(RegisterRequest request);

        /// <summary>
        /// Authenticates a user with the given username and password.
        /// Verifies the password against the stored salted hash.
        /// On success, returns a new access token and refresh token pair.
        /// </summary>
        /// <param name="request">The login request containing username and password.</param>
        /// <returns>An <see cref="AuthResponse"/> containing access and refresh tokens.</returns>
        /// <exception cref="UnauthorizedAccessException">Thrown when the username does not exist or the password is incorrect.</exception>
        Task<AuthResponse> LoginAsync(LoginRequest request);

        /// <summary>
        /// Validates the given refresh token and issues a new access/refresh token pair.
        /// The old refresh token is revoked upon successful validation.
        /// The refresh token is matched by its SHA256 hash stored in the database.
        /// </summary>
        /// <param name="request">The refresh token request containing the current refresh token.</param>
        /// <returns>An <see cref="AuthResponse"/> containing new access and refresh tokens.</returns>
        /// <exception cref="UnauthorizedAccessException">Thrown when the refresh token is invalid, expired, or already revoked.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the user associated with the token is not found.</exception>
        Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request);
    }
}
