namespace AntigravityOnionNet.API.WebSockets.Models
{
    /// <summary>
    /// Outgoing WebSocket response message format.
    /// Contains the action, success status, data, and optional error information.
    /// </summary>
    public class WebSocketResponse
    {
        public string Action { get; set; } = string.Empty;
        public bool IsSuccess { get; set; }
        public object? Data { get; set; }
        public string? ErrorMessage { get; set; }
        public string? ErrorCode { get; set; }

        public static WebSocketResponse Success(string action, object? data)
        {
            return new WebSocketResponse
            {
                Action = action,
                IsSuccess = true,
                Data = data
            };
        }

        public static WebSocketResponse Error(string action, string error, string? errorCode = null)
        {
            return new WebSocketResponse
            {
                Action = action,
                IsSuccess = false,
                ErrorMessage = error,
                ErrorCode = errorCode ?? "error"
            };
        }
    }
}
