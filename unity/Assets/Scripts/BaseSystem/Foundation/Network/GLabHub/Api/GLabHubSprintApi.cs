using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Foundation.GLabHub
{
    /// <summary>
    /// <c>sprint.*</c> (Terpsichore): the current sprint from Actio, same aggregation as Breviarium's
    /// cross-project sprints. Status changes are limited by the Hub to the user's own tasks.
    /// </summary>
    public sealed class GLabHubSprintApi
    {
        readonly IGLabHubInvoker _invoker;

        public GLabHubSprintApi(IGLabHubInvoker invoker)
        {
            _invoker = invoker ?? throw new ArgumentNullException(nameof(invoker));
        }

        public async UniTask<GLabHubSprintSnapshot> CurrentAsync(string project, CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(project)) throw new ArgumentException("project is required", nameof(project));
            var result = await _invoker.InvokeAsync(GLabHubMethods.SprintCurrent, new Dictionary<string, object> { ["project"] = project }, ct);
            return GLabHubSprintSnapshot.FromJson(result);
        }

        /// <returns>The Hub's result payload (shape not fixed by the contract).</returns>
        public UniTask<Dictionary<string, object>> UpdateTaskStatusAsync(string taskId, string status, CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(taskId)) throw new ArgumentException("taskId is required", nameof(taskId));
            if (string.IsNullOrEmpty(status)) throw new ArgumentException("status is required", nameof(status));
            var payload = new Dictionary<string, object> { ["taskId"] = taskId, ["status"] = status };
            return _invoker.InvokeAsync(GLabHubMethods.SprintTasksUpdate, payload, ct);
        }
    }
}
