using System.Collections.Generic;
using Foundation.GLabHub;
using UnityEditor;
using UnityEngine;

namespace Foundation.GLabHubEditor
{
    /// <summary>
    /// Simple node diagram of domains and their relations: nodes on a circle, straight edges.
    /// Relations pointing to unknown names get their own (dimmed) node so no edge is lost.
    /// </summary>
    public sealed class GLabHubDomainGraphDrawer
    {
        const float Height = 260f;
        const float NodeWidth = 120f;
        const float NodeHeight = 34f;

        static readonly Color Edge = new Color(0.55f, 0.65f, 0.85f, 0.9f);
        static readonly Color Node = new Color(0.22f, 0.32f, 0.48f, 1f);
        static readonly Color ExternalNode = new Color(0.3f, 0.3f, 0.3f, 1f);

        GUIStyle _label;

        public void Draw(List<GLabHubDomain> domains)
        {
            if (domains == null || domains.Count == 0)
            {
                EditorGUILayout.LabelField("(ドメイン情報なし)");
                return;
            }

            var names = new List<string>();
            var known = new HashSet<string>();
            foreach (var d in domains)
            {
                if (string.IsNullOrEmpty(d.Name) || !known.Add(d.Name)) continue;
                names.Add(d.Name);
            }
            foreach (var d in domains)
            {
                foreach (var r in d.Relations)
                {
                    if (!string.IsNullOrEmpty(r) && !names.Contains(r)) names.Add(r);
                }
            }

            var area = GUILayoutUtility.GetRect(10f, Height, GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Repaint) return;

            var positions = Layout(names, area);

            Handles.BeginGUI();
            Handles.color = Edge;
            foreach (var d in domains)
            {
                if (string.IsNullOrEmpty(d.Name) || !positions.TryGetValue(d.Name, out var from)) continue;
                foreach (var r in d.Relations)
                {
                    if (string.IsNullOrEmpty(r) || !positions.TryGetValue(r, out var to)) continue;
                    Handles.DrawAAPolyLine(2f, from, to);
                    DrawArrowHead(from, to);
                }
            }
            Handles.EndGUI();

            if (_label == null)
            {
                _label = new GUIStyle(EditorStyles.whiteMiniLabel) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            }

            var roles = new Dictionary<string, string>();
            foreach (var d in domains)
            {
                if (!string.IsNullOrEmpty(d.Name)) roles[d.Name] = d.Role;
            }

            foreach (var name in names)
            {
                var center = positions[name];
                var rect = new Rect(center.x - NodeWidth / 2, center.y - NodeHeight / 2, NodeWidth, NodeHeight);
                EditorGUI.DrawRect(rect, known.Contains(name) ? Node : ExternalNode);
                var text = roles.TryGetValue(name, out var role) && !string.IsNullOrEmpty(role) ? $"{name}\n{role}" : name;
                GUI.Label(rect, text, _label);
            }
        }

        static Dictionary<string, Vector2> Layout(List<string> names, Rect area)
        {
            var result = new Dictionary<string, Vector2>();
            var center = area.center;
            if (names.Count == 1)
            {
                result[names[0]] = center;
                return result;
            }

            var rx = Mathf.Max(0f, area.width / 2 - NodeWidth / 2 - 4f);
            var ry = Mathf.Max(0f, area.height / 2 - NodeHeight / 2 - 4f);
            for (var i = 0; i < names.Count; i++)
            {
                var angle = Mathf.PI * 2f * i / names.Count - Mathf.PI / 2f;
                result[names[i]] = new Vector2(center.x + rx * Mathf.Cos(angle), center.y + ry * Mathf.Sin(angle));
            }
            return result;
        }

        static void DrawArrowHead(Vector2 from, Vector2 to)
        {
            var dir = (to - from).normalized;
            if (dir == Vector2.zero) return;
            // Stop at the node's edge so the head stays visible.
            var tip = to - dir * (NodeHeight / 2 + 2f);
            var normal = new Vector2(-dir.y, dir.x);
            var a = tip - dir * 8f + normal * 4f;
            var b = tip - dir * 8f - normal * 4f;
            Handles.DrawAAConvexPolygon(tip, a, b);
        }
    }
}
