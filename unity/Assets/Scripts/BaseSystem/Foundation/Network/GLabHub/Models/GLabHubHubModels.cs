using System.Collections.Generic;
using static Foundation.GLabHub.GLabHubJsonAccess;

namespace Foundation.GLabHub
{
    /// <summary><c>hub.whoami</c> result.</summary>
    public sealed class GLabHubWhoAmI
    {
        public string DiscordUserId;
        public string DisplayName;
        public string GuildId;
        public string TokenLabel;
        public string ExpiresAt;

        public static GLabHubWhoAmI FromJson(Dictionary<string, object> o)
        {
            return new GLabHubWhoAmI
            {
                DiscordUserId = Str(o, "discordUserId"),
                DisplayName = Str(o, "displayName"),
                GuildId = Str(o, "guildId"),
                TokenLabel = Str(o, "tokenLabel"),
                ExpiresAt = Str(o, "expiresAt"),
            };
        }
    }

    /// <summary>An allow-listed Notion board (<c>id</c>, <c>name</c>).</summary>
    public sealed class GLabHubNotionBoardRef
    {
        public string Id;
        public string Name;

        public static GLabHubNotionBoardRef FromJson(Dictionary<string, object> o)
        {
            return new GLabHubNotionBoardRef { Id = Str(o, "id"), Name = Str(o, "name") };
        }
    }

    /// <summary><c>hub.capabilities</c> result.</summary>
    public sealed class GLabHubCapabilities
    {
        public List<string> Methods = new List<string>();
        public List<GLabHubNotionBoardRef> NotionBoards = new List<GLabHubNotionBoardRef>();

        /// <summary>Project identifiers; object entries are reduced to their id / name.</summary>
        public List<string> BreviariumProjects = new List<string>();

        public bool Supports(string method) => Methods.Contains(method);

        public static GLabHubCapabilities FromJson(Dictionary<string, object> o)
        {
            return new GLabHubCapabilities
            {
                Methods = StrList(o, "methods", "name"),
                NotionBoards = ObjList(o, "notionBoards", GLabHubNotionBoardRef.FromJson),
                BreviariumProjects = StrList(o, "breviariumProjects", "id", "name", "project"),
            };
        }
    }
}
