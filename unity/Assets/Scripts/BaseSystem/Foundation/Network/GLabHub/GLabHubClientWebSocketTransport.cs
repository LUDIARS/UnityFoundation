using System;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Foundation.GLabHub
{
    /// <summary><see cref="IGLabHubTransport"/> over <see cref="ClientWebSocket"/>.</summary>
    public sealed class GLabHubClientWebSocketTransport : IGLabHubTransport
    {
        readonly ClientWebSocket _socket = new ClientWebSocket();
        readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);
        readonly byte[] _buffer = new byte[8 * 1024];

        /// <summary>Incoming messages above this size are treated as a protocol violation.</summary>
        public int MaxIncomingBytes { get; set; } = 4 * 1024 * 1024;

        public async Task ConnectAsync(Uri uri, IReadOnlyDictionary<string, string> headers, CancellationToken ct)
        {
            if (headers != null)
            {
                foreach (var kv in headers)
                {
                    _socket.Options.SetRequestHeader(kv.Key, kv.Value);
                }
            }
            _socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(20);
            await _socket.ConnectAsync(uri, ct).ConfigureAwait(false);
        }

        public async Task SendTextAsync(string text, CancellationToken ct)
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            await _sendLock.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                await _socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct).ConfigureAwait(false);
            }
            finally
            {
                _sendLock.Release();
            }
        }

        public async Task<GLabHubReceived> ReceiveAsync(CancellationToken ct)
        {
            using (var ms = new MemoryStream())
            {
                while (true)
                {
                    WebSocketReceiveResult result;
                    try
                    {
                        result = await _socket.ReceiveAsync(new ArraySegment<byte>(_buffer), ct).ConfigureAwait(false);
                    }
                    catch (WebSocketException e)
                    {
                        return GLabHubReceived.Closed((int)WebSocketCloseStatus.EndpointUnavailable, e.Message);
                    }

                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        var code = result.CloseStatus.HasValue ? (int)result.CloseStatus.Value : (int)WebSocketCloseStatus.Empty;
                        return GLabHubReceived.Closed(code, result.CloseStatusDescription);
                    }

                    ms.Write(_buffer, 0, result.Count);
                    if (ms.Length > MaxIncomingBytes)
                    {
                        return GLabHubReceived.Closed((int)WebSocketCloseStatus.MessageTooBig, "incoming message too large");
                    }

                    if (!result.EndOfMessage) continue;

                    // Binary frames are not part of the contract; ignore them and keep reading.
                    if (result.MessageType != WebSocketMessageType.Text)
                    {
                        ms.SetLength(0);
                        continue;
                    }

                    return GLabHubReceived.Message(Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length));
                }
            }
        }

        public async Task CloseAsync(int code, string reason, CancellationToken ct)
        {
            if (_socket.State != WebSocketState.Open && _socket.State != WebSocketState.CloseReceived) return;
            try
            {
                await _socket.CloseOutputAsync((WebSocketCloseStatus)code, reason, ct).ConfigureAwait(false);
            }
            catch (WebSocketException)
            {
                // Already gone; nothing to do.
            }
        }

        public void Dispose()
        {
            _socket.Dispose();
            _sendLock.Dispose();
        }
    }
}
