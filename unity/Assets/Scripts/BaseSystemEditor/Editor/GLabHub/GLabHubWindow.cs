using System;
using Foundation.GLabHub;
using UnityEditor;
using UnityEngine;

namespace Foundation.GLabHubEditor
{
    /// <summary>
    /// <c>Foundation/GLab Hub</c>: GLab's Discord, Breviarium, Notion board, sprint (Terpsichore),
    /// Calliope and spec review inside Unity, through GLab-UnityHub.
    /// </summary>
    public sealed class GLabHubWindow : EditorWindow
    {
        [MenuItem("Foundation/GLab Hub")]
        static void Open()
        {
            var window = GetWindow<GLabHubWindow>();
            window.titleContent = new GUIContent("GLab Hub");
            window.minSize = new Vector2(520, 420);
            window.Show();
        }

        IGLabHubWindowTab[] _tabs;
        string[] _tabTitles;
        int _selected;

        void OnEnable()
        {
            Action repaint = Repaint;
            _tabs = new IGLabHubWindowTab[]
            {
                new GLabHubSetupTab(repaint),
                new GLabHubDiscordTab(repaint),
                new GLabHubBreviariumTab(repaint),
                new GLabHubNotionTab(repaint),
                new GLabHubSprintTab(repaint),
                new GLabHubCalliopeTab(repaint),
                new GLabHubSpecTab(repaint),
            };
            _tabTitles = Array.ConvertAll(_tabs, t => t.Title);
            _selected = Mathf.Clamp(_selected, 0, _tabs.Length - 1);

            GLabHubEditorSession.Changed += Repaint;
            _tabs[_selected].OnShow();
        }

        void OnDisable()
        {
            GLabHubEditorSession.Changed -= Repaint;
            _tabs?[_selected].OnHide();
        }

        void OnSelectionChange()
        {
            // The spec tab filters by the script selected in the Project window.
            Repaint();
        }

        void OnGUI()
        {
            DrawStatusBar();

            var next = GUILayout.Toolbar(_selected, _tabTitles);
            if (next != _selected)
            {
                _tabs[_selected].OnHide();
                _selected = next;
                _tabs[_selected].OnShow();
            }

            EditorGUILayout.Space(4);
            _tabs[_selected].OnGUI();
        }

        static void DrawStatusBar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                var state = GLabHubEditorSession.State;
                var me = GLabHubEditorSession.WhoAmI;
                var label = state == GLabHubConnectionState.Connected && me != null
                    ? $"● 接続中: {me.DisplayName}"
                    : $"○ {DescribeState(state)}";
                GUILayout.Label(label, EditorStyles.toolbarButton);
                GUILayout.FlexibleSpace();
            }

            // Stopped = 4401 / 4403: no automatic retry, so tell the user what to do.
            if (GLabHubEditorSession.State == GLabHubConnectionState.Stopped && !string.IsNullOrEmpty(GLabHubEditorSession.LastErrorMessage))
            {
                EditorGUILayout.HelpBox(GLabHubEditorSession.LastErrorMessage, MessageType.Error);
            }
            else if (GLabHubEditorSession.State == GLabHubConnectionState.Reconnecting)
            {
                EditorGUILayout.HelpBox("接続が切れました。自動で再接続しています…", MessageType.Warning);
            }
        }

        static string DescribeState(GLabHubConnectionState state)
        {
            switch (state)
            {
                case GLabHubConnectionState.Connecting: return "接続中…";
                case GLabHubConnectionState.Connected: return "接続済み";
                case GLabHubConnectionState.Reconnecting: return "再接続中…";
                case GLabHubConnectionState.Stopped: return "停止 (再接続しません)";
                default: return "未接続";
            }
        }
    }
}
