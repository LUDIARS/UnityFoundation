using System.Collections.Generic;
using static Foundation.GLabHub.GLabHubJsonAccess;

namespace Foundation.GLabHub
{
    /// <summary>A task card on an allow-listed Notion board.</summary>
    public sealed class GLabHubNotionItem
    {
        public string PageId;
        public string Title;
        public string Status;
        public List<string> Assignees = new List<string>();
        public string Due;
        public string Url;

        public static GLabHubNotionItem FromJson(Dictionary<string, object> o)
        {
            return new GLabHubNotionItem
            {
                PageId = Str(o, "pageId"),
                Title = Str(o, "title"),
                Status = Str(o, "status"),
                Assignees = StrList(o, "assignees", "name", "displayName", "id"),
                Due = Str(o, "due"),
                Url = Str(o, "url"),
            };
        }
    }

    /// <summary><c>notion.board.query</c> result page.</summary>
    public sealed class GLabHubNotionPage
    {
        public List<GLabHubNotionItem> Items = new List<GLabHubNotionItem>();

        /// <summary>Null when there are no more pages.</summary>
        public string NextCursor;

        public static GLabHubNotionPage FromJson(Dictionary<string, object> o)
        {
            return new GLabHubNotionPage
            {
                Items = ObjList(o, "items", GLabHubNotionItem.FromJson),
                NextCursor = Str(o, "nextCursor"),
            };
        }
    }
}
