using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;

/// <summary>開発プレイヤーのシーンコピーに GUID 対応表を保存する。</summary>
public sealed class RemoteSceneGuidBuildProcessor : IProcessSceneWithReport
{
    public int callbackOrder => 0;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report == null || (report.summary.options & BuildOptions.Development) == 0) return;

        var behaviours = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<RemoteDebugBehaviour>(true))
            .ToArray();
        if (behaviours.Length == 0) return;

        // ビルド設定のシーンに加え、実行中に追加ロードするシーンもパスから引けるようにする。
        var entries = AssetDatabase.FindAssets("t:Scene")
            .Select(guid => new RemoteSceneGuid(AssetDatabase.GUIDToAssetPath(guid), guid))
            .Where(entry => !string.IsNullOrEmpty(entry.Path))
            .OrderBy(entry => entry.Path, StringComparer.Ordinal)
            .ToArray();

        foreach (var behaviour in behaviours) behaviour.SetBuildSceneGuids(entries);
    }
}
