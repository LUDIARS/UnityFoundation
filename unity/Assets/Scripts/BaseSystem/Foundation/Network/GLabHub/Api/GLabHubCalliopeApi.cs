using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Foundation.GLabHub
{
    /// <summary>
    /// <c>calliope.*</c>: Calliope's draft write-up of the product state and UX understanding.
    /// <see cref="RefreshAsync"/> only queues generation (max once per hour per project);
    /// completion arrives as <see cref="Updated"/>.
    /// </summary>
    public sealed class GLabHubCalliopeApi
    {
        readonly IGLabHubInvoker _invoker;

        /// <summary>Raised on the main thread with the event data of <c>calliope.updated</c>.</summary>
        public event Action<Dictionary<string, object>> Updated;

        public GLabHubCalliopeApi(IGLabHubInvoker invoker)
        {
            _invoker = invoker ?? throw new ArgumentNullException(nameof(invoker));
            _invoker.OnEvent(GLabHubEvents.CalliopeUpdated, data => Updated?.Invoke(data));
        }

        public async UniTask<GLabHubCalliopeProduct> ProductAsync(string project, CancellationToken ct = default)
        {
            var result = await _invoker.InvokeAsync(GLabHubMethods.CalliopeProduct, ProjectPayload(project), ct);
            return GLabHubCalliopeProduct.FromJson(result);
        }

        /// <summary>Requests regeneration. Fails with RateLimited inside the hourly window.</summary>
        public UniTask<Dictionary<string, object>> RefreshAsync(string project, CancellationToken ct = default)
        {
            return _invoker.InvokeAsync(GLabHubMethods.CalliopeRefresh, ProjectPayload(project), ct);
        }

        static Dictionary<string, object> ProjectPayload(string project)
        {
            if (string.IsNullOrEmpty(project)) throw new ArgumentException("project is required", nameof(project));
            return new Dictionary<string, object> { ["project"] = project };
        }
    }
}
