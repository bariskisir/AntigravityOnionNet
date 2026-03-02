using System.Text.Json;

namespace AntigravityOnionNet.API.WebSockets.Models
{
    /// <summary>
    /// Incoming WebSocket request message format.
    /// Example: { "action": "auth.login", "data": { "username": "test", "password": "pass" } }
    /// </summary>
    public class WebSocketRequest
    {
        public string Action { get; set; } = string.Empty;
        public JsonElement? Data { get; set; }
    }
}
