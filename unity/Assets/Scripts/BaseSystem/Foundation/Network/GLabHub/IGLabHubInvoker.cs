using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Foundation.GLabHub
{
    /// <summary>What the typed API groups need from the client: send a method, listen to events.</summary>
    public interface IGLabHubInvoker
    {
        UniTask<Dictionary<string, object>> InvokeAsync(string method, IDictionary<string, object> payload, CancellationToken ct = default);

        IDisposable OnEvent(string eventName, Action<Dictionary<string, object>> handler);

        /// <summary>Raised on the main thread after every successful (re)connect.</summary>
        event Action Connected;
    }
}
