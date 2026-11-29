using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Foundation.GLabHubEditor
{
    /// <summary>
    /// Breviarium: shows <c>breviarium.snapshot</c> exactly as Breviarium returns it (read-only).
    /// Rendered as a tree of Breviarium's own keys so no field is renamed or dropped.
    /// </summary>
    public sealed class GLabHubBreviariumTab : IGLabHubWindowTab
    {
        readonly GLabHubAsyncOperation _op;
        readonly GLabHubJsonTreeDrawer _tree = new GLabHubJsonTreeDrawer();
        Dictionary<string, object> _snapshot;
        string _loadedAt;
        Vector2 _scroll;

        public GLabHubBreviariumTab(Action repaint)
        {
            _op = new GLabHubAsyncOperation(repaint);
        }

        public string Title => "Breviarium";

        public void OnShow()
        {
            if (_snapshot == null && GLabHubEditorSession.IsConnected) _op.Run(LoadAsync);
        }

        public void OnHide()
        {
        }

        public void OnGUI()
        {
            if (!GLabHubEditorGui.RequireConnection()) return;

            using (new EditorGUILayout.HorizontalScope())
            {
                GLabHubEditorGui.ProjectField();
                if (GUILayout.Button("更新", GUILayout.Width(60))) _op.Run(LoadAsync);
            }
            EditorGUILayout.LabelField("取得", _loadedAt ?? "-", EditorStyles.miniLabel);
            GLabHubEditorGui.DrawOperation(_op);

            if (_snapshot == null) return;
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            _tree.Draw(_snapshot);
            EditorGUILayout.EndScrollView();
        }

        async UniTask LoadAsync()
        {
            var project = GLabHubEditorPrefs.Project;
            _snapshot = await GLabHubEditorSession.RequireClient().Breviarium.SnapshotAsync(string.IsNullOrEmpty(project) ? null : project);
            _loadedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }
    }
}
