using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Foundation.GLabHub
{
    /// <summary>One received unit from the transport: a text message, or the close of the socket.</summary>
    public readonly struct GLabHubReceived
    {
        public readonly bool IsClose;
        public readonly string Text;
        public readonly int CloseCode;
        public readonly string CloseReason;

        GLabHubReceived(bool isClose, string text, int closeCode, string closeReason)
        {
            IsClose = isClose;
            Text = text;
            CloseCode = closeCode;
            CloseReason = closeReason;
        }

        public static GLabHubReceived Message(string text) => new GLabHubReceived(false, text, 0, null);

        public static GLabHubReceived Closed(int code, string reason) => new GLabHubReceived(true, null, code, reason);
    }

    /// <summary>
    /// WebSocket abstraction so <see cref="GLabHubConnection"/> can be tested without a network.
    /// One instance represents one socket; a new one is created per (re)connect.
    /// </summary>
    public interface IGLabHubTransport : IDisposable
    {
        Task ConnectAsync(Uri uri, IReadOnlyDictionary<string, string> headers, CancellationToken ct);

        /// <summary>Sends one text frame. Implementations serialise concurrent sends.</summary>
        Task SendTextAsync(string text, CancellationToken ct);

        /// <summary>Receives the next complete text message, or a close.</summary>
        Task<GLabHubReceived> ReceiveAsync(CancellationToken ct);

        Task CloseAsync(int code, string reason, CancellationToken ct);
    }
}
