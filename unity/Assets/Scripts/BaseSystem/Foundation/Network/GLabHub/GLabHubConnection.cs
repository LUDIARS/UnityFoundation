using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Foundation.GLabHub
{
    /// <summary>
    /// One logical connection to GLab-UnityHub: authentication, the receive loop, request/response
    /// correlation and automatic reconnection. Callbacks are delivered through the dispatcher
    /// (Unity main thread). Task-based so EditMode tests can drive it with a fake transport.
    /// </summary>
    public sealed class GLabHubConnection : IDisposable
    {
        const int NormalClosure = 1000;
        const int AbnormalClosure = 1006;

        readonly GLabHubConnectionOptions _options;
        readonly Func<IGLabHubTransport> _transportFactory;
        readonly IGLabHubDispatcher _dispatcher;
        readonly Func<TimeSpan, CancellationToken, Task> _delay;
        readonly GLabHubPendingRequests _pending = new GLabHubPendingRequests();
        readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        readonly object _lock = new object();

        IGLabHubTransport _transport;
        GLabHubConnectionState _state = GLabHubConnectionState.Disconnected;
        bool _disposed;

        /// <summary>Raised on the dispatcher whenever <see cref="State"/> changes.</summary>
        public event Action<GLabHubConnectionState> StateChanged;

        /// <summary>Raised on the dispatcher after every successful (re)connect. Used to restore subscriptions.</summary>
        public event Action Connected;

        /// <summary>Raised on the dispatcher for every <c>type:"event"</c> frame.</summary>
        public event Action<string, Dictionary<string, object>> EventReceived;

        public GLabHubConnectionState State
        {
            get
            {
                lock (_lock) return _state;
            }
        }

        /// <summary>The error that stopped or last interrupted the connection, if any.</summary>
        public GLabHubException LastError { get; private set; }

        /// <summary>Number of requests awaiting a reply (diagnostics / tests).</summary>
        public int PendingCount => _pending.Count;

        public GLabHubConnection(
            GLabHubConnectionOptions options,
            Func<IGLabHubTransport> transportFactory,
            IGLabHubDispatcher dispatcher,
            Func<TimeSpan, CancellationToken, Task> delay = null)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _options.Validate();
            _transportFactory = transportFactory ?? throw new ArgumentNullException(nameof(transportFactory));
            _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
            _delay = delay ?? Task.Delay;
        }

        /// <summary>
        /// Opens the first connection. Throws if it fails; afterwards drops are retried automatically
        /// (when <see cref="GLabHubConnectionOptions.AutoReconnect"/> is on).
        /// </summary>
        public async Task ConnectAsync(CancellationToken ct = default)
        {
            ThrowIfDisposed();
            SetState(GLabHubConnectionState.Connecting);
            try
            {
                await OpenAsync(ct).ConfigureAwait(false);
            }
            catch (Exception e)
            {
                LastError = e as GLabHubException ?? new GLabHubException(GLabHubErrorCode.Disconnected, e.Message);
                SetState(GLabHubConnectionState.Disconnected);
                throw;
            }
        }

        /// <summary>Sends a request and awaits its result payload. Error frames surface as <see cref="GLabHubException"/>.</summary>
        public async Task<Dictionary<string, object>> InvokeAsync(
            string method,
            IDictionary<string, object> payload,
            CancellationToken ct = default,
            TimeSpan? timeout = null)
        {
            ThrowIfDisposed();

            var transport = CurrentTransportOrThrow();
            var id = _options.IdGenerator();
            var frame = GLabHubFrameCodec.EncodeRequest(id, method, payload);
            if (GLabHubFrameCodec.ByteSize(frame) > GLabHubProtocol.MaxFrameBytes)
            {
                throw new GLabHubException(GLabHubErrorCode.InvalidRequest,
                    $"{method}: request exceeds {GLabHubProtocol.MaxFrameBytes / 1024} KiB frame limit");
            }

            var reply = _pending.Register(id, method, timeout ?? _options.RequestTimeout);
            using (ct.Register(() => _pending.Fail(id, new OperationCanceledException(ct))))
            {
                try
                {
                    await transport.SendTextAsync(frame, _lifetime.Token).ConfigureAwait(false);
                }
                catch (Exception e)
                {
                    _pending.Fail(id, new GLabHubException(GLabHubErrorCode.Disconnected, $"{method}: send failed: {e.Message}"));
                }

                // The caller's own await resumes on its context (main thread); the reply itself is
                // completed from the receive loop with RunContinuationsAsynchronously.
                return await reply.ConfigureAwait(false);
            }
        }

        /// <summary>Closes the socket and stops reconnecting. Pending requests fail with Disconnected.</summary>
        public void Dispose()
        {
            IGLabHubTransport transport;
            lock (_lock)
            {
                if (_disposed) return;
                _disposed = true;
                transport = _transport;
                _transport = null;
            }

            _lifetime.Cancel();
            _pending.FailAll(GLabHubErrorCode.Disconnected, "connection disposed");
            SetState(GLabHubConnectionState.Stopped);

            if (transport != null) CloseAndDispose(transport, NormalClosure, "client closing");
            // _lifetime is intentionally not disposed: background loops may still read its Token
            // after cancellation, and a timer-less CancellationTokenSource holds no unmanaged resource.
        }

        async Task OpenAsync(CancellationToken ct)
        {
            var transport = _transportFactory();
            try
            {
                using (var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _lifetime.Token))
                {
                    IReadOnlyDictionary<string, string> headers = null;
                    if (_options.AuthMode == GLabHubAuthMode.Header)
                    {
                        headers = new Dictionary<string, string> { ["Authorization"] = "Bearer " + _options.Token };
                    }

                    await transport.ConnectAsync(_options.Url, headers, linked.Token).ConfigureAwait(false);

                    if (_options.AuthMode == GLabHubAuthMode.Frame)
                    {
                        // Must arrive within the Hub's 5 s auth window; send before anything else.
                        await transport.SendTextAsync(GLabHubFrameCodec.EncodeAuth(_options.Token), linked.Token).ConfigureAwait(false);
                    }
                }
            }
            catch
            {
                transport.Dispose();
                throw;
            }

            lock (_lock)
            {
                if (_disposed)
                {
                    CloseAndDispose(transport, NormalClosure, "client closing");
                    throw new ObjectDisposedException(nameof(GLabHubConnection));
                }
                _transport = transport;
            }

            LastError = null;
            SetState(GLabHubConnectionState.Connected);
            _dispatcher.Post(() => Connected?.Invoke());

            // Fire-and-forget by design: the loop owns the transport and reports through state/events.
            _ = ReceiveLoopAsync(transport);
        }

        async Task ReceiveLoopAsync(IGLabHubTransport transport)
        {
            GLabHubReceived received;
            try
            {
                while (true)
                {
                    received = await transport.ReceiveAsync(_lifetime.Token).ConfigureAwait(false);
                    if (received.IsClose) break;
                    HandleMessage(received.Text);
                }
            }
            catch (Exception e)
            {
                received = GLabHubReceived.Closed(AbnormalClosure, e.Message);
            }

            await OnClosedAsync(transport, received.CloseCode, received.CloseReason).ConfigureAwait(false);
        }

        void HandleMessage(string text)
        {
            if (!GLabHubFrameCodec.TryDecode(text, out var frame))
            {
                UnityEngine.Debug.LogWarning("[GLabHub] Ignored a non-JSON frame.");
                return;
            }

            switch (frame.Kind)
            {
                case GLabHubFrameKind.Result:
                case GLabHubFrameKind.Error:
                    // Unknown ids are late replies to timed-out requests; dropping them is correct.
                    _pending.Complete(frame);
                    break;
                case GLabHubFrameKind.Event:
                    var name = frame.EventName;
                    var data = frame.EventData;
                    _dispatcher.Post(() => EventReceived?.Invoke(name, data));
                    break;
                default:
                    UnityEngine.Debug.LogWarning($"[GLabHub] Ignored frame type '{frame.Type}'.");
                    break;
            }
        }

        async Task OnClosedAsync(IGLabHubTransport transport, int closeCode, string reason)
        {
            lock (_lock)
            {
                if (!ReferenceEquals(_transport, transport)) return; // superseded or disposed
                _transport = null;
            }
            transport.Dispose();

            var terminal = GLabHubErrorCodes.FromCloseCode(closeCode);
            if (terminal.HasValue)
            {
                // 4401 / 4403: retrying with the same token cannot succeed (and 4403 is the geo block).
                LastError = new GLabHubException(terminal.Value, null);
                _pending.FailAll(terminal.Value, LastError.Message);
                SetState(GLabHubConnectionState.Stopped);
                return;
            }

            LastError = new GLabHubException(GLabHubErrorCode.Disconnected,
                string.IsNullOrEmpty(reason) ? $"closed ({closeCode})" : $"closed ({closeCode}): {reason}");
            _pending.FailAll(GLabHubErrorCode.Disconnected, LastError.Message);

            if (!_options.AutoReconnect || IsDisposed)
            {
                SetState(IsDisposed ? GLabHubConnectionState.Stopped : GLabHubConnectionState.Disconnected);
                return;
            }

            await ReconnectLoopAsync().ConfigureAwait(false);
        }

        async Task ReconnectLoopAsync()
        {
            for (var attempt = 1; !IsDisposed; attempt++)
            {
                SetState(GLabHubConnectionState.Reconnecting);
                try
                {
                    await _delay(_options.ReconnectPolicy.GetDelay(attempt), _lifetime.Token).ConfigureAwait(false);
                    await OpenAsync(_lifetime.Token).ConfigureAwait(false);
                    return;
                }
                catch (OperationCanceledException)
                {
                    return; // disposed
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                catch (Exception e)
                {
                    LastError = new GLabHubException(GLabHubErrorCode.Disconnected, $"reconnect #{attempt} failed: {e.Message}");
                }
            }
        }

        IGLabHubTransport CurrentTransportOrThrow()
        {
            lock (_lock)
            {
                if (_transport != null && _state == GLabHubConnectionState.Connected) return _transport;
            }
            throw LastError != null && GLabHubErrorCodes.IsTerminal(LastError.Code)
                ? new GLabHubException(LastError.Code, LastError.Message)
                : new GLabHubException(GLabHubErrorCode.Disconnected, "not connected to GLab-UnityHub");
        }

        bool IsDisposed
        {
            get
            {
                lock (_lock) return _disposed;
            }
        }

        void SetState(GLabHubConnectionState next)
        {
            lock (_lock)
            {
                if (_state == next) return;
                // Once disposed, only Stopped may be reported.
                if (_disposed && next != GLabHubConnectionState.Stopped) return;
                _state = next;
            }
            _dispatcher.Post(() => StateChanged?.Invoke(next));
        }

        void ThrowIfDisposed()
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(GLabHubConnection));
        }

        static void CloseAndDispose(IGLabHubTransport transport, int code, string reason)
        {
            // Best-effort close: the peer may already be gone, and Dispose must not block or throw.
            transport.CloseAsync(code, reason, CancellationToken.None).ContinueWith(_ => transport.Dispose(), TaskScheduler.Default);
        }
    }
}
