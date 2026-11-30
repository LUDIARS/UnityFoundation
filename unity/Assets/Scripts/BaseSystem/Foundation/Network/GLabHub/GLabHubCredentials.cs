using System;
using System.IO;

namespace Foundation.GLabHub
{
    /// <summary>
    /// Resolves the Hub URL and token from per-user sources only — never from Assets, ProjectSettings
    /// or the repository. Order:
    /// <list type="number">
    /// <item>a registered provider (the Editor registers EditorPrefs at load time),</item>
    /// <item>environment variables <c>GLAB_UNITY_HUB_URL</c> / <c>GLAB_UNITY_HUB_TOKEN</c>,</item>
    /// <item>files in the user folder: <c>~/.glab-unity-hub/url</c> / <c>~/.glab-unity-hub/token</c>.</item>
    /// </list>
    /// Each is an explicit user-chosen source; when none is set the result is null and callers fail fast.
    /// </summary>
    public static class GLabHubCredentials
    {
        public const string TokenEnvVar = "GLAB_UNITY_HUB_TOKEN";
        public const string UrlEnvVar = "GLAB_UNITY_HUB_URL";
        public const string UserFolderName = ".glab-unity-hub";

        /// <summary>Set by the Editor (EditorPrefs). Returns null/empty when unset.</summary>
        public static Func<string> TokenProvider { get; set; }

        public static Func<string> UrlProvider { get; set; }

#if UNITY_EDITOR
        [PlayMode.PlayModeResetIgnore("Editor 専用の資格情報の取得元")]
        static Func<string> _editorTokenProvider;
        [PlayMode.PlayModeResetIgnore("Editor 専用の接続先の取得元")]
        static Func<string> _editorUrlProvider;

        public static void SetEditorProviders(Func<string> tokenProvider, Func<string> urlProvider)
        {
            _editorTokenProvider = tokenProvider;
            _editorUrlProvider = urlProvider;
            ResetPlayModeState();
        }

        [global::Foundation.PlayMode.PlayModeReset(nameof(TokenProvider), nameof(UrlProvider))]
        internal static void ResetPlayModeState()
        {
            TokenProvider = _editorTokenProvider;
            UrlProvider = _editorUrlProvider;
        }
#endif

        public static string ResolveToken() => Resolve(TokenProvider, TokenEnvVar, "token");

        public static string ResolveUrl() => Resolve(UrlProvider, UrlEnvVar, "url");

        /// <summary>Human-readable list of where a token can be placed (for error messages).</summary>
        public static string DescribeSources()
        {
            return $"Unity エディタの Foundation/GLab Hub (EditorPrefs)、環境変数 {TokenEnvVar}、または {UserFilePath("token")}";
        }

        public static string UserFilePath(string name)
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(home, UserFolderName, name);
        }

        static string Resolve(Func<string> provider, string envVar, string fileName)
        {
            var fromProvider = provider?.Invoke();
            if (!string.IsNullOrWhiteSpace(fromProvider)) return fromProvider.Trim();

            var fromEnv = Environment.GetEnvironmentVariable(envVar);
            if (!string.IsNullOrWhiteSpace(fromEnv)) return fromEnv.Trim();

            var path = UserFilePath(fileName);
            if (!File.Exists(path)) return null;
            var fromFile = File.ReadAllText(path);
            return string.IsNullOrWhiteSpace(fromFile) ? null : fromFile.Trim();
        }
    }
}
