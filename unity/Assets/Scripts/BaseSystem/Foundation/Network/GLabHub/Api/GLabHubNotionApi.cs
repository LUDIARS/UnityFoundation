using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Foundation.GLabHub
{
    /// <summary><c>notion.board.*</c>: query / update / create cards on allow-listed boards.</summary>
    public sealed class GLabHubNotionApi
    {
        readonly IGLabHubInvoker _invoker;

        public GLabHubNotionApi(IGLabHubInvoker invoker)
        {
            _invoker = invoker ?? throw new ArgumentNullException(nameof(invoker));
        }

        public async UniTask<GLabHubNotionPage> QueryAsync(string boardId, string cursor = null, CancellationToken ct = default)
        {
            Require(boardId, nameof(boardId));
            var payload = new Dictionary<string, object> { ["boardId"] = boardId };
            if (!string.IsNullOrEmpty(cursor)) payload["cursor"] = cursor;

            var result = await _invoker.InvokeAsync(GLabHubMethods.NotionBoardQuery, payload, ct);
            return GLabHubNotionPage.FromJson(result);
        }

        /// <summary>Updates only the fields given (null = unchanged). Returns the page id.</summary>
        public async UniTask<string> UpdateAsync(string boardId, string pageId, string title = null, string status = null, string due = null, CancellationToken ct = default)
        {
            Require(boardId, nameof(boardId));
            Require(pageId, nameof(pageId));
            if (title == null && status == null && due == null) throw new ArgumentException("nothing to update");

            var payload = new Dictionary<string, object> { ["boardId"] = boardId, ["pageId"] = pageId };
            if (title != null) payload["title"] = title;
            if (status != null) payload["status"] = status;
            if (due != null) payload["due"] = due;

            var result = await _invoker.InvokeAsync(GLabHubMethods.NotionBoardUpdate, payload, ct);
            return GLabHubJsonAccess.Str(result, "pageId");
        }

        /// <summary>Creates a card. Returns the new page id.</summary>
        public async UniTask<string> CreateAsync(string boardId, string title, string status = null, CancellationToken ct = default)
        {
            Require(boardId, nameof(boardId));
            if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("title is required", nameof(title));

            var payload = new Dictionary<string, object> { ["boardId"] = boardId, ["title"] = title };
            if (!string.IsNullOrEmpty(status)) payload["status"] = status;

            var result = await _invoker.InvokeAsync(GLabHubMethods.NotionBoardCreate, payload, ct);
            return GLabHubJsonAccess.Str(result, "pageId");
        }

        static void Require(string value, string name)
        {
            if (string.IsNullOrEmpty(value)) throw new ArgumentException($"{name} is required", name);
        }
    }
}
