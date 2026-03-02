using AntigravityOnionNet.Application.DTOs.Auth;
using AntigravityOnionNet.Application.Interfaces;
using AntigravityOnionNet.API.Protos;
using Grpc.Core;

namespace AntigravityOnionNet.API.GrpcServices
{
    public class AuthGrpcService : AuthGrpc.AuthGrpcBase
    {
        private readonly IAuthService _authService;
        private readonly ILogger<AuthGrpcService> _logger;

        public AuthGrpcService(IAuthService authService, ILogger<AuthGrpcService> logger)
        {
            _authService = authService;
            _logger = logger;
        }

        public override async Task<GrpcAuthResponse> Register(GrpcRegisterRequest request, ServerCallContext context)
        {
            _logger.LogInformation("gRPC Register called for username: {Username}", request.Username);

            try
            {
                var result = await _authService.RegisterAsync(new RegisterRequest
                {
                    Username = request.Username,
                    Password = request.Password
                });

                return new GrpcAuthResponse
                {
                    AccessToken = result.AccessToken,
                    RefreshToken = result.RefreshToken,
                    AccessTokenExpiration = result.AccessTokenExpiration.ToString("O")
                };
            }
            catch (InvalidOperationException ex)
            {
                throw new RpcException(new Status(StatusCode.AlreadyExists, ex.Message));
            }
        }

        public override async Task<GrpcAuthResponse> Login(GrpcLoginRequest request, ServerCallContext context)
        {
            _logger.LogInformation("gRPC Login called for username: {Username}", request.Username);

            try
            {
                var result = await _authService.LoginAsync(new LoginRequest
                {
                    Username = request.Username,
                    Password = request.Password
                });

                return new GrpcAuthResponse
                {
                    AccessToken = result.AccessToken,
                    RefreshToken = result.RefreshToken,
                    AccessTokenExpiration = result.AccessTokenExpiration.ToString("O")
                };
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new RpcException(new Status(StatusCode.Unauthenticated, ex.Message));
            }
        }

        public override async Task<GrpcAuthResponse> RefreshToken(GrpcRefreshTokenRequest request, ServerCallContext context)
        {
            _logger.LogInformation("gRPC RefreshToken called");

            try
            {
                var result = await _authService.RefreshTokenAsync(new RefreshTokenRequest
                {
                    RefreshToken = request.RefreshToken
                });

                return new GrpcAuthResponse
                {
                    AccessToken = result.AccessToken,
                    RefreshToken = result.RefreshToken,
                    AccessTokenExpiration = result.AccessTokenExpiration.ToString("O")
                };
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new RpcException(new Status(StatusCode.Unauthenticated, ex.Message));
            }
        }
    }
}
