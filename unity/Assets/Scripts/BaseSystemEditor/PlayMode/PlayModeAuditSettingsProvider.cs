using UnityEditor;

namespace Foundation.PlayMode.Editor
{
    internal static class PlayModeAuditSettingsProvider
    {
        [SettingsProvider]
        private static SettingsProvider Create()
        {
            return new SettingsProvider("Project/Foundation/Play Mode", SettingsScope.Project)
            {
                guiHandler = _ =>
                {
                    var settings = PlayModeAuditSettings.instance;
                    settings.CheckOnPlay = EditorGUILayout.Toggle("再生開始時に static を点検", settings.CheckOnPlay);
                    EditorGUILayout.HelpBox("初期化が見つからない static フィールドを Console に警告します。", MessageType.Info);
                }
            };
        }
    }
}
