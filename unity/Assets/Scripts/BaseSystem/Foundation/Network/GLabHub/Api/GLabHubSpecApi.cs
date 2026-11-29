using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Foundation.GLabHub
{
    /// <summary>
    /// <c>spec.*</c>: Praeforma draft spec fragments generated from PR hooks, and their review
    /// (relayed to Praeforma's accept/reject API as the token owner's action).
    /// </summary>
    public sealed class GLabHubSpecApi
    {
        readonly IGLabHubInvoker _invoker;

        public GLabHubSpecApi(IGLabHubInvoker invoker)
        {
            _invoker = invoker ?? throw new ArgumentNullException(nameof(invoker));
        }

        public async UniTask<List<GLabHubSpecItem>> ListAsync(string project, CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(project)) throw new ArgumentException("project is required", nameof(project));
            var result = await _invoker.InvokeAsync(GLabHubMethods.SpecList, new Dictionary<string, object> { ["project"] = project }, ct);
            return GLabHubJsonAccess.ObjList(result, "items", GLabHubSpecItem.FromJson);
        }

        public async UniTask<GLabHubSpecDocument> GetAsync(string id, CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id is required", nameof(id));
            var result = await _invoker.InvokeAsync(GLabHubMethods.SpecGet, new Dictionary<string, object> { ["id"] = id }, ct);
            return GLabHubSpecDocument.FromJson(result);
        }

        public UniTask<Dictionary<string, object>> ReviewAsync(string id, GLabHubSpecDecision decision, string comment = null, CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id is required", nameof(id));
            var payload = new Dictionary<string, object>
            {
                ["id"] = id,
                ["decision"] = decision == GLabHubSpecDecision.Accept ? "accept" : "reject",
            };
            if (!string.IsNullOrWhiteSpace(comment)) payload["comment"] = comment;
            return _invoker.InvokeAsync(GLabHubMethods.SpecReview, payload, ct);
        }
    }
}
