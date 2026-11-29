using System.Collections.Generic;
using static Foundation.GLabHub.GLabHubJsonAccess;

namespace Foundation.GLabHub
{
    public sealed class GLabHubUxValue
    {
        public string Id;
        public string Statement;
        public string Status;

        public static GLabHubUxValue FromJson(Dictionary<string, object> o)
        {
            return new GLabHubUxValue { Id = Str(o, "id"), Statement = Str(o, "statement"), Status = Str(o, "status") };
        }
    }

    public sealed class GLabHubDomain
    {
        public string Name;
        public string Role;

        /// <summary>Names of related domains (object entries reduced to target / name).</summary>
        public List<string> Relations = new List<string>();

        public static GLabHubDomain FromJson(Dictionary<string, object> o)
        {
            return new GLabHubDomain
            {
                Name = Str(o, "name"),
                Role = Str(o, "role"),
                Relations = StrList(o, "relations", "target", "name", "to"),
            };
        }
    }

    public sealed class GLabHubSource
    {
        public string Name;
        public string FetchedAt;

        public static GLabHubSource FromJson(Dictionary<string, object> o)
        {
            return new GLabHubSource { Name = Str(o, "name"), FetchedAt = Str(o, "fetchedAt") };
        }
    }

    /// <summary>
    /// <c>calliope.product</c> result: Calliope's write-up of product state and UX understanding.
    /// LLM output — always a draft (<see cref="Draft"/>); the UI must label it as such.
    /// </summary>
    public sealed class GLabHubCalliopeProduct
    {
        public string Project;
        public string Summary;
        public string Phase;
        public List<GLabHubUxValue> UxValues = new List<GLabHubUxValue>();
        public List<GLabHubDomain> Domains = new List<GLabHubDomain>();
        public List<string> OpenQuestions = new List<string>();
        public List<GLabHubSource> Sources = new List<GLabHubSource>();
        public bool Draft = true;
        public string GeneratedAt;

        public static GLabHubCalliopeProduct FromJson(Dictionary<string, object> o)
        {
            return new GLabHubCalliopeProduct
            {
                Project = Str(o, "project"),
                Summary = Str(o, "summary"),
                Phase = Str(o, "phase"),
                UxValues = ObjList(o, "uxValues", GLabHubUxValue.FromJson),
                Domains = ObjList(o, "domains", GLabHubDomain.FromJson),
                OpenQuestions = StrList(o, "openQuestions", "question", "text"),
                Sources = ObjList(o, "sources", GLabHubSource.FromJson),
                // Missing flag is treated as draft: generated content is never presented as approved.
                Draft = Bool(o, "draft", true),
                GeneratedAt = Str(o, "generatedAt"),
            };
        }
    }
}
