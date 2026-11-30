#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif

[Serializable]
public struct RemoteSceneGuid
{
    public string Path;
    public string Guid;

    public RemoteSceneGuid(string path, string guid)
    {
        Path = path;
        Guid = guid;
    }
}

/// <summary>シーン名が同じ場合もアセットパスから GUID を選ぶ。</summary>
public sealed class RemoteSceneGuidLookup
{
    private readonly Dictionary<string, string> _byPath = new Dictionary<string, string>(StringComparer.Ordinal);

    public RemoteSceneGuidLookup(RemoteSceneGuid[] entries)
    {
        if (entries == null) return;
        foreach (var entry in entries)
        {
            if (!string.IsNullOrEmpty(entry.Path)) _byPath[entry.Path] = entry.Guid;
        }
    }

    public string Find(string path)
    {
        if (string.IsNullOrEmpty(path)) return string.Empty;
#if UNITY_EDITOR
        return AssetDatabase.AssetPathToGUID(path);
#else
        return _byPath.TryGetValue(path, out var guid) ? guid : string.Empty;
#endif
    }
}
#endif
