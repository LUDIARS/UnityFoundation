using System.Collections.Generic;
using static Foundation.GLabHub.GLabHubJsonAccess;

namespace Foundation.GLabHub
{
    /// <summary>Review status of a Praeforma spec fragment.</summary>
    public static class GLabHubSpecStatus
    {
        public const string Draft = "draft";
        public const string Accepted = "accepted";
        public const string Rejected = "rejected";
    }

    /// <summary><c>spec.review</c> decision.</summary>
    public enum GLabHubSpecDecision
    {
        Accept,
        Reject,
    }

    /// <summary><c>spec.list</c> item.</summary>
    public sealed class GLabHubSpecItem
    {
        public string Id;
        public string Title;
        public string Status;
        public string PrUrl;
        public string UpdatedAt;

        public static GLabHubSpecItem FromJson(Dictionary<string, object> o)
        {
            return new GLabHubSpecItem
            {
                Id = Str(o, "id"),
                Title = Str(o, "title"),
                Status = Str(o, "status"),
                PrUrl = Str(o, "prUrl"),
                UpdatedAt = Str(o, "updatedAt"),
            };
        }
    }

    /// <summary><c>spec.get</c> result. The contract only fixes "本文"; known body keys are probed in order.</summary>
    public sealed class GLabHubSpecDocument
    {
        static readonly string[] BodyKeys = { "body", "content", "markdown", "text" };

        public string Id;
        public string Title;
        public string Status;
        public string PrUrl;
        public string Body;
        public string UpdatedAt;

        /// <summary>The full payload, for fields this client does not model.</summary>
        public Dictionary<string, object> Raw;

        public static GLabHubSpecDocument FromJson(Dictionary<string, object> o)
        {
            string body = null;
            foreach (var key in BodyKeys)
            {
                body = Str(o, key);
                if (body != null) break;
            }

            return new GLabHubSpecDocument
            {
                Id = Str(o, "id"),
                Title = Str(o, "title"),
                Status = Str(o, "status"),
                PrUrl = Str(o, "prUrl"),
                // No recognised body key: show the payload itself rather than an empty pane.
                Body = body ?? GLabHubJsonWriter.WritePretty(o),
                UpdatedAt = Str(o, "updatedAt"),
                Raw = o,
            };
        }
    }
}
