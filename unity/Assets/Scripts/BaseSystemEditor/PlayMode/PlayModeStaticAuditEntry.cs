using Foundation.PlayMode;
using UnityEditor;
using UnityEngine;

namespace Foundation.PlayMode.Editor
{
    [InitializeOnLoad]
    internal static class PlayModeStaticAuditEntry
    {
        static PlayModeStaticAuditEntry()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode && PlayModeAuditSettings.instance.CheckOnPlay)
                Run();
        }

        [MenuItem("Tools/Foundation/Check Play Mode Static Fields")]
        private static void Run()
        {
            // ランタイムの Foundation だけを点検する。Editor 専用アセンブリは対象外。
            var assembly = typeof(PlayModeResetAttribute).Assembly;
            var resets = TypeCache.GetMethodsWithAttribute<PlayModeResetAttribute>(assembly.GetName().Name);
            foreach (var field in PlayModeStaticAudit.FindUncoveredFields(assembly.GetTypes(), resets))
            {
                Debug.LogWarning($"[Foundation] {field.DeclaringType.FullName}.{PlayModeStaticAudit.GetFieldName(field)} の再生時リセットが見つかりません。PlayModeReset または PlayModeResetIgnore を確認してください。");
            }
        }
    }
}
