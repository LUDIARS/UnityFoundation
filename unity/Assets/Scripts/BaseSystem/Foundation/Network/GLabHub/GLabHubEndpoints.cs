using System;

namespace Foundation.GLabHub
{
    /// <summary>
    /// Derives the Hub's URLs from what the user pastes (base host or full WS URL). Pure.
    /// </summary>
    public static class GLabHubEndpoints
    {
        /// <summary>
        /// Normalises user input into the WebSocket URL. Accepts <c>wss://host</c>, <c>https://host</c>
        /// or the full <c>wss://host/v1/glab-unity/ws</c>. Returns false when the input is not a URL.
        /// </summary>
        public static bool TryNormalizeWebSocketUrl(string input, out Uri url)
        {
            url = null;
            if (string.IsNullOrWhiteSpace(input)) return false;
            if (!Uri.TryCreate(input.Trim(), UriKind.Absolute, out var parsed)) return false;

            string scheme;
            switch (parsed.Scheme)
            {
                case "wss":
                case "https":
                    scheme = "wss";
                    break;
                case "ws":
                case "http":
                    scheme = "ws";
                    break;
                default:
                    return false;
            }

            var path = parsed.AbsolutePath;
            if (string.IsNullOrEmpty(path) || path == "/") path = GLabHubProtocol.WebSocketPath;

            var builder = new UriBuilder(parsed) { Scheme = scheme, Path = path, Query = string.Empty, Fragment = string.Empty };
            builder.Port = parsed.IsDefaultPort ? -1 : parsed.Port;
            url = builder.Uri;
            return true;
        }

        /// <summary>HTTP(S) URL on the same host as <paramref name="webSocketUrl"/> for <paramref name="path"/>.</summary>
        public static Uri ToHttpUrl(Uri webSocketUrl, string path)
        {
            if (webSocketUrl == null) throw new ArgumentNullException(nameof(webSocketUrl));
            var scheme = webSocketUrl.Scheme == "wss" || webSocketUrl.Scheme == "https" ? "https" : "http";
            var builder = new UriBuilder(webSocketUrl) { Scheme = scheme, Path = path, Query = string.Empty, Fragment = string.Empty };
            builder.Port = webSocketUrl.IsDefaultPort ? -1 : webSocketUrl.Port;
            return builder.Uri;
        }

        /// <summary>
        /// <c>ws://127.0.0.1:&lt;port&gt;/v1/glab-unity/ws</c> — the Hub listens on loopback (the port comes from
        /// Concordia's Excubitor catalog and is entered by the user; it is not hard-coded here).
        /// </summary>
        public static Uri LoopbackWebSocketUrl(int port)
        {
            if (port < 1 || port > 65535) throw new ArgumentOutOfRangeException(nameof(port), "port must be 1..65535");
            return new UriBuilder("ws", "127.0.0.1", port, GLabHubProtocol.WebSocketPath).Uri;
        }

        public static Uri MelpomeneReportsUrl(Uri webSocketUrl) => ToHttpUrl(webSocketUrl, GLabHubProtocol.MelpomeneReportsPath);

        public static Uri HealthUrl(Uri webSocketUrl) => ToHttpUrl(webSocketUrl, GLabHubProtocol.HealthPath);
    }
}
