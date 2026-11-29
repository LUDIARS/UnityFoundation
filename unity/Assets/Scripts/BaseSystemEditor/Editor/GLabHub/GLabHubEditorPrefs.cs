using System;
using Foundation.GLabHub;
using UnityEditor;

namespace Foundation.GLabHubEditor
{
    /// <summary>
    /// Per-user settings of the GLab Hub window, stored in EditorPrefs (the OS user's registry /
    /// plist) — never in Assets, ProjectSettings or the repository, so the token is not committed.
    /// </summary>
    public static class GLabHubEditorPrefs
    {
        const string Prefix = "LUDIARS.Foundation.GLabHub.";
        const string UrlKey = Prefix + "Url";
        const string UseLoopbackKey = Prefix + "UseLoopback";
        const string LoopbackPortKey = Prefix + "LoopbackPort";
        const string TokenKey = Prefix + "Token";
        const string AuthModeKey = Prefix + "AuthMode";
        const string ProjectKey = Prefix + "Project";
        const string NotionBoardKey = Prefix + "NotionBoard";

        public static string Url
        {
            get => EditorPrefs.GetString(UrlKey, string.Empty);
            set => EditorPrefs.SetString(UrlKey, value ?? string.Empty);
        }

        /// <summary>Connect to the Hub on this PC (ws://127.0.0.1:&lt;port&gt;). Default; the public URL is the alternative.</summary>
        public static bool UseLoopback
        {
            get => EditorPrefs.GetBool(UseLoopbackKey, true);
            set => EditorPrefs.SetBool(UseLoopbackKey, value);
        }

        /// <summary>Hub port on loopback; 0 = not entered (see Concordia's excubitor.catalog.yaml).</summary>
        public static int LoopbackPort
        {
            get => EditorPrefs.GetInt(LoopbackPortKey, 0);
            set => EditorPrefs.SetInt(LoopbackPortKey, value);
        }

        /// <summary>
        /// The WebSocket URL to use, from the loopback port or the public URL. Null with a reason when
        /// not configured.
        /// </summary>
        public static Uri ResolveWebSocketUrl(out string problem)
        {
            problem = null;
            if (UseLoopback)
            {
                var port = LoopbackPort;
                if (port >= 1 && port <= 65535) return GLabHubEndpoints.LoopbackWebSocketUrl(port);
                problem = "ローカル Hub のポートが未入力です (Concordia の excubitor.catalog.yaml の concordia-glab-unity-hub)。";
                return null;
            }

            if (GLabHubEndpoints.TryNormalizeWebSocketUrl(Url, out var url)) return url;
            problem = "公開 Hub の URL が不正です (例: wss://<hub>/v1/glab-unity/ws)。";
            return null;
        }

        public static string Token
        {
            get => EditorPrefs.GetString(TokenKey, string.Empty);
            set => EditorPrefs.SetString(TokenKey, value ?? string.Empty);
        }

        public static bool HasToken => !string.IsNullOrEmpty(Token);

        public static GLabHubAuthMode AuthMode
        {
            get => (GLabHubAuthMode)EditorPrefs.GetInt(AuthModeKey, (int)GLabHubAuthMode.Header);
            set => EditorPrefs.SetInt(AuthModeKey, (int)value);
        }

        /// <summary>Project used by the Breviarium / Sprint / Calliope / Spec tabs.</summary>
        public static string Project
        {
            get => EditorPrefs.GetString(ProjectKey, string.Empty);
            set => EditorPrefs.SetString(ProjectKey, value ?? string.Empty);
        }

        public static string NotionBoard
        {
            get => EditorPrefs.GetString(NotionBoardKey, string.Empty);
            set => EditorPrefs.SetString(NotionBoardKey, value ?? string.Empty);
        }

        public static void ClearToken()
        {
            EditorPrefs.DeleteKey(TokenKey);
        }
    }
}
