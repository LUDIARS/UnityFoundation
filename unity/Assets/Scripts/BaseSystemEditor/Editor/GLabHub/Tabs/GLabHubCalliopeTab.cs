using System;
using Cysharp.Threading.Tasks;
using Foundation.GLabHub;
using UnityEditor;
using UnityEngine;

namespace Foundation.GLabHubEditor
{
    /// <summary>
    /// カリオペ: Calliope's draft write-up of the product state — summary, phase, UX values,
    /// domain relation graph, open questions, source timestamps, and regeneration.
    /// Always labelled as a draft: it is LLM output, not an approved assessment.
    /// </summary>
    public sealed class GLabHubCalliopeTab : IGLabHubWindowTab
    {
        readonly Action _repaint;
        readonly GLabHubAsyncOperation _op;
        readonly GLabHubDomainGraphDrawer _graph = new GLabHubDomainGraphDrawer();
        GLabHubCalliopeProduct _product;
        GLabHubClient _boundClient;
        bool _refreshQueued;
        Vector2 _scroll;

        public GLabHubCalliopeTab(Action repaint)
        {
            _repaint = repaint;
            _op = new GLabHubAsyncOperation(repaint);
        }

        public string Title => "カリオペ";

        public void OnShow()
        {
            if (!GLabHubEditorSession.IsConnected) return;
            Bind(GLabHubEditorSession.Client);
            if (_product == null && !string.IsNullOrEmpty(GLabHubEditorPrefs.Project)) _op.Run(LoadAsync);
        }

        public void OnHide()
        {
            Unbind();
        }

        public void OnGUI()
        {
            if (!GLabHubEditorGui.RequireConnection()) return;
            if (!ReferenceEquals(_boundClient, GLabHubEditorSession.Client)) OnShow();

            using (new EditorGUILayout.HorizontalScope())
            {
                var project = GLabHubEditorGui.ProjectField();
                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(project) || _op.IsBusy))
                {
                    if (GUILayout.Button("読込", GUILayout.Width(50))) _op.Run(LoadAsync);
                    if (GUILayout.Button("再生成", GUILayout.Width(60))) _op.Run(RefreshAsync, "再生成を依頼しました。完了すると自動で更新されます (同じプロジェクトは 1 時間に 1 回まで)。");
                }
            }
            if (_refreshQueued) EditorGUILayout.LabelField("再生成の完了を待っています…", EditorStyles.miniLabel);
            GLabHubEditorGui.DrawOperation(_op);
            if (_product == null) return;

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            DrawProduct(_product);
            EditorGUILayout.EndScrollView();
        }

        void DrawProduct(GLabHubCalliopeProduct p)
        {
            if (p.Draft)
            {
                EditorGUILayout.HelpBox("これはカリオペ (AI) による下書きです。人の承認や実機での評価は含みません。", MessageType.Warning);
            }

            EditorGUILayout.LabelField("フェーズ", p.Phase ?? "-");
            EditorGUILayout.LabelField("要約", EditorStyles.boldLabel);
            EditorGUILayout.SelectableLabel(p.Summary ?? string.Empty, EditorStyles.wordWrappedLabel, GUILayout.MinHeight(48));

            EditorGUILayout.LabelField("UX 価値", EditorStyles.boldLabel);
            foreach (var ux in p.UxValues)
            {
                using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField(ux.Id ?? "-", GUILayout.Width(80));
                    EditorGUILayout.LabelField(ux.Statement ?? string.Empty, EditorStyles.wordWrappedLabel);
                    EditorGUILayout.LabelField(ux.Status ?? "-", GUILayout.Width(80));
                }
            }

            EditorGUILayout.LabelField("ドメインの関係", EditorStyles.boldLabel);
            _graph.Draw(p.Domains);

            EditorGUILayout.LabelField("未解決の問い", EditorStyles.boldLabel);
            if (p.OpenQuestions.Count == 0) EditorGUILayout.LabelField("(なし)");
            foreach (var q in p.OpenQuestions) EditorGUILayout.LabelField("・" + q, EditorStyles.wordWrappedLabel);

            EditorGUILayout.LabelField("素材の取得日時", EditorStyles.boldLabel);
            foreach (var s in p.Sources) EditorGUILayout.LabelField(s.Name ?? "-", s.FetchedAt ?? "-");
            EditorGUILayout.LabelField("生成日時", p.GeneratedAt ?? "-", EditorStyles.miniLabel);
        }

        async UniTask LoadAsync()
        {
            _product = await GLabHubEditorSession.RequireClient().Calliope.ProductAsync(GLabHubEditorPrefs.Project);
        }

        async UniTask RefreshAsync()
        {
            await GLabHubEditorSession.RequireClient().Calliope.RefreshAsync(GLabHubEditorPrefs.Project);
            _refreshQueued = true;
        }

        void OnUpdated(System.Collections.Generic.Dictionary<string, object> data)
        {
            var project = GLabHubJsonAccess.Str(data, "project");
            if (!string.IsNullOrEmpty(project) && project != GLabHubEditorPrefs.Project) return;
            _refreshQueued = false;
            _op.Run(LoadAsync, "カリオペの内容が更新されました。");
            _repaint?.Invoke();
        }

        void Bind(GLabHubClient client)
        {
            if (ReferenceEquals(_boundClient, client)) return;
            Unbind();
            _boundClient = client;
            client.Calliope.Updated += OnUpdated;
        }

        void Unbind()
        {
            if (_boundClient != null) _boundClient.Calliope.Updated -= OnUpdated;
            _boundClient = null;
        }
    }
}
