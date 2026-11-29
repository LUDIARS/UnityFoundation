using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Foundation.GLabHub;

namespace Foundation.Tests.Editor.GLabHub
{
    /// <summary>In-memory transport: records what the client sends, and lets the test push server frames.</summary>
    sealed class FakeGLabHubTransport : IGLabHubTransport
    {
        readonly ConcurrentQueue<GLabHubReceived> _incoming = new ConcurrentQueue<GLabHubReceived>();
        readonly SemaphoreSlim _available = new SemaphoreSlim(0);

        public readonly List<string> Sent = new List<string>();
        public IReadOnlyDictionary<string, string> ConnectHeaders;
        public Uri ConnectedUri;
        public bool FailConnect;
        public bool Disposed;

        public Task ConnectAsync(Uri uri, IReadOnlyDictionary<string, string> headers, CancellationToken ct)
        {
            if (FailConnect) throw new InvalidOperationException("connect refused (fake)");
            ConnectedUri = uri;
            ConnectHeaders = headers;
            return Task.CompletedTask;
        }

        public Task SendTextAsync(string text, CancellationToken ct)
        {
            lock (Sent) Sent.Add(text);
            return Task.CompletedTask;
        }

        public async Task<GLabHubReceived> ReceiveAsync(CancellationToken ct)
        {
            await _available.WaitAsync(ct).ConfigureAwait(false);
            _incoming.TryDequeue(out var item);
            return item;
        }

        public Task CloseAsync(int code, string reason, CancellationToken ct) => Task.CompletedTask;

        public void Dispose()
        {
            Disposed = true;
        }

        public void PushText(string text)
        {
            _incoming.Enqueue(GLabHubReceived.Message(text));
            _available.Release();
        }

        public void PushClose(int code, string reason = null)
        {
            _incoming.Enqueue(GLabHubReceived.Closed(code, reason));
            _available.Release();
        }

        public string[] SentSnapshot()
        {
            lock (Sent) return Sent.ToArray();
        }
    }
}
