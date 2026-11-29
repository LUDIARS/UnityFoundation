using System;
using System.Collections.Generic;
using System.Globalization;

namespace Foundation.GLabHub
{
    /// <summary>
    /// Tolerant accessors over the generic JSON tree. Missing keys / wrong types yield defaults
    /// so a server adding fields never breaks the client.
    /// </summary>
    public static class GLabHubJsonAccess
    {
        public static Dictionary<string, object> Obj(IDictionary<string, object> o, string key)
        {
            return o != null && o.TryGetValue(key, out var v) ? v as Dictionary<string, object> : null;
        }

        public static List<object> Arr(IDictionary<string, object> o, string key)
        {
            return o != null && o.TryGetValue(key, out var v) ? v as List<object> : null;
        }

        public static string Str(IDictionary<string, object> o, string key)
        {
            if (o == null || !o.TryGetValue(key, out var v) || v == null) return null;
            if (v is string s) return s;
            if (v is double d) return d.ToString("R", CultureInfo.InvariantCulture);
            if (v is bool b) return b ? "true" : "false";
            return null;
        }

        public static double Num(IDictionary<string, object> o, string key, double fallback = 0d)
        {
            if (o == null || !o.TryGetValue(key, out var v) || v == null) return fallback;
            if (v is double d) return d;
            if (v is string s && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var p)) return p;
            return fallback;
        }

        public static bool Bool(IDictionary<string, object> o, string key, bool fallback = false)
        {
            if (o == null || !o.TryGetValue(key, out var v) || v == null) return fallback;
            return v is bool b ? b : fallback;
        }

        /// <summary>
        /// Reads an array as strings. Object elements are reduced to their first present
        /// field among <paramref name="objectKeys"/> (e.g. "name", "id").
        /// </summary>
        public static List<string> StrList(IDictionary<string, object> o, string key, params string[] objectKeys)
        {
            var result = new List<string>();
            var arr = Arr(o, key);
            if (arr == null)
            {
                // A single string value is accepted as a one-element list.
                var single = Str(o, key);
                if (!string.IsNullOrEmpty(single)) result.Add(single);
                return result;
            }

            foreach (var item in arr)
            {
                switch (item)
                {
                    case string s:
                        result.Add(s);
                        break;
                    case Dictionary<string, object> d:
                        foreach (var k in objectKeys)
                        {
                            var s2 = Str(d, k);
                            if (string.IsNullOrEmpty(s2)) continue;
                            result.Add(s2);
                            break;
                        }
                        break;
                    case double num:
                        result.Add(num.ToString("R", CultureInfo.InvariantCulture));
                        break;
                }
            }
            return result;
        }

        /// <summary>Maps each object element of an array through <paramref name="map"/>.</summary>
        public static List<T> ObjList<T>(IDictionary<string, object> o, string key, Func<Dictionary<string, object>, T> map)
        {
            var result = new List<T>();
            var arr = Arr(o, key);
            if (arr == null) return result;
            foreach (var item in arr)
            {
                if (item is Dictionary<string, object> d) result.Add(map(d));
            }
            return result;
        }
    }
}
