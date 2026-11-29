namespace Foundation.GLabHub
{
    /// <summary>
    /// Error codes. The first seven mirror the contract's wire codes; the rest are client-local.
    /// </summary>
    public enum GLabHubErrorCode
    {
        // --- contract wire codes ---
        Unauthorized,
        Forbidden,
        NotFound,
        InvalidRequest,
        RateLimited,
        UpstreamUnavailable,
        Internal,

        // --- client-local ---
        /// <summary>No response within the request timeout.</summary>
        Timeout,
        /// <summary>The connection dropped before a response arrived.</summary>
        Disconnected,
        /// <summary>Unrecognised wire code (forward compatibility).</summary>
        Unknown,
    }

    /// <summary>Conversion between wire strings, close codes and <see cref="GLabHubErrorCode"/>.</summary>
    public static class GLabHubErrorCodes
    {
        public static GLabHubErrorCode FromWire(string code)
        {
            switch (code)
            {
                case "unauthorized": return GLabHubErrorCode.Unauthorized;
                case "forbidden": return GLabHubErrorCode.Forbidden;
                case "not_found": return GLabHubErrorCode.NotFound;
                case "invalid_request": return GLabHubErrorCode.InvalidRequest;
                case "rate_limited": return GLabHubErrorCode.RateLimited;
                case "upstream_unavailable": return GLabHubErrorCode.UpstreamUnavailable;
                case "internal": return GLabHubErrorCode.Internal;
                default: return GLabHubErrorCode.Unknown;
            }
        }

        public static string ToWire(GLabHubErrorCode code)
        {
            switch (code)
            {
                case GLabHubErrorCode.Unauthorized: return "unauthorized";
                case GLabHubErrorCode.Forbidden: return "forbidden";
                case GLabHubErrorCode.NotFound: return "not_found";
                case GLabHubErrorCode.InvalidRequest: return "invalid_request";
                case GLabHubErrorCode.RateLimited: return "rate_limited";
                case GLabHubErrorCode.UpstreamUnavailable: return "upstream_unavailable";
                case GLabHubErrorCode.Internal: return "internal";
                case GLabHubErrorCode.Timeout: return "timeout";
                case GLabHubErrorCode.Disconnected: return "disconnected";
                default: return "unknown";
            }
        }

        /// <summary>
        /// Maps a WebSocket close status to an error code. Returns null for closes that are not
        /// auth failures (normal close, network drop) — those are retried.
        /// </summary>
        public static GLabHubErrorCode? FromCloseCode(int closeCode)
        {
            switch (closeCode)
            {
                case GLabHubProtocol.CloseUnauthorized: return GLabHubErrorCode.Unauthorized;
                case GLabHubProtocol.CloseForbidden: return GLabHubErrorCode.Forbidden;
                default: return null;
            }
        }

        /// <summary>Whether a failure with this code should stop automatic reconnection.</summary>
        public static bool IsTerminal(GLabHubErrorCode code)
        {
            return code == GLabHubErrorCode.Unauthorized || code == GLabHubErrorCode.Forbidden;
        }

        /// <summary>
        /// Shown on close 4403. The Hub's geo policy defaults to block (contract change 2026-11-26),
        /// so the overseas case is stated first; 4403 is also used when the user left the GLab server.
        /// </summary>
        public const string ForbiddenMessage = "日本国外からの接続は許可されていません (または GLab の Discord サーバーに参加していません)。";

        /// <summary>Japanese message for UI display.</summary>
        public static string Describe(GLabHubErrorCode code)
        {
            switch (code)
            {
                case GLabHubErrorCode.Unauthorized: return "トークンが無効です (未発行・失効・期限切れ)。Discord で /glab-unity-token issue を実行して再発行してください。";
                case GLabHubErrorCode.Forbidden: return ForbiddenMessage;
                case GLabHubErrorCode.NotFound: return "対象が見つかりません。";
                case GLabHubErrorCode.InvalidRequest: return "要求の形式が不正です。";
                case GLabHubErrorCode.RateLimited: return "要求が多すぎます。しばらく待ってから再試行してください。";
                case GLabHubErrorCode.UpstreamUnavailable: return "連携先 (Discord / Notion / Breviarium など) に接続できません。";
                case GLabHubErrorCode.Internal: return "Hub 内部でエラーが発生しました。";
                case GLabHubErrorCode.Timeout: return "応答がタイムアウトしました。";
                case GLabHubErrorCode.Disconnected: return "Hub との接続が切れました。";
                default: return "不明なエラーです。";
            }
        }
    }
}
