using System;
using System.Collections.Generic;

namespace Foundation.GLabHub
{
    /// <summary>
    /// Routes Hub events by name to subscribers. Called on the main thread only (after dispatch),
    /// so no locking. A throwing handler is logged and does not stop the others.
    /// </summary>
    public sealed class GLabHubEventRouter
    {
        readonly Dictionary<string, List<Action<Dictionary<string, object>>>> _handlers =
            new Dictionary<string, List<Action<Dictionary<string, object>>>>(StringComparer.Ordinal);

        /// <summary>Subscribes to <paramref name="eventName"/>; dispose the result to unsubscribe.</summary>
        public IDisposable Subscribe(string eventName, Action<Dictionary<string, object>> handler)
        {
            if (string.IsNullOrEmpty(eventName)) throw new ArgumentException("eventName is required", nameof(eventName));
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            if (!_handlers.TryGetValue(eventName, out var list))
            {
                list = new List<Action<Dictionary<string, object>>>();
                _handlers[eventName] = list;
            }
            list.Add(handler);
            return new Subscription(this, eventName, handler);
        }

        public void Dispatch(string eventName, Dictionary<string, object> data)
        {
            if (string.IsNullOrEmpty(eventName) || !_handlers.TryGetValue(eventName, out var list)) return;

            // Copy: handlers may unsubscribe while being invoked.
            foreach (var handler in list.ToArray())
            {
                try
                {
                    handler(data);
                }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogException(e);
                }
            }
        }

        void Unsubscribe(string eventName, Action<Dictionary<string, object>> handler)
        {
            if (_handlers.TryGetValue(eventName, out var list)) list.Remove(handler);
        }

        sealed class Subscription : IDisposable
        {
            GLabHubEventRouter _owner;
            readonly string _eventName;
            readonly Action<Dictionary<string, object>> _handler;

            public Subscription(GLabHubEventRouter owner, string eventName, Action<Dictionary<string, object>> handler)
            {
                _owner = owner;
                _eventName = eventName;
                _handler = handler;
            }

            public void Dispose()
            {
                _owner?.Unsubscribe(_eventName, _handler);
                _owner = null;
            }
        }
    }
}
