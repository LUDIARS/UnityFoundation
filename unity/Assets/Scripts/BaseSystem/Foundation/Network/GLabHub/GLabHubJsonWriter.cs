using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Foundation.GLabHub
{
    /// <summary>
    /// Minimal JSON serializer for the generic tree used by <see cref="GLabHubJsonReader"/>.
    /// Supports IDictionary (string keys), IEnumerable, string, bool, numeric primitives and null.
    /// Dictionary keys are written in insertion order so frames are deterministic.
    /// </summary>
    public static class GLabHubJsonWriter
    {
        public static string Write(object value)
        {
            var sb = new StringBuilder();
            WriteValue(sb, value, 0, false, 0);
            return sb.ToString();
        }

        /// <summary>Indented output for display (Breviarium snapshot, spec bodies).</summary>
        public static string WritePretty(object value)
        {
            var sb = new StringBuilder();
            WriteValue(sb, value, 0, true, 0);
            return sb.ToString();
        }

        static void WriteValue(StringBuilder sb, object value, int depth, bool pretty, int indent)
        {
            if (depth > 128) throw new InvalidOperationException("JSON nesting too deep");

            switch (value)
            {
                case null:
                    sb.Append("null");
                    return;
                case string s:
                    WriteString(sb, s);
                    return;
                case bool b:
                    sb.Append(b ? "true" : "false");
                    return;
                case double d:
                    WriteDouble(sb, d);
                    return;
                case float f:
                    WriteDouble(sb, f);
                    return;
                case int or long or short or byte or uint or ulong or ushort or sbyte:
                    sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                    return;
                case decimal m:
                    sb.Append(m.ToString(CultureInfo.InvariantCulture));
                    return;
                case Enum e:
                    WriteString(sb, e.ToString());
                    return;
                case IDictionary dict:
                    WriteObject(sb, dict, depth, pretty, indent);
                    return;
                case IEnumerable list:
                    WriteArray(sb, list, depth, pretty, indent);
                    return;
                default:
                    WriteString(sb, Convert.ToString(value, CultureInfo.InvariantCulture));
                    return;
            }
        }

        static void WriteObject(StringBuilder sb, IDictionary dict, int depth, bool pretty, int indent)
        {
            sb.Append('{');
            var first = true;
            foreach (DictionaryEntry entry in dict)
            {
                if (!first) sb.Append(',');
                first = false;
                NewLine(sb, pretty, indent + 1);
                WriteString(sb, Convert.ToString(entry.Key, CultureInfo.InvariantCulture));
                sb.Append(pretty ? ": " : ":");
                WriteValue(sb, entry.Value, depth + 1, pretty, indent + 1);
            }
            if (!first) NewLine(sb, pretty, indent);
            sb.Append('}');
        }

        static void WriteArray(StringBuilder sb, IEnumerable list, int depth, bool pretty, int indent)
        {
            sb.Append('[');
            var first = true;
            foreach (var item in list)
            {
                if (!first) sb.Append(',');
                first = false;
                NewLine(sb, pretty, indent + 1);
                WriteValue(sb, item, depth + 1, pretty, indent + 1);
            }
            if (!first) NewLine(sb, pretty, indent);
            sb.Append(']');
        }

        static void NewLine(StringBuilder sb, bool pretty, int indent)
        {
            if (!pretty) return;
            sb.Append('\n');
            sb.Append(' ', indent * 2);
        }

        static void WriteDouble(StringBuilder sb, double d)
        {
            if (double.IsNaN(d) || double.IsInfinity(d))
            {
                sb.Append("null");
                return;
            }
            if (Math.Abs(d % 1) < double.Epsilon && Math.Abs(d) < 9007199254740992d)
            {
                sb.Append(((long)d).ToString(CultureInfo.InvariantCulture));
                return;
            }
            sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
        }

        static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (var c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
