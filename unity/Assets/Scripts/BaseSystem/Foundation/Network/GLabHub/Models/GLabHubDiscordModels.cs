using System.Collections.Generic;
using static Foundation.GLabHub.GLabHubJsonAccess;

namespace Foundation.GLabHub
{
    /// <summary>A text channel or thread the user can read (<c>discord.channels.list</c>).</summary>
    public sealed class GLabHubDiscordChannel
    {
        public string Id;
        public string Name;
        public string ParentId;

        /// <summary>e.g. "text" / "thread" (as sent by the Hub).</summary>
        public string Kind;

        public static GLabHubDiscordChannel FromJson(Dictionary<string, object> o)
        {
            return new GLabHubDiscordChannel
            {
                Id = Str(o, "id"),
                Name = Str(o, "name"),
                ParentId = Str(o, "parentId"),
                Kind = Str(o, "kind"),
            };
        }
    }

    public sealed class GLabHubDiscordAttachment
    {
        public string Name;
        public string Url;

        public static GLabHubDiscordAttachment FromJson(Dictionary<string, object> o)
        {
            return new GLabHubDiscordAttachment { Name = Str(o, "name"), Url = Str(o, "url") };
        }
    }

    /// <summary>One message (<c>discord.messages.list</c> item and <c>discord.message</c> event data).</summary>
    public sealed class GLabHubDiscordMessage
    {
        public string Id;
        public string AuthorName;
        public string Content;
        public string CreatedAt;
        public List<GLabHubDiscordAttachment> Attachments = new List<GLabHubDiscordAttachment>();
        public string ReplyTo;

        /// <summary>Channel of an event; not part of the list item shape, filled by the API from context.</summary>
        public string ChannelId;

        public static GLabHubDiscordMessage FromJson(Dictionary<string, object> o)
        {
            return new GLabHubDiscordMessage
            {
                Id = Str(o, "id"),
                AuthorName = Str(o, "authorName"),
                Content = Str(o, "content"),
                CreatedAt = Str(o, "createdAt"),
                Attachments = ObjList(o, "attachments", GLabHubDiscordAttachment.FromJson),
                ReplyTo = Str(o, "replyTo"),
                ChannelId = Str(o, "channelId"),
            };
        }
    }
}
