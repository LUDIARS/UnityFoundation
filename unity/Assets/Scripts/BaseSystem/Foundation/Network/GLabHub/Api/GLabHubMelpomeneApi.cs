using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Foundation.GLabHub
{
    /// <summary>
    /// <c>melpomene.report</c> over WebSocket (body only, no logs). Reports with log attachments go
    /// through HTTP — see <c>Foundation.Melpomene.MelpomeneGLabHubTarget</c>.
    /// </summary>
    public sealed class GLabHubMelpomeneApi
    {
        readonly IGLabHubInvoker _invoker;

        public GLabHubMelpomeneApi(IGLabHubInvoker invoker)
        {
            _invoker = invoker ?? throw new ArgumentNullException(nameof(invoker));
        }

        /// <param name="repo">"owner/name"; must be in the Hub's <c>glabUnityHub.melpomeneRepos</c> allow-list.</param>
        /// <returns>The created issue URL.</returns>
        public async UniTask<string> ReportAsync(
            string title,
            string body,
            string category,
            string priority,
            IEnumerable<string> labels,
            string repo,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("title is required", nameof(title));
            if (string.IsNullOrWhiteSpace(repo)) throw new ArgumentException("repo is required", nameof(repo));

            var payload = new Dictionary<string, object>
            {
                ["title"] = title,
                ["body"] = body ?? string.Empty,
                ["category"] = category ?? string.Empty,
                ["priority"] = priority ?? string.Empty,
                ["labels"] = labels != null ? new List<string>(labels) : new List<string>(),
                ["repo"] = repo,
            };

            var result = await _invoker.InvokeAsync(GLabHubMethods.MelpomeneReport, payload, ct);
            return GLabHubJsonAccess.Str(result, "issueUrl");
        }
    }
}
