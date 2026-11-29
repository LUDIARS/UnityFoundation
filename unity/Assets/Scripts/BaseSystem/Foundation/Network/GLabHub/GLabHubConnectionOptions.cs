using System;

namespace Foundation.GLabHub
{
    /// <summary>How the token is presented to the Hub.</summary>
    public enum GLabHubAuthMode
    {
        /// <summary><c>Authorization: Bearer &lt;token&gt;</c> on the upgrade request (default).</summary>
        Header,

        /// <summary>First frame <c>{"v":1,"type":"auth",...}</c> for environments that cannot set headers.</summary>
        Frame,
    }

    /// <summary>Connection settings. The token is held in memory only; persistence is the caller's concern.</summary>
    public sealed class GLabHubConnectionOptions
    {
        public static readonly TimeSpan DefaultRequestTimeout = TimeSpan.FromSeconds(15);

        /// <summary>WebSocket URL, e.g. <c>wss://hub.example/v1/glab-unity/ws</c> (see <see cref="GLabHubEndpoints"/>).</summary>
        public Uri Url;

        public string Token;

        public GLabHubAuthMode AuthMode = GLabHubAuthMode.Header;

        public TimeSpan RequestTimeout = DefaultRequestTimeout;

        public bool AutoReconnect = true;

        public GLabHubReconnectPolicy ReconnectPolicy = new GLabHubReconnectPolicy();

        /// <summary>Request id generator (client uuid by default). Injectable for tests.</summary>
        public Func<string> IdGenerator = () => Guid.NewGuid().ToString();

        /// <summary>Fail fast on missing prerequisites instead of failing later inside the socket.</summary>
        public void Validate()
        {
            if (Url == null) throw new InvalidOperationException("GLabHub: Hub URL is not set.");
            if (Url.Scheme != "ws" && Url.Scheme != "wss")
            {
                throw new InvalidOperationException($"GLabHub: Hub URL must be ws:// or wss:// (got {Url.Scheme}://).");
            }
            if (string.IsNullOrEmpty(Token)) throw new InvalidOperationException("GLabHub: token is not set.");
            if (RequestTimeout <= TimeSpan.Zero) throw new InvalidOperationException("GLabHub: RequestTimeout must be positive.");
            if (ReconnectPolicy == null) throw new InvalidOperationException("GLabHub: ReconnectPolicy is required.");
            if (IdGenerator == null) throw new InvalidOperationException("GLabHub: IdGenerator is required.");
        }
    }
}
