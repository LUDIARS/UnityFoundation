using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Foundation.GLabHub;
using UnityEditor;
using UnityEngine;

namespace Foundation.GLabHubEditor
{
    /// <summary>
    /// スプリント (Terpsichore, rebuilt for sprints): goal, period, completed-vs-elapsed bars,
    /// tasks grouped by status, and status changes (the Hub limits them to the user's own tasks).
    /// </summary>
    public sealed class GLabHubSprintTab : IGLabHubWindowTab
    {
        readonly GLabHubAsyncOperation _op;
        readonly Dictionary<string, string> _statusEdits = new Dictionary<string, string>();
        GLabHubSprintSnapshot _snapshot;
        Vector2 _scroll;

        public GLabHubSprintTab(Action repaint)
        {
            _op = new GLabHubAsyncOperation(repaint);
        }

        public string Title => "スプリント";

        public void OnShow()
        {
            if (_snapshot == null && GLabHubEditorSession.IsConnected && !string.IsNullOrEmpty(GLabHubEditorPrefs.Project)) _op.Run(LoadAsync);
        }

        public void OnHide()
        {
        }

        public void OnGUI()
        {
            if (!GLabHubEditorGui.RequireConnection()) return;

            using (new EditorGUILayout.HorizontalScope())
            {
                var project = GLabHubEditorGui.ProjectField();
                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(project)))
                {
                    if (GUILayout.Button("更新", GUILayout.Width(60))) _op.Run(LoadAsync);
                }
            }
            GLabHubEditorGui.DrawOperation(_op);
            if (_snapshot == null) return;

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            DrawSprint(_snapshot.Sprint);
            EditorGUILayout.Space();
            DrawTasks();
            EditorGUILayout.LabelField("更新日時 (Actio)", _snapshot.UpdatedAt ?? "-", EditorStyles.miniLabel);
            EditorGUILayout.EndScrollView();
        }

        static void DrawSprint(GLabHubSprintInfo sprint)
        {
            if (sprint == null)
            {
                EditorGUILayout.HelpBox("進行中のスプリントはありません。", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField(sprint.Name ?? "(名称なし)", EditorStyles.largeLabel);
            EditorGUILayout.LabelField("目標", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(string.IsNullOrEmpty(sprint.Goal) ? "(未設定)" : sprint.Goal, EditorStyles.wordWrappedLabel);
            EditorGUILayout.LabelField("期間", $"{sprint.StartAt ?? "?"} 〜 {sprint.EndAt ?? "?"}");

            Bar("経過", sprint.ElapsedRatio);
            Bar("消化", sprint.CompletedRatio);

            // Completion behind elapsed time by more than 10 points is worth flagging.
            if (sprint.Lag > 0.1)
            {
                EditorGUILayout.HelpBox($"消化が経過より {sprint.Lag * 100:0} ポイント遅れています。", MessageType.Warning);
            }
        }

        static void Bar(string label, double ratio)
        {
            var rect = EditorGUILayout.GetControlRect(false, 18);
            EditorGUI.ProgressBar(rect, (float)ratio, $"{label} {ratio * 100:0}%");
        }

        void DrawTasks()
        {
            foreach (var group in _snapshot.TasksByStatus())
            {
                EditorGUILayout.LabelField($"{group.Key} ({group.Value.Count})", EditorStyles.boldLabel);
                foreach (var task in group.Value) DrawTask(task);
            }
        }

        void DrawTask(GLabHubSprintTask task)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.VerticalScope())
                {
                    EditorGUILayout.LabelField(task.Title ?? task.Id, EditorStyles.label);
                    EditorGUILayout.LabelField($"担当: {task.Assignee ?? "-"}   期限: {task.Due ?? "-"}", EditorStyles.miniLabel);
                }

                var current = _statusEdits.TryGetValue(task.Id, out var edit) ? edit : task.Status ?? string.Empty;
                var next = EditorGUILayout.TextField(current, GUILayout.Width(100));
                if (next != current) _statusEdits[task.Id] = next;

                var changed = _statusEdits.TryGetValue(task.Id, out var pending) && pending != (task.Status ?? string.Empty);
                using (new EditorGUI.DisabledScope(!changed || _op.IsBusy))
                {
                    if (GUILayout.Button("状態変更", GUILayout.Width(70)))
                    {
                        _op.Run(() => UpdateAsync(task, pending), "状態を変更しました。");
                    }
                }
                GLabHubEditorGui.LinkButton("開く", task.Url);
            }
        }

        async UniTask LoadAsync()
        {
            _snapshot = await GLabHubEditorSession.RequireClient().Sprint.CurrentAsync(GLabHubEditorPrefs.Project);
            _statusEdits.Clear();
        }

        async UniTask UpdateAsync(GLabHubSprintTask task, string status)
        {
            await GLabHubEditorSession.RequireClient().Sprint.UpdateTaskStatusAsync(task.Id, status);
            // Re-read so ratios and grouping reflect Actio's view, not a local guess.
            await LoadAsync();
        }
    }
}
