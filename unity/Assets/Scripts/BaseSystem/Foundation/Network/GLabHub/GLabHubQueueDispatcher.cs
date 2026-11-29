using System;
using System.Collections.Concurrent;

namespace Foundation.GLabHub
{
    /// <summary>
    /// Queues callbacks until <see cref="Pump"/> is called (e.g. from Update / EditorApplication.update).
    /// Explicit choice for hosts without a SynchronizationContext, and for deterministic tests.
    /// </summary>
    public sealed class GLabHubQueueDispatcher : IGLabHubDispatcher
    {
        readonly ConcurrentQueue<Action> _queue = new ConcurrentQueue<Action>();

        public int Pending => _queue.Count;

        public void Post(Action action)
        {
            _queue.Enqueue(action);
        }

        /// <summary>Runs queued callbacks on the calling thread. Returns how many ran.</summary>
        public int Pump()
        {
            var n = 0;
            while (_queue.TryDequeue(out var action))
            {
                action();
                n++;
            }
            return n;
        }
    }
}
