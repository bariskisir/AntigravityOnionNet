using System.Net.WebSockets;

namespace AntigravityOnionNet.API.WebSockets.Models
{
    /// <summary>
    /// Represents an active WebSocket connection with optional authentication state.
    /// After a successful auth.login or auth.register, the UserId is populated
    /// so subsequent notes operations can identify the user.
    /// </summary>
    public class WebSocketConnection
    {
        public string Id { get; }
        public WebSocket Socket { get; }
        public Guid? UserId { get; set; }

        public WebSocketConnection(string id, WebSocket socket)
        {
            Id = id;
            Socket = socket;
        }
    }
}
