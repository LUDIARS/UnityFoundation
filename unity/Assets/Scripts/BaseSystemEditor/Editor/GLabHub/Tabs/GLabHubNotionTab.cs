using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Foundation.GLabHub;
using UnityEditor;
using UnityEngine;

namespace Foundation.GLabHubEditor
{
    /// <summary>Notion: board selection, card list (paged), status change and new card.</summary>
    public sealed class GLabHubNotionTab : IGLabHubWindowTab
    {
        readonly GLabHubAsyncOperation _op;
        readonly List<GLabHubNotionItem> _items = new List<GLabHubNotionItem>();
        readonly Dictionary<string, string> _statusEdits = new Dictionary<string, string>();

        string _loadedBoardId;
        string _nextCursor;
        string _newTitle = string.Empty;
        string _newStatus = string.Empty;
        Vector2 _scroll;

        public GLabHubNotionTab(Action repaint)
        {
            _op = new GLabHubAsyncOperation(repaint);
        }

        public string Title => "Notion";

        public void OnShow()
        {
        }

        public void OnHide()
        {
        }

        public void OnGUI()
        {
            if (!GLabHubEditorGui.RequireConnection()) return;

            var boards = GLabHubEditorSession.Capabilities?.NotionBoards ?? new List<GLabHubNotionBoardRef>();
            if (boards.Count == 0)
            {
                EditorGUILayout.HelpBox("Hub に許可された Notion ボードがありません (Concordia 設定 glabUnityHub.notionBoards)。", MessageType.Info);
                return;
            }

            var board = DrawBoardSelector(boards);
            if (board.Id != _loadedBoardId && !_op.IsBusy) _op.Run(() => ReloadAsync(board.Id));

            DrawStatusSummary();
            DrawItems(board);
            DrawCreate(board);
            GLabHubEditorGui.DrawOperation(_op);
        }

        GLabHubNotionBoardRef DrawBoardSelector(List<GLabHubNotionBoardRef> boards)
        {
            var names = boards.ConvertAll(b => string.IsNullOrEmpty(b.Name) ? b.Id : b.Name).ToArray();
            var index = Mathf.Max(0, boards.FindIndex(b => b.Id == GLabHubEditorPrefs.NotionBoard));
            using (new EditorGUILayout.HorizontalScope())
            {
                index = EditorGUILayout.Popup("ボード", index, names);
                if (GUILayout.Button("更新", GUILayout.Width(60))) _op.Run(() => ReloadAsync(boards[index].Id));
            }
            if (boards[index].Id != GLabHubEditorPrefs.NotionBoard) GLabHubEditorPrefs.NotionBoard = boards[index].Id;
            return boards[index];
        }

        void DrawStatusSummary()
        {
            var counts = new Dictionary<string, int>();
            foreach (var item in _items)
            {
                var key = string.IsNullOrEmpty(item.Status) ? "(未設定)" : item.Status;
                counts[key] = counts.TryGetValue(key, out var n) ? n + 1 : 1;
            }
            var parts = new List<string>();
            foreach (var kv in counts) parts.Add($"{kv.Key}: {kv.Value}");
            EditorGUILayout.LabelField(string.Join("   ", parts), EditorStyles.miniLabel);
        }

        void DrawItems(GLabHubNotionBoardRef board)
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.ExpandHeight(true));
            foreach (var item in _items)
            {
                using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.VerticalScope())
                    {
                        EditorGUILayout.LabelField(item.Title ?? "(無題)", EditorStyles.boldLabel);
                        var meta = $"担当: {(item.Assignees.Count > 0 ? string.Join(", ", item.Assignees) : "-")}   期限: {item.Due ?? "-"}";
                        EditorGUILayout.LabelField(meta, EditorStyles.miniLabel);
                    }

                    var current = _statusEdits.TryGetValue(item.PageId, out var edit) ? edit : item.Status ?? string.Empty;
                    var next = EditorGUILayout.TextField(current, GUILayout.Width(110));
                    if (next != current) _statusEdits[item.PageId] = next;

                    var changed = _statusEdits.TryGetValue(item.PageId, out var pending) && pending != (item.Status ?? string.Empty);
                    using (new EditorGUI.DisabledScope(!changed || _op.IsBusy))
                    {
                        if (GUILayout.Button("状態変更", GUILayout.Width(70)))
                        {
                            var target = item;
                            _op.Run(() => UpdateStatusAsync(board.Id, target, pending), "状態を変更しました。");
                        }
                    }
                    GLabHubEditorGui.LinkButton("開く", item.Url);
                }
            }

            if (!string.IsNullOrEmpty(_nextCursor) && GUILayout.Button("さらに読み込む"))
            {
                _op.Run(() => LoadPageAsync(board.Id, _nextCursor));
            }
            EditorGUILayout.EndScrollView();
        }

        void DrawCreate(GLabHubNotionBoardRef board)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("新規作成", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                _newTitle = EditorGUILayout.TextField(_newTitle);
                _newStatus = EditorGUILayout.TextField(_newStatus, GUILayout.Width(110));
                using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(_newTitle) || _op.IsBusy))
                {
                    if (GUILayout.Button("作成", GUILayout.Width(60))) _op.Run(() => CreateAsync(board.Id), "作成しました。");
                }
            }
            EditorGUILayout.LabelField(" ", "左: タイトル / 右: 状態 (空欄ならボードの既定)", EditorStyles.miniLabel);
        }

        async UniTask ReloadAsync(string boardId)
        {
            _loadedBoardId = boardId;
            _items.Clear();
            _statusEdits.Clear();
            _nextCursor = null;
            await LoadPageAsync(boardId, null);
        }

        async UniTask LoadPageAsync(string boardId, string cursor)
        {
            var page = await GLabHubEditorSession.RequireClient().Notion.QueryAsync(boardId, cursor);
            _items.AddRange(page.Items);
            _nextCursor = page.NextCursor;
        }

        async UniTask UpdateStatusAsync(string boardId, GLabHubNotionItem item, string status)
        {
            await GLabHubEditorSession.RequireClient().Notion.UpdateAsync(boardId, item.PageId, status: status);
            item.Status = status;
            _statusEdits.Remove(item.PageId);
        }

        async UniTask CreateAsync(string boardId)
        {
            await GLabHubEditorSession.RequireClient().Notion.CreateAsync(boardId, _newTitle.Trim(), string.IsNullOrWhiteSpace(_newStatus) ? null : _newStatus.Trim());
            _newTitle = string.Empty;
            await ReloadAsync(boardId);
        }
    }
}
