using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace Foundation.GLabHubEditor
{
    /// <summary>
    /// Draws a generic JSON tree with foldouts, using the source's own keys as labels.
    /// Foldout state is kept per path so refreshes do not collapse the view.
    /// </summary>
    public sealed class GLabHubJsonTreeDrawer
    {
        const int AutoExpandDepth = 1;
        readonly Dictionary<string, bool> _expanded = new Dictionary<string, bool>();

        public void Draw(object root)
        {
            DrawValue("snapshot", root, "$", 0);
        }

        void DrawValue(string label, object value, string path, int depth)
        {
            switch (value)
            {
                case Dictionary<string, object> obj:
                    if (!Foldout($"{label}  {{{obj.Count}}}", path, depth)) return;
                    EditorGUI.indentLevel++;
                    foreach (var kv in obj) DrawValue(kv.Key, kv.Value, path + "." + kv.Key, depth + 1);
                    EditorGUI.indentLevel--;
                    return;

                case List<object> list:
                    if (!Foldout($"{label}  [{list.Count}]", path, depth)) return;
                    EditorGUI.indentLevel++;
                    for (var i = 0; i < list.Count; i++) DrawValue(ItemLabel(list[i], i), list[i], $"{path}[{i}]", depth + 1);
                    EditorGUI.indentLevel--;
                    return;

                default:
                    EditorGUILayout.LabelField(label, Format(value), EditorStyles.wordWrappedLabel);
                    return;
            }
        }

        bool Foldout(string label, string path, int depth)
        {
            if (!_expanded.TryGetValue(path, out var open)) open = depth < AutoExpandDepth;
            open = EditorGUILayout.Foldout(open, label, true);
            _expanded[path] = open;
            return open;
        }

        /// <summary>Array items are labelled by a recognisable field (title / name / id) when present.</summary>
        static string ItemLabel(object item, int index)
        {
            if (item is Dictionary<string, object> obj)
            {
                foreach (var key in new[] { "title", "name", "project", "id" })
                {
                    if (obj.TryGetValue(key, out var v) && v is string s && !string.IsNullOrEmpty(s)) return $"[{index}] {s}";
                }
            }
            return $"[{index}]";
        }

        static string Format(object value)
        {
            switch (value)
            {
                case null: return "null";
                case bool b: return b ? "true" : "false";
                case double d: return d.ToString("0.###", CultureInfo.InvariantCulture);
                default: return value.ToString();
            }
        }
    }
}
