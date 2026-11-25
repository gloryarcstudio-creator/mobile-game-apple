using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PipHop.Core
{
    /// <summary>
    /// Small strict JSON reader/writer for the game's own data files (wallet, translations, config).
    /// Objects become Dictionary&lt;string, object&gt;, arrays List&lt;object&gt;, numbers double, plus string, bool and null.
    /// </summary>
    public static class MiniJson
    {
        public static object Parse(string text)
        {
            if (text == null) throw new FormatException("JSON text is null");
            int at = 0;
            object value = ReadValue(text, ref at);
            SkipSpace(text, ref at);
            if (at != text.Length) throw new FormatException("Unexpected JSON content at " + at);
            return value;
        }

        public static Dictionary<string, object> ParseObject(string text)
        {
            Dictionary<string, object> map = Parse(text) as Dictionary<string, object>;
            if (map == null) throw new FormatException("JSON root is not an object");
            return map;
        }

        private static void SkipSpace(string s, ref int at)
        {
            while (at < s.Length)
            {
                char c = s[at];
                if (c == ' ' || c == '\t' || c == '\n' || c == '\r' || c == '﻿') at++;
                else break;
            }
        }

        private static object ReadValue(string s, ref int at)
        {
            SkipSpace(s, ref at);
            if (at >= s.Length) throw new FormatException("Unexpected end of JSON");
            char c = s[at];
            if (c == '{')
            {
                at++;
                Dictionary<string, object> map = new Dictionary<string, object>();
                SkipSpace(s, ref at);
                if (at < s.Length && s[at] == '}') { at++; return map; }
                while (true)
                {
                    SkipSpace(s, ref at);
                    if (at >= s.Length || s[at] != '"') throw new FormatException("Expected a JSON key at " + at);
                    string key = ReadString(s, ref at);
                    SkipSpace(s, ref at);
                    if (at >= s.Length || s[at] != ':') throw new FormatException("Expected ':' at " + at);
                    at++;
                    map[key] = ReadValue(s, ref at);
                    SkipSpace(s, ref at);
                    if (at >= s.Length) throw new FormatException("Unterminated JSON object");
                    if (s[at] == ',') { at++; continue; }
                    if (s[at] == '}') { at++; return map; }
                    throw new FormatException("Expected ',' or '}' at " + at);
                }
            }
            if (c == '[')
            {
                at++;
                List<object> list = new List<object>();
                SkipSpace(s, ref at);
                if (at < s.Length && s[at] == ']') { at++; return list; }
                while (true)
                {
                    list.Add(ReadValue(s, ref at));
                    SkipSpace(s, ref at);
                    if (at >= s.Length) throw new FormatException("Unterminated JSON array");
                    if (s[at] == ',') { at++; continue; }
                    if (s[at] == ']') { at++; return list; }
                    throw new FormatException("Expected ',' or ']' at " + at);
                }
            }
            if (c == '"') return ReadString(s, ref at);
            if (Matches(s, at, "true")) { at += 4; return true; }
            if (Matches(s, at, "false")) { at += 5; return false; }
            if (Matches(s, at, "null")) { at += 4; return null; }
            int start = at;
            while (at < s.Length)
            {
                char d = s[at];
                if ((d >= '0' && d <= '9') || d == '-' || d == '+' || d == '.' || d == 'e' || d == 'E') at++;
                else break;
            }
            if (at == start) throw new FormatException("Unexpected JSON character at " + at);
            return double.Parse(s.Substring(start, at - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        private static bool Matches(string s, int at, string word)
        {
            return string.CompareOrdinal(s, at, word, 0, word.Length) == 0;
        }

        private static string ReadString(string s, ref int at)
        {
            at++;
            StringBuilder b = new StringBuilder();
            while (true)
            {
                if (at >= s.Length) throw new FormatException("Unterminated JSON string");
                char c = s[at++];
                if (c == '"') return b.ToString();
                if (c != '\\') { b.Append(c); continue; }
                if (at >= s.Length) throw new FormatException("Unterminated JSON escape");
                char e = s[at++];
                switch (e)
                {
                    case 'n': b.Append('\n'); break;
                    case 't': b.Append('\t'); break;
                    case 'r': b.Append('\r'); break;
                    case 'b': b.Append('\b'); break;
                    case 'f': b.Append('\f'); break;
                    case 'u':
                        if (at + 4 > s.Length) throw new FormatException("Bad JSON unicode escape");
                        b.Append((char)int.Parse(s.Substring(at, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        at += 4;
                        break;
                    default: b.Append(e); break;
                }
            }
        }

        public static string Quote(string value)
        {
            StringBuilder b = new StringBuilder(value.Length + 2);
            AppendQuoted(b, value);
            return b.ToString();
        }

        public static void AppendQuoted(StringBuilder b, string value)
        {
            b.Append('"');
            foreach (char c in value)
            {
                switch (c)
                {
                    case '"': b.Append("\\\""); break;
                    case '\\': b.Append("\\\\"); break;
                    case '\n': b.Append("\\n"); break;
                    case '\r': b.Append("\\r"); break;
                    case '\t': b.Append("\\t"); break;
                    default:
                        if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else b.Append(c);
                        break;
                }
            }
            b.Append('"');
        }

        // Typed accessors that tolerate missing keys, like org.json's opt* methods.
        public static string Str(Dictionary<string, object> map, string key, string fallback)
        {
            object v;
            return map != null && map.TryGetValue(key, out v) && v is string ? (string)v : fallback;
        }

        public static bool Flag(Dictionary<string, object> map, string key, bool fallback)
        {
            object v;
            return map != null && map.TryGetValue(key, out v) && v is bool ? (bool)v : fallback;
        }

        public static double Num(Dictionary<string, object> map, string key, double fallback)
        {
            object v;
            return map != null && map.TryGetValue(key, out v) && v is double ? (double)v : fallback;
        }

        public static Dictionary<string, object> Obj(Dictionary<string, object> map, string key)
        {
            object v;
            return map != null && map.TryGetValue(key, out v) ? v as Dictionary<string, object> : null;
        }

        public static List<object> Arr(Dictionary<string, object> map, string key)
        {
            object v;
            return map != null && map.TryGetValue(key, out v) ? v as List<object> : null;
        }
    }
}
