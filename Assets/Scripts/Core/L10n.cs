using System;
using System.Collections.Generic;
using System.Globalization;

namespace PipHop.Core
{
    /// <summary>
    /// Strings from translations.json. Keys are the Russian source strings (plus a few *_format keys);
    /// a missing key falls back to English and then to the key itself.
    /// </summary>
    public sealed class L10n
    {
        public static readonly string[] Languages = { "ru", "en", "cs", "de", "fr", "es", "it", "pt-BR", "pl", "uk", "tr", "zh-Hans" };

        private readonly Dictionary<string, object> strings, english;
        public readonly bool Russian;
        public readonly string Language;

        /// <param name="translationsJson">Contents of translations.json, or null for key-only output.</param>
        /// <param name="language">One of <see cref="Languages"/>; anything else behaves like English.</param>
        public L10n(string translationsJson, string language)
        {
            Language = language ?? "en";
            Russian = Language == "ru";
            Dictionary<string, object> all = null;
            try { if (translationsJson != null) all = MiniJson.ParseObject(translationsJson); }
            catch (FormatException) { all = null; }
            english = MiniJson.Obj(all, "en") ?? new Dictionary<string, object>();
            strings = MiniJson.Obj(all, Language) ?? english;
        }

        public string T(string key)
        {
            object value;
            if (strings.TryGetValue(key, out value) && value is string) return (string)value;
            if (english.TryGetValue(key, out value) && value is string) return (string)value;
            return key;
        }

        /// <summary>True when this language has its own entry for the key (no fallback involved).</summary>
        public bool Has(string key)
        {
            object value;
            return strings.TryGetValue(key, out value) && value is string;
        }

        /// <summary>Russian/English-only strings for QA and test builds; player-facing text goes through <see cref="T"/>.</summary>
        public string Custom(string ru, string en) { return Russian ? ru : en; }

        /// <summary>Fills the Apple-style %lld and %@ placeholders of a *_format key in order.</summary>
        public string Format(string key, params object[] args)
        {
            string pattern = T(key);
            int next = 0;
            System.Text.StringBuilder b = new System.Text.StringBuilder();
            for (int i = 0; i < pattern.Length; i++)
            {
                if (pattern[i] == '%' && next < args.Length)
                {
                    int length = string.CompareOrdinal(pattern, i, "%lld", 0, 4) == 0 ? 4 : string.CompareOrdinal(pattern, i, "%@", 0, 2) == 0 ? 2 : 0;
                    if (length > 0)
                    {
                        b.Append(Convert.ToString(args[next++], CultureInfo.InvariantCulture));
                        i += length - 1;
                        continue;
                    }
                }
                b.Append(pattern[i]);
            }
            return b.ToString();
        }
    }
}
