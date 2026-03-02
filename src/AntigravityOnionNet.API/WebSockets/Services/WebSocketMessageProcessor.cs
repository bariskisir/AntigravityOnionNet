using System.Security.Claims;
using System.Text.Json;
using AntigravityOnionNet.API.WebSockets.Models;
using AntigravityOnionNet.Application.DTOs.Auth;
using AntigravityOnionNet.Application.DTOs.Notes;
using AntigravityOnionNet.Application.Interfaces;

namespace AntigravityOnionNet.API.WebSockets.Services
{
    /// <summary>
    /// Processes incoming WebSocket messages by routing them to the appropriate
    /// application service (Auth or Notes) based on the action field.
    /// </summary>
    public class WebSocketMessageProcessor
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<WebSocketMessageProcessor> _logger;

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        public WebSocketMessageProcessor(IServiceProvider serviceProvider, ILogger<WebSocketMessageProcessor> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        public async Task<WebSocketResponse> ProcessAsync(WebSocketConnection connection, string messageText)
        {
            WebSocketRequest? request;
            try
            {
                request = JsonSerializer.Deserialize<WebSocketRequest>(messageText, _jsonOptions);
            }
            catch (JsonException)
            {
                return WebSocketResponse.Error("invalid_request", "Invalid JSON format.");
            }

            if (request == null || string.IsNullOrEmpty(request.Action))
            {
                return WebSocketResponse.Error("invalid_request", "Action is required.");
            }

            try
            {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
                    var noteService = scope.ServiceProvider.GetRequiredService<INoteService>();

                    switch (request.Action.ToLowerInvariant())
                    {
                        // ── Auth Operations ─────────────────────────
                        case "auth.register":
                        {
                            var data = DeserializeData<RegisterRequest>(request.Data);
                            var result = await authService.RegisterAsync(data);
                            connection.UserId = ExtractUserIdFromToken(result.AccessToken);
                            return WebSocketResponse.Success(request.Action, result);
                        }

                        case "auth.login":
                        {
                            var data = DeserializeData<LoginRequest>(request.Data);
                            var result = await authService.LoginAsync(data);
                            connection.UserId = ExtractUserIdFromToken(result.AccessToken);
                            return WebSocketResponse.Success(request.Action, result);
                        }

                        case "auth.refresh":
                        {
                            var data = DeserializeData<RefreshTokenRequest>(request.Data);
                            var result = await authService.RefreshTokenAsync(data);
                            connection.UserId = ExtractUserIdFromToken(result.AccessToken);
                            return WebSocketResponse.Success(request.Action, result);
                        }

                        // ── Notes Operations (require authentication) ───
                        case "notes.getall":
                        {
                            EnsureAuthenticated(connection);
                            var result = await noteService.GetAllByUserIdAsync(connection.UserId!.Value);
                            return WebSocketResponse.Success(request.Action, result);
                        }

                        case "notes.getbyid":
                        {
                            EnsureAuthenticated(connection);
                            var noteId = GetRequiredGuid(request.Data, "id");
                            var result = await noteService.GetByIdAsync(noteId, connection.UserId!.Value);
                            if (result == null)
                            {
                                return WebSocketResponse.Error(request.Action, "Note not found.");
                            }
                            return WebSocketResponse.Success(request.Action, result);
                        }

                        case "notes.create":
                        {
                            EnsureAuthenticated(connection);
                            var data = DeserializeData<CreateNoteRequest>(request.Data);
                            var result = await noteService.CreateAsync(connection.UserId!.Value, data);
                            await NotificationWebSocketHandler.BroadcastAsync(JsonSerializer.Serialize(new
                            {
                                type = "note.created",
                                data = result
                            }, _jsonOptions));
                            return WebSocketResponse.Success(request.Action, result);
                        }

                        case "notes.update":
                        {
                            EnsureAuthenticated(connection);
                            var noteId = GetRequiredGuid(request.Data, "id");
                            var data = DeserializeData<UpdateNoteRequest>(request.Data);
                            var result = await noteService.UpdateAsync(noteId, connection.UserId!.Value, data);
                            if (result == null)
                            {
                                return WebSocketResponse.Error(request.Action, "Note not found.");
                            }
                            await NotificationWebSocketHandler.BroadcastAsync(JsonSerializer.Serialize(new
                            {
                                type = "note.updated",
                                data = result
                            }, _jsonOptions));
                            return WebSocketResponse.Success(request.Action, result);
                        }

                        case "notes.delete":
                        {
                            EnsureAuthenticated(connection);
                            var noteId = GetRequiredGuid(request.Data, "id");
                            var deleted = await noteService.DeleteAsync(noteId, connection.UserId!.Value);
                            if (!deleted)
                            {
                                return WebSocketResponse.Error(request.Action, "Note not found.");
                            }
                            await NotificationWebSocketHandler.BroadcastAsync(JsonSerializer.Serialize(new
                            {
                                type = "note.deleted",
                                data = new { id = noteId }
                            }, _jsonOptions));
                            return WebSocketResponse.Success(request.Action, new { id = noteId, deleted = true });
                        }

                        default:
                            return WebSocketResponse.Error(request.Action, $"Unknown action: {request.Action}");
                    }
                }
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning("WebSocket operation failed: {Message}", ex.Message);
                return WebSocketResponse.Error(request.Action, ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning("WebSocket auth failed: {Message}", ex.Message);
                return WebSocketResponse.Error(request.Action, ex.Message, "unauthorized");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "WebSocket unexpected error for action {Action}", request.Action);
                return WebSocketResponse.Error(request.Action, "An internal error occurred.");
            }
        }

        private static void EnsureAuthenticated(WebSocketConnection connection)
        {
            if (connection.UserId == null)
            {
                throw new UnauthorizedAccessException("Authentication required. Please login first via auth.login or auth.register.");
            }
        }

        private static Guid? ExtractUserIdFromToken(string accessToken)
        {
            try
            {
                var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
                var token = handler.ReadJwtToken(accessToken);
                var userIdClaim = token.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
                if (userIdClaim != null && Guid.TryParse(userIdClaim, out var userId))
                {
                    return userId;
                }
            }
            catch
            {
                // Ignore parsing errors
            }
            return null;
        }

        private static T DeserializeData<T>(JsonElement? data)
        {
            if (data == null)
            {
                throw new InvalidOperationException("Data is required for this action.");
            }
            var result = JsonSerializer.Deserialize<T>(data.Value.GetRawText(), _jsonOptions);
            if (result == null)
            {
                throw new InvalidOperationException("Invalid data format.");
            }
            return result;
        }

        private static Guid GetRequiredGuid(JsonElement? data, string propertyName)
        {
            if (data == null)
            {
                throw new InvalidOperationException($"Data with '{propertyName}' is required.");
            }
            if (data.Value.TryGetProperty(propertyName, out var prop))
            {
                var rawValue = prop.GetString();
                if (rawValue != null && Guid.TryParse(rawValue, out var guid))
                {
                    return guid;
                }
            }
            throw new InvalidOperationException($"Valid '{propertyName}' (GUID) is required in data.");
        }
    }
}
