using UnityEditor;
using UnityEngine;

namespace Foundation.GLabHubEditor
{
    /// <summary>Shared IMGUI pieces of the GLab Hub tabs (connection guard, operation messages).</summary>
    public static class GLabHubEditorGui
    {
        /// <summary>Shows a hint and returns false when not connected; tabs draw nothing else then.</summary>
        public static bool RequireConnection()
        {
            if (GLabHubEditorSession.IsConnected) return true;
            EditorGUILayout.HelpBox("GLab-UnityHub に接続していません。「セットアップ」タブで接続してください。", MessageType.Info);
            return false;
        }

        public static void DrawOperation(GLabHubAsyncOperation op)
        {
            if (op.IsBusy) EditorGUILayout.LabelField("処理中…", EditorStyles.miniLabel);
            if (!string.IsNullOrEmpty(op.Error)) EditorGUILayout.HelpBox(op.Error, MessageType.Error);
            if (!string.IsNullOrEmpty(op.Info)) EditorGUILayout.HelpBox(op.Info, MessageType.Info);
        }

        /// <summary>Project field shared by the Breviarium / Sprint / Calliope / Spec tabs.</summary>
        public static string ProjectField()
        {
            var caps = GLabHubEditorSession.Capabilities;
            var current = GLabHubEditorPrefs.Project;
            if (caps != null && caps.BreviariumProjects.Count > 0)
            {
                var options = caps.BreviariumProjects.ToArray();
                var index = Mathf.Max(0, System.Array.IndexOf(options, current));
                index = EditorGUILayout.Popup("プロジェクト", index, options);
                current = options[index];
            }
            else
            {
                current = EditorGUILayout.TextField("プロジェクト", current);
            }

            if (current != GLabHubEditorPrefs.Project) GLabHubEditorPrefs.Project = current;
            return current;
        }

        public static void LinkButton(string label, string url)
        {
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(url)))
            {
                if (GUILayout.Button(label, GUILayout.Width(80))) Application.OpenURL(url);
            }
        }
    }
}
