using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Foundation.GLabHub
{
    /// <summary>
    /// <c>breviarium.snapshot</c>: Breviarium's read API result passed through unchanged (read-only).
    /// Kept as a JSON tree so the view shows exactly Breviarium's fields.
    /// </summary>
    public sealed class GLabHubBreviariumApi
    {
        readonly IGLabHubInvoker _invoker;

        public GLabHubBreviariumApi(IGLabHubInvoker invoker)
        {
            _invoker = invoker ?? throw new ArgumentNullException(nameof(invoker));
        }

        /// <param name="project">Null for Breviarium's default (all projects).</param>
        public UniTask<Dictionary<string, object>> SnapshotAsync(string project = null, CancellationToken ct = default)
        {
            var payload = new Dictionary<string, object>();
            if (!string.IsNullOrEmpty(project)) payload["project"] = project;
            return _invoker.InvokeAsync(GLabHubMethods.BreviariumSnapshot, payload, ct);
        }
    }
}
