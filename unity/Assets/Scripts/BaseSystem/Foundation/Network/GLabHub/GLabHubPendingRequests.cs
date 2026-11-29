using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Foundation.GLabHub
{
    /// <summary>
    /// Correlates request ids with their result / error frames, with per-request timeouts.
    /// Thread-safe: <see cref="Complete"/> is called from the receive loop (thread pool),
    /// while callers await on the main thread.
    /// </summary>
    public sealed class GLabHubPendingRequests
    {
        readonly object _lock = new object();
        readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.Ordinal);

        sealed class Entry
        {
            public TaskCompletionSource<Dictionary<string, object>> Tcs;
            public CancellationTokenSource TimeoutCts;
            public CancellationTokenRegistration TimeoutRegistration;
            public string Method;
        }

        public int Count
        {
            get
            {
                lock (_lock) return _entries.Count;
            }
        }

        /// <summary>
        /// Registers <paramref name="id"/> and returns a task completed by <see cref="Complete"/>,
        /// or failed with <see cref="GLabHubErrorCode.Timeout"/> after <paramref name="timeout"/>.
        /// </summary>
        public Task<Dictionary<string, object>> Register(string id, string method, TimeSpan timeout)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id is required", nameof(id));

            var entry = new Entry
            {
                Tcs = new TaskCompletionSource<Dictionary<string, object>>(TaskCreationOptions.RunContinuationsAsynchronously),
                Method = method,
            };

            lock (_lock)
            {
                if (_entries.ContainsKey(id)) throw new InvalidOperationException($"duplicate request id: {id}");
                _entries[id] = entry;
            }

            if (timeout > TimeSpan.Zero && timeout != Timeout.InfiniteTimeSpan)
            {
                entry.TimeoutCts = new CancellationTokenSource(timeout);
                entry.TimeoutRegistration = entry.TimeoutCts.Token.Register(() =>
                    Fail(id, new GLabHubException(GLabHubErrorCode.Timeout, $"{method}: timed out after {timeout.TotalSeconds:0.#}s")));
            }

            return entry.Tcs.Task;
        }

        /// <summary>
        /// Resolves the pending request matching <paramref name="frame"/>.Id.
        /// Returns false when the id is unknown (late reply after timeout, or not ours).
        /// </summary>
        public bool Complete(GLabHubFrame frame)
        {
            if (frame == null || string.IsNullOrEmpty(frame.Id)) return false;
            if (frame.Kind != GLabHubFrameKind.Result && frame.Kind != GLabHubFrameKind.Error) return false;

            var entry = Take(frame.Id);
            if (entry == null) return false;

            if (frame.Kind == GLabHubFrameKind.Result)
            {
                entry.Tcs.TrySetResult(frame.Payload ?? new Dictionary<string, object>());
            }
            else
            {
                entry.Tcs.TrySetException(frame.ToException());
            }
            return true;
        }

        /// <summary>Fails one pending request (e.g. its send failed).</summary>
        public bool Fail(string id, Exception error)
        {
            var entry = Take(id);
            if (entry == null) return false;
            entry.Tcs.TrySetException(error);
            return true;
        }

        /// <summary>Fails every pending request (disconnect / dispose).</summary>
        public void FailAll(GLabHubErrorCode code, string message)
        {
            List<Entry> all;
            lock (_lock)
            {
                all = new List<Entry>(_entries.Values);
                _entries.Clear();
            }

            foreach (var entry in all)
            {
                Release(entry);
                entry.Tcs.TrySetException(new GLabHubException(code, message));
            }
        }

        Entry Take(string id)
        {
            Entry entry;
            lock (_lock)
            {
                if (!_entries.TryGetValue(id, out entry)) return null;
                _entries.Remove(id);
            }
            Release(entry);
            return entry;
        }

        static void Release(Entry entry)
        {
            entry.TimeoutRegistration.Dispose();
            entry.TimeoutCts?.Dispose();
        }
    }
}
