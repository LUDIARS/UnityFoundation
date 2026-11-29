using System;
using System.Threading;

namespace Foundation.GLabHub
{
    /// <summary>Posts to a captured <see cref="SynchronizationContext"/> (Unity main thread in Player and Editor).</summary>
    public sealed class GLabHubSynchronizationContextDispatcher : IGLabHubDispatcher
    {
        readonly SynchronizationContext _context;

        public GLabHubSynchronizationContextDispatcher(SynchronizationContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public void Post(Action action)
        {
            _context.Post(_ => action(), null);
        }

        /// <summary>
        /// Captures the current SynchronizationContext. Must be called on the Unity main thread.
        /// Throws instead of silently degrading: without a context, events would never be delivered.
        /// Hosts without one pass a <see cref="GLabHubQueueDispatcher"/> explicitly and pump it.
        /// </summary>
        public static GLabHubSynchronizationContextDispatcher CaptureCurrent()
        {
            var ctx = SynchronizationContext.Current;
            if (ctx == null)
            {
                throw new InvalidOperationException(
                    "GLabHub: no SynchronizationContext on this thread. Create the client on the Unity main thread, " +
                    "or pass a GLabHubQueueDispatcher and call Pump() every frame.");
            }
            return new GLabHubSynchronizationContextDispatcher(ctx);
        }
    }
}
