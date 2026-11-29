using System;
using Cysharp.Threading.Tasks;
using Foundation.GLabHub;
using UnityEditor;

namespace Foundation.GLabHubEditor
{
    /// <summary>
    /// The Editor's single GLab-UnityHub connection, shared by all tabs. Closed before assembly
    /// reload and on Editor quit so no socket outlives the domain.
    /// </summary>
    [InitializeOnLoad]
    public static class GLabHubEditorSession
    {
        static GLabHubClient _client;

        /// <summary>Raised on the main thread when the connection or identity changes.</summary>
        public static event Action Changed;

        public static GLabHubClient Client => _client;

        /// <summary>Per-step result of the last 接続テスト (shown in the setup tab).</summary>
        public static GLabHubConnectivityReport LastReport { get; private set; }

        public static bool IsTesting { get; private set; }

        public static GLabHubWhoAmI WhoAmI => IsConnected ? LastReport?.WhoAmI : null;

        public static GLabHubCapabilities Capabilities => IsConnected ? LastReport?.Capabilities : null;

        public static bool IsConnected => _client != null && _client.State == GLabHubConnectionState.Connected;

        public static GLabHubConnectionState State => _client?.State ?? GLabHubConnectionState.Disconnected;

        /// <summary>Human-readable reason of the last stop / drop (4403 shows the overseas message).</summary>
        public static string LastErrorMessage => _client?.LastError?.Message;

        static GLabHubEditorSession()
        {
            AssemblyReloadEvents.beforeAssemblyReload += Disconnect;
            EditorApplication.quitting += Disconnect;
        }

        /// <summary>
        /// 接続テスト: (re)connects with the saved settings and runs 接続 → 認証 + hub.whoami → hub.capabilities.
        /// Never throws; the outcome and failure reason (4401 / 4403 / unreachable) are in <see cref="LastReport"/>.
        /// On success the connection stays open for the other tabs.
        /// </summary>
        public static async UniTask<GLabHubConnectivityReport> ConnectAsync()
        {
            Disconnect();
            IsTesting = true;
            Changed?.Invoke();

            GLabHubConnectivityReport report;
            try
            {
                var client = CreateClient(out report);
                if (client != null)
                {
                    _client = client;
                    client.StateChanged += _ => Changed?.Invoke();
                    report = await GLabHubConnectivityProbe.RunAsync(client);

                    // Keep a client that stopped on 4401/4403 so the status bar can show why; drop others.
                    if (!report.IsOk && client.State != GLabHubConnectionState.Stopped) DropClient();
                }
            }
            finally
            {
                IsTesting = false;
            }

            LastReport = report;
            Changed?.Invoke();
            return report;
        }

        public static void Disconnect()
        {
            DropClient();
            Changed?.Invoke();
        }

        /// <summary>The connected client, or an exception explaining why there is none.</summary>
        public static GLabHubClient RequireClient()
        {
            if (IsConnected) return _client;
            throw new InvalidOperationException(LastErrorMessage ?? "GLab-UnityHub に接続していません。セットアップタブで接続してください。");
        }

        static GLabHubClient CreateClient(out GLabHubConnectivityReport configFailure)
        {
            configFailure = new GLabHubConnectivityReport();
            var url = GLabHubEditorPrefs.ResolveWebSocketUrl(out var problem);
            if (url == null)
            {
                configFailure.Fail("設定", GLabHubCheckOutcome.ConfigMissing, problem);
                return null;
            }
            if (!GLabHubEditorPrefs.HasToken)
            {
                configFailure.Fail("設定", GLabHubCheckOutcome.ConfigMissing,
                    "トークンが未設定です。Discord で /glab-unity-token issue を実行し、発行されたトークンを貼り付けて保存してください。");
                return null;
            }

            return new GLabHubClient(new GLabHubConnectionOptions
            {
                Url = url,
                Token = GLabHubEditorPrefs.Token,
                AuthMode = GLabHubEditorPrefs.AuthMode,
            });
        }

        static void DropClient()
        {
            var client = _client;
            _client = null;
            client?.Dispose();
        }
    }
}
