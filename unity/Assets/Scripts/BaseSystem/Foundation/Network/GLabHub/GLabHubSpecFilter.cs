using System;
using System.Collections.Generic;
using System.IO;

namespace Foundation.GLabHub
{
    /// <summary>
    /// Narrows spec fragments to those related to a selected script (Project window selection).
    /// <c>spec.list</c> items carry no file paths, so relation is decided by name: the script's
    /// class/file name appearing in the title, or in an already-loaded body. Pure — test target.
    /// </summary>
    public static class GLabHubSpecFilter
    {
        /// <param name="scriptPath">e.g. "Assets/Scripts/Player/PlayerMover.cs"; null/empty returns all items.</param>
        /// <param name="loadedBodies">spec id → body for documents already fetched (may be null).</param>
        public static List<GLabHubSpecItem> RelatedTo(
            IEnumerable<GLabHubSpecItem> items,
            string scriptPath,
            IReadOnlyDictionary<string, string> loadedBodies = null)
        {
            var result = new List<GLabHubSpecItem>();
            if (items == null) return result;

            if (string.IsNullOrEmpty(scriptPath))
            {
                result.AddRange(items);
                return result;
            }

            var normalizedPath = scriptPath.Replace('\\', '/');
            var name = Path.GetFileNameWithoutExtension(normalizedPath);
            var fileName = Path.GetFileName(normalizedPath);

            foreach (var item in items)
            {
                if (item == null) continue;
                if (Contains(item.Title, name) || Contains(item.Title, fileName))
                {
                    result.Add(item);
                    continue;
                }

                if (loadedBodies != null && item.Id != null && loadedBodies.TryGetValue(item.Id, out var body) &&
                    (Contains(body, normalizedPath) || Contains(body, fileName) || ContainsWord(body, name)))
                {
                    result.Add(item);
                }
            }
            return result;
        }

        static bool Contains(string haystack, string needle)
        {
            return !string.IsNullOrEmpty(haystack) && !string.IsNullOrEmpty(needle) &&
                   haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Identifier match with word boundaries, so "Player" does not match "PlayerMover".</summary>
        static bool ContainsWord(string haystack, string word)
        {
            if (string.IsNullOrEmpty(haystack) || string.IsNullOrEmpty(word)) return false;
            var index = 0;
            while ((index = haystack.IndexOf(word, index, StringComparison.Ordinal)) >= 0)
            {
                var before = index == 0 || !IsIdentChar(haystack[index - 1]);
                var afterIndex = index + word.Length;
                var after = afterIndex >= haystack.Length || !IsIdentChar(haystack[afterIndex]);
                if (before && after) return true;
                index = afterIndex;
            }
            return false;
        }

        static bool IsIdentChar(char c) => char.IsLetterOrDigit(c) || c == '_';
    }
}
