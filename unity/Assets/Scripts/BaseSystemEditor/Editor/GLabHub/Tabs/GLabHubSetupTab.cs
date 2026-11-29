using Cysharp.Threading.Tasks;
using Foundation.GLabHub;
using UnityEditor;
using UnityEngine;

namespace Foundation.GLabHubEditor
{
    /// <summary>
    /// セットアップ: Hub address (loopback port by default, or a public URL), token entry (saved to
    /// EditorPrefs only), 接続テスト with per-step results, and whoami.
    /// </summary>
    public sealed class GLabHubSetupTab : IGLabHubWindowTab
    {
        readonly System.Action _repaint;
        string _url;
        string _tokenInput = string.Empty;
        bool _showToken;

        public GLabHubSetupTab(System.Action repaint)
        {
            _repaint = repaint;
        }

        public string Title => "セットアップ";

        public void OnShow()
        {
            _url = GLabHubEditorPrefs.Url;
        }

        public void OnHide()
        {
            // Never keep a typed token around longer than needed.
            _tokenInput = string.Empty;
        }

        public void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "1. GLab の Discord で /glab-unity-token issue を実行 (本人にだけ表示されます)\n" +
                "2. 表示された glu_ で始まるトークンを下に貼り付けて「保存」\n" +
                "3. 「接続テスト」で 接続 → 認証 + hub.whoami → hub.capabilities がすべて OK になれば完了\n" +
                "トークンは EditorPrefs (この PC のユーザー領域) にだけ保存され、プロジェクトやリポジトリには書き込まれません。",
                MessageType.None);

            DrawAddress();
            DrawToken();
            DrawTest();
            DrawReport(GLabHubEditorSession.LastReport);
        }

        void DrawAddress()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("接続先", EditorStyles.boldLabel);

            var loopback = EditorGUILayout.ToggleLeft("この PC の Hub に接続する (ws://127.0.0.1:<port>)", GLabHubEditorPrefs.UseLoopback);
            if (loopback != GLabHubEditorPrefs.UseLoopback) GLabHubEditorPrefs.UseLoopback = loopback;

            if (loopback)
            {
                var port = EditorGUILayout.IntField(
                    new GUIContent("ポート", "Concordia の excubitor.catalog.yaml にある concordia-glab-unity-hub のポート"),
                    GLabHubEditorPrefs.LoopbackPort);
                if (port != GLabHubEditorPrefs.LoopbackPort) GLabHubEditorPrefs.LoopbackPort = port;
            }
            else
            {
                _url = EditorGUILayout.TextField("公開 Hub URL", _url ?? string.Empty);
                if (_url != GLabHubEditorPrefs.Url) GLabHubEditorPrefs.Url = _url.Trim();
            }

            var resolved = GLabHubEditorPrefs.ResolveWebSocketUrl(out var problem);
            if (resolved != null) EditorGUILayout.LabelField("接続 URL", resolved.AbsoluteUri, EditorStyles.miniLabel);
            else EditorGUILayout.HelpBox(problem, MessageType.Warning);

            var mode = (GLabHubAuthMode)EditorGUILayout.EnumPopup(
                new GUIContent("認証方式", "Header: Authorization ヘッダ (通常)。Frame: ヘッダを送れない環境向けに接続直後の auth フレームで送る。"),
                GLabHubEditorPrefs.AuthMode);
            if (mode != GLabHubEditorPrefs.AuthMode) GLabHubEditorPrefs.AuthMode = mode;
        }

        void DrawToken()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("トークン", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                _tokenInput = _showToken
                    ? EditorGUILayout.TextField("トークン", _tokenInput)
                    : EditorGUILayout.PasswordField("トークン", _tokenInput);
                _showToken = GUILayout.Toggle(_showToken, "表示", GUILayout.Width(44));
            }
            EditorGUILayout.LabelField(" ", GLabHubEditorPrefs.HasToken ? "保存済みのトークンがあります" : "トークン未保存", EditorStyles.miniLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(_tokenInput)))
                {
                    if (GUILayout.Button("保存")) SaveToken();
                }
                using (new EditorGUI.DisabledScope(!GLabHubEditorPrefs.HasToken))
                {
                    if (GUILayout.Button("トークンを削除"))
                    {
                        GLabHubEditorPrefs.ClearToken();
                        GLabHubEditorSession.Disconnect();
                    }
                }
            }
        }

        void DrawTest()
        {
            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(GLabHubEditorSession.IsTesting))
                {
                    if (GUILayout.Button(GLabHubEditorSession.IsTesting ? "テスト中…" : "接続テスト", GUILayout.Height(24)))
                    {
                        SaveToken();
                        RunTestAsync().Forget();
                    }
                }
                using (new EditorGUI.DisabledScope(GLabHubEditorSession.Client == null))
                {
                    if (GUILayout.Button("切断", GUILayout.Height(24))) GLabHubEditorSession.Disconnect();
                }
            }
        }

        async UniTaskVoid RunTestAsync()
        {
            await GLabHubEditorSession.ConnectAsync();
            _repaint?.Invoke();
        }

        void SaveToken()
        {
            if (string.IsNullOrWhiteSpace(_tokenInput)) return;
            GLabHubEditorPrefs.Token = _tokenInput.Trim();
            _tokenInput = string.Empty;
        }

        static void DrawReport(GLabHubConnectivityReport report)
        {
            if (report == null) return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("接続テストの結果", EditorStyles.boldLabel);
            foreach (var step in report.Steps)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(step.Ok ? "✔" : "✖", GUILayout.Width(18));
                    EditorGUILayout.LabelField(step.Name, GUILayout.Width(130));
                    EditorGUILayout.LabelField(step.Detail ?? string.Empty, EditorStyles.wordWrappedLabel);
                }
            }

            if (report.IsOk)
            {
                EditorGUILayout.HelpBox("すべて成功しました。他のタブが使えます。", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox($"失敗 ({report.Outcome}): {report.Reason}", MessageType.Error);
            }

            DrawWhoAmI(report);
        }

        static void DrawWhoAmI(GLabHubConnectivityReport report)
        {
            var me = report.WhoAmI;
            if (me == null) return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("hub.whoami", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("表示名", me.DisplayName);
            EditorGUILayout.LabelField("Discord ユーザー ID", me.DiscordUserId);
            EditorGUILayout.LabelField("サーバー (guild) ID", me.GuildId);
            EditorGUILayout.LabelField("トークンのラベル", me.TokenLabel);
            EditorGUILayout.LabelField("有効期限", me.ExpiresAt);

            var caps = report.Capabilities;
            if (caps == null) return;
            EditorGUILayout.LabelField("hub.capabilities", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("メソッド", string.Join(", ", caps.Methods), EditorStyles.wordWrappedLabel);
            EditorGUILayout.LabelField("Notion ボード", string.Join(", ", caps.NotionBoards.ConvertAll(b => b.Name ?? b.Id)));
            EditorGUILayout.LabelField("Breviarium プロジェクト", string.Join(", ", caps.BreviariumProjects));
        }
    }
}
