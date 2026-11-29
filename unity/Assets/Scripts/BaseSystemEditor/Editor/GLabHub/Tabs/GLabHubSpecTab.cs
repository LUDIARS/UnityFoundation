using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Foundation.GLabHub;
using UnityEditor;
using UnityEngine;

namespace Foundation.GLabHubEditor
{
    /// <summary>
    /// 仕様: Praeforma draft spec fragments created by the PR hook — list, body, related PR, and
    /// accept / reject (recorded as the token owner's action). Selecting a script in the Project
    /// window narrows the list to related fragments.
    /// </summary>
    public sealed class GLabHubSpecTab : IGLabHubWindowTab
    {
        readonly GLabHubAsyncOperation _op;
        readonly GLabHubPraeformaLinks _praeformaLinks = new GLabHubPraeformaLinks();
        readonly Dictionary<string, string> _bodies = new Dictionary<string, string>();
        List<GLabHubSpecItem> _items = new List<GLabHubSpecItem>();
        GLabHubSpecDocument _document;
        bool _filterBySelection = true;
        string _comment = string.Empty;
        Vector2 _listScroll;
        Vector2 _bodyScroll;

        public GLabHubSpecTab(Action repaint)
        {
            _op = new GLabHubAsyncOperation(repaint);
        }

        public string Title => "仕様";

        public void OnShow()
        {
            if (_items.Count == 0 && GLabHubEditorSession.IsConnected && !string.IsNullOrEmpty(GLabHubEditorPrefs.Project)) _op.Run(LoadListAsync);
        }

        public void OnHide()
        {
        }

        public void OnGUI()
        {
            _praeformaLinks.OnGUI();
            if (!GLabHubEditorGui.RequireConnection()) return;

            using (new EditorGUILayout.HorizontalScope())
            {
                var project = GLabHubEditorGui.ProjectField();
                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(project)))
                {
                    if (GUILayout.Button("更新", GUILayout.Width(60))) _op.Run(LoadListAsync);
                }
            }

            var scriptPath = SelectedScriptPath();
            using (new EditorGUILayout.HorizontalScope())
            {
                _filterBySelection = EditorGUILayout.ToggleLeft("選択中のスクリプトで絞り込む", _filterBySelection, GUILayout.Width(200));
                EditorGUILayout.LabelField(scriptPath ?? "(スクリプト未選択)", EditorStyles.miniLabel);
            }
            GLabHubEditorGui.DrawOperation(_op);

            var visible = GLabHubSpecFilter.RelatedTo(_items, _filterBySelection ? scriptPath : null, _bodies);
            using (new EditorGUILayout.HorizontalScope())
            {
                DrawList(visible);
                DrawDocument();
            }
        }

        void DrawList(List<GLabHubSpecItem> visible)
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(240)))
            {
                EditorGUILayout.LabelField($"{visible.Count} / {_items.Count} 件", EditorStyles.miniLabel);
                _listScroll = EditorGUILayout.BeginScrollView(_listScroll);
                foreach (var item in visible)
                {
                    var selected = _document != null && _document.Id == item.Id;
                    var label = $"[{StatusLabel(item.Status)}] {item.Title}";
                    if (GUILayout.Toggle(selected, label, EditorStyles.toolbarButton) && !selected)
                    {
                        var id = item.Id;
                        _op.Run(() => LoadDocumentAsync(id));
                    }
                }
                EditorGUILayout.EndScrollView();
            }
        }

        void DrawDocument()
        {
            using (new EditorGUILayout.VerticalScope())
            {
                if (_document == null)
                {
                    EditorGUILayout.HelpBox("左から仕様を選んでください。", MessageType.Info);
                    return;
                }

                EditorGUILayout.LabelField(_document.Title ?? _document.Id, EditorStyles.boldLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField($"状態: {StatusLabel(_document.Status)}   更新: {_document.UpdatedAt ?? "-"}", EditorStyles.miniLabel);
                    GLabHubEditorGui.LinkButton("PR を開く", _document.PrUrl);
                }

                _bodyScroll = EditorGUILayout.BeginScrollView(_bodyScroll, GUILayout.ExpandHeight(true));
                EditorGUILayout.SelectableLabel(_document.Body ?? string.Empty, EditorStyles.wordWrappedLabel, GUILayout.ExpandHeight(true));
                EditorGUILayout.EndScrollView();

                EditorGUILayout.LabelField("コメント (任意)");
                _comment = EditorGUILayout.TextArea(_comment, GUILayout.MinHeight(36));
                using (new EditorGUILayout.HorizontalScope())
                using (new EditorGUI.DisabledScope(_op.IsBusy || _document.Status != GLabHubSpecStatus.Draft))
                {
                    if (GUILayout.Button("採用 (accept)")) Review(GLabHubSpecDecision.Accept);
                    if (GUILayout.Button("却下 (reject)")) Review(GLabHubSpecDecision.Reject);
                }
            }
        }

        void Review(GLabHubSpecDecision decision)
        {
            var id = _document.Id;
            var comment = _comment;
            _op.Run(async () =>
            {
                await GLabHubEditorSession.RequireClient().Spec.ReviewAsync(id, decision, comment);
                _comment = string.Empty;
                await LoadListAsync();
                await LoadDocumentAsync(id);
            }, decision == GLabHubSpecDecision.Accept ? "採用しました。" : "却下しました。");
        }

        async UniTask LoadListAsync()
        {
            _items = await GLabHubEditorSession.RequireClient().Spec.ListAsync(GLabHubEditorPrefs.Project);
        }

        async UniTask LoadDocumentAsync(string id)
        {
            _document = await GLabHubEditorSession.RequireClient().Spec.GetAsync(id);
            _bodies[id] = _document.Body;
            _bodyScroll = Vector2.zero;
        }

        /// <summary>Asset path of the script selected in the Project window, or null.</summary>
        static string SelectedScriptPath()
        {
            var selected = Selection.activeObject as MonoScript;
            return selected != null ? AssetDatabase.GetAssetPath(selected) : null;
        }

        static string StatusLabel(string status)
        {
            switch (status)
            {
                case GLabHubSpecStatus.Draft: return "下書き";
                case GLabHubSpecStatus.Accepted: return "採用";
                case GLabHubSpecStatus.Rejected: return "却下";
                default: return status ?? "-";
            }
        }
    }
}
