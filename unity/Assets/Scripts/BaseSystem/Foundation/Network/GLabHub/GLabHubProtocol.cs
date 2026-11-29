namespace Foundation.GLabHub
{
    /// <summary>
    /// Wire constants of the GLab-UnityHub contract v1 (shared with the Concordia side).
    /// Do not change names here without changing the contract.
    /// </summary>
    public static class GLabHubProtocol
    {
        public const int Version = 1;

        /// <summary>WebSocket path on the Hub.</summary>
        public const string WebSocketPath = "/v1/glab-unity/ws";

        /// <summary>HTTP path for Melpomene reports with log attachments.</summary>
        public const string MelpomeneReportsPath = "/v1/glab-unity/melpomene/reports";

        /// <summary>HTTP health check path.</summary>
        public const string HealthPath = "/health";

        /// <summary>Maximum frame size accepted by the Hub (64 KiB).</summary>
        public const int MaxFrameBytes = 64 * 1024;

        /// <summary>Maximum Melpomene report body accepted by the Hub (5 MiB).</summary>
        public const int MaxReportBytes = 5 * 1024 * 1024;

        /// <summary>Close code: missing / revoked / expired / unknown token.</summary>
        public const int CloseUnauthorized = 4401;

        /// <summary>Close code: user left GLab, or geo policy = block.</summary>
        public const int CloseForbidden = 4403;
    }

    /// <summary>Frame <c>type</c> values that are not method names.</summary>
    public static class GLabHubFrameTypes
    {
        public const string Auth = "auth";
        public const string Result = "result";
        public const string Error = "error";
        public const string Event = "event";
    }

    /// <summary>Method names (frame <c>type</c> of requests).</summary>
    public static class GLabHubMethods
    {
        public const string HubWhoAmI = "hub.whoami";
        public const string HubCapabilities = "hub.capabilities";

        public const string DiscordChannelsList = "discord.channels.list";
        public const string DiscordMessagesList = "discord.messages.list";
        public const string DiscordMessagesPost = "discord.messages.post";
        public const string DiscordReactionsAdd = "discord.reactions.add";
        public const string DiscordSubscribe = "discord.subscribe";
        public const string DiscordUnsubscribe = "discord.unsubscribe";

        public const string BreviariumSnapshot = "breviarium.snapshot";

        public const string NotionBoardQuery = "notion.board.query";
        public const string NotionBoardUpdate = "notion.board.update";
        public const string NotionBoardCreate = "notion.board.create";

        public const string MelpomeneReport = "melpomene.report";

        public const string SprintCurrent = "sprint.current";
        public const string SprintTasksUpdate = "sprint.tasks.update";

        public const string CalliopeProduct = "calliope.product";
        public const string CalliopeRefresh = "calliope.refresh";

        public const string SpecList = "spec.list";
        public const string SpecGet = "spec.get";
        public const string SpecReview = "spec.review";
    }

    /// <summary>Event names pushed by the Hub (<c>payload.event</c>).</summary>
    public static class GLabHubEvents
    {
        public const string DiscordMessage = "discord.message";
        public const string CalliopeUpdated = "calliope.updated";
    }
}
