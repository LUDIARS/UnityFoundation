using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Foundation.GLabHub
{
    /// <summary>
    /// Minimal JSON parser for GLab-UnityHub frames.
    /// Produces a generic tree: <see cref="Dictionary{TKey,TValue}"/> (string → object),
    /// <see cref="List{T}"/> of object, string, double, bool and null.
    /// JsonUtility cannot represent free-form payloads (Breviarium snapshot etc.), hence this reader.
    /// </summary>
    public static class GLabHubJsonReader
    {
        /// <summary>Parses <paramref name="json"/>. Throws <see cref="FormatException"/> on malformed input.</summary>
        public static object Parse(string json)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));
            var p = new Parser(json);
            p.SkipWhitespace();
            var value = p.ReadValue();
            p.SkipWhitespace();
            if (!p.AtEnd) throw p.Error("trailing characters");
            return value;
        }

        /// <summary>Parses and returns the root object, or throws if the root is not an object.</summary>
        public static Dictionary<string, object> ParseObject(string json)
        {
            if (Parse(json) is Dictionary<string, object> obj) return obj;
            throw new FormatException("JSON root is not an object");
        }

        sealed class Parser
        {
            const int MaxDepth = 128;

            readonly string _s;
            int _i;
            int _depth;

            public Parser(string s)
            {
                _s = s;
            }

            public bool AtEnd => _i >= _s.Length;

            public FormatException Error(string what)
            {
                return new FormatException($"Invalid JSON at {_i}: {what}");
            }

            public void SkipWhitespace()
            {
                while (_i < _s.Length)
                {
                    var c = _s[_i];
                    if (c == ' ' || c == '\t' || c == '\n' || c == '\r') _i++;
                    else break;
                }
            }

            public object ReadValue()
            {
                if (AtEnd) throw Error("unexpected end");
                var c = _s[_i];
                switch (c)
                {
                    case '{': return ReadObject();
                    case '[': return ReadArray();
                    case '"': return ReadString();
                    case 't': ExpectWord("true"); return true;
                    case 'f': ExpectWord("false"); return false;
                    case 'n': ExpectWord("null"); return null;
                    default:
                        if (c == '-' || (c >= '0' && c <= '9')) return ReadNumber();
                        throw Error($"unexpected '{c}'");
                }
            }

            void Enter()
            {
                if (++_depth > MaxDepth) throw Error("nesting too deep");
            }

            Dictionary<string, object> ReadObject()
            {
                Enter();
                var obj = new Dictionary<string, object>(StringComparer.Ordinal);
                _i++; // {
                SkipWhitespace();
                if (!AtEnd && _s[_i] == '}')
                {
                    _i++;
                    _depth--;
                    return obj;
                }

                while (true)
                {
                    SkipWhitespace();
                    if (AtEnd || _s[_i] != '"') throw Error("expected key");
                    var key = ReadString();
                    SkipWhitespace();
                    if (AtEnd || _s[_i] != ':') throw Error("expected ':'");
                    _i++;
                    SkipWhitespace();
                    obj[key] = ReadValue();
                    SkipWhitespace();
                    if (AtEnd) throw Error("unterminated object");
                    var c = _s[_i++];
                    if (c == ',') continue;
                    if (c == '}') break;
                    throw Error("expected ',' or '}'");
                }

                _depth--;
                return obj;
            }

            List<object> ReadArray()
            {
                Enter();
                var list = new List<object>();
                _i++; // [
                SkipWhitespace();
                if (!AtEnd && _s[_i] == ']')
                {
                    _i++;
                    _depth--;
                    return list;
                }

                while (true)
                {
                    SkipWhitespace();
                    list.Add(ReadValue());
                    SkipWhitespace();
                    if (AtEnd) throw Error("unterminated array");
                    var c = _s[_i++];
                    if (c == ',') continue;
                    if (c == ']') break;
                    throw Error("expected ',' or ']'");
                }

                _depth--;
                return list;
            }

            string ReadString()
            {
                _i++; // opening quote
                var sb = new StringBuilder();
                while (true)
                {
                    if (AtEnd) throw Error("unterminated string");
                    var c = _s[_i++];
                    if (c == '"') break;
                    if (c != '\\')
                    {
                        if (c < 0x20) throw Error("control character in string");
                        sb.Append(c);
                        continue;
                    }

                    if (AtEnd) throw Error("unterminated escape");
                    var e = _s[_i++];
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (_i + 4 > _s.Length) throw Error("short unicode escape");
                            var hex = _s.Substring(_i, 4);
                            if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var code))
                            {
                                throw Error("bad unicode escape");
                            }
                            sb.Append((char)code);
                            _i += 4;
                            break;
                        default:
                            throw Error($"bad escape '\\{e}'");
                    }
                }
                return sb.ToString();
            }

            double ReadNumber()
            {
                var start = _i;
                if (_s[_i] == '-') _i++;
                while (!AtEnd)
                {
                    var c = _s[_i];
                    if ((c >= '0' && c <= '9') || c == '.' || c == 'e' || c == 'E' || c == '+' || c == '-') _i++;
                    else break;
                }
                var text = _s.Substring(start, _i - start);
                if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
                {
                    throw Error($"bad number '{text}'");
                }
                return d;
            }

            void ExpectWord(string word)
            {
                if (string.CompareOrdinal(_s, _i, word, 0, word.Length) != 0) throw Error($"expected '{word}'");
                _i += word.Length;
            }
        }
    }
}
