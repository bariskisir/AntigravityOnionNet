using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using AntigravityOnionNet.API.WebSockets.Models;
using AntigravityOnionNet.API.WebSockets.Services;

namespace AntigravityOnionNet.API.WebSockets
{
    /// <summary>
    /// Manages WebSocket connections and delegates message processing
    /// to <see cref="WebSocketMessageProcessor"/>. Maintains a registry
    /// of all active connections for broadcasting notifications.
    /// </summary>
    public class NotificationWebSocketHandler
    {
        private static readonly ConcurrentDictionary<string, WebSocketConnection> _connections = new();
        private readonly WebSocketMessageProcessor _messageProcessor;
        private readonly ILogger<NotificationWebSocketHandler> _logger;

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        public NotificationWebSocketHandler(
            WebSocketMessageProcessor messageProcessor,
            ILogger<NotificationWebSocketHandler> logger)
        {
            _messageProcessor = messageProcessor;
            _logger = logger;
        }

        public async Task HandleAsync(HttpContext context)
        {
            if (!context.WebSockets.IsWebSocketRequest)
            {
                context.Response.StatusCode = 400;
                return;
            }

            var webSocket = await context.WebSockets.AcceptWebSocketAsync();
            var connectionId = Guid.NewGuid().ToString();
            var connection = new WebSocketConnection(connectionId, webSocket);
            _connections.TryAdd(connectionId, connection);

            _logger.LogInformation("WebSocket connected: {ConnectionId}", connectionId);

            try
            {
                await ReceiveMessagesAsync(connection);
            }
            finally
            {
                _connections.TryRemove(connectionId, out _);
                _logger.LogInformation("WebSocket disconnected: {ConnectionId}", connectionId);

                if (webSocket.State == WebSocketState.Open || webSocket.State == WebSocketState.CloseReceived)
                {
                    await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Connection closed", CancellationToken.None);
                }
            }
        }

        private async Task ReceiveMessagesAsync(WebSocketConnection connection)
        {
            var buffer = new byte[8192];

            while (connection.Socket.State == WebSocketState.Open)
            {
                var result = await connection.Socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    break;
                }

                var messageText = Encoding.UTF8.GetString(buffer, 0, result.Count);
                _logger.LogInformation("WebSocket message received from {ConnectionId}: {Message}", connection.Id, messageText);

                var response = await _messageProcessor.ProcessAsync(connection, messageText);
                await SendMessageAsync(connection.Socket, response);
            }
        }

        private static async Task SendMessageAsync(WebSocket socket, WebSocketResponse response)
        {
            if (socket.State != WebSocketState.Open)
            {
                return;
            }

            var json = JsonSerializer.Serialize(response, _jsonOptions);
            var buffer = Encoding.UTF8.GetBytes(json);
            await socket.SendAsync(new ArraySegment<byte>(buffer), WebSocketMessageType.Text, true, CancellationToken.None);
        }

        /// <summary>
        /// Broadcasts a message to all connected WebSocket clients.
        /// </summary>
        public static async Task BroadcastAsync(string message)
        {
            var buffer = Encoding.UTF8.GetBytes(message);
            var segment = new ArraySegment<byte>(buffer);

            foreach (var connection in _connections)
            {
                if (connection.Value.Socket.State == WebSocketState.Open)
                {
                    try
                    {
                        await connection.Value.Socket.SendAsync(segment, WebSocketMessageType.Text, true, CancellationToken.None);
                    }
                    catch
                    {
                        _connections.TryRemove(connection.Key, out _);
                    }
                }
            }
        }
    }
}
