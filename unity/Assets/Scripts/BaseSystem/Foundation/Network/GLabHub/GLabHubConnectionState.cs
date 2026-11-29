namespace Foundation.GLabHub
{
    public enum GLabHubConnectionState
    {
        Disconnected,
        Connecting,
        Connected,

        /// <summary>Waiting for the backoff delay or retrying after a drop.</summary>
        Reconnecting,

        /// <summary>
        /// Stopped for good: auth failure (close 4401 / 4403) or explicit disconnect.
        /// Never retried automatically — the user must fix the token / network and connect again.
        /// </summary>
        Stopped,
    }
}
