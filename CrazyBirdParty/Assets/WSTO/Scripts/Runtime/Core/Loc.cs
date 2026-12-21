using System;
using WSTO.Logic;

namespace WSTO
{
    /// <summary>Runtime localization facade. Arabic text is shaped and reordered for the legacy UI renderer.</summary>
    public static class Loc
    {
        static string lang = "en";
        public static event Action Changed;

        public static string Lang => lang;
        public static bool Rtl => StringTable.IsRtl(lang);

        public static void SetLanguage(string l)
        {
            if (Array.IndexOf(StringTable.Languages, l) < 0) l = "en";
            if (l == lang) return;
            lang = l;
            Changed?.Invoke();
        }

        /// <summary>Raw (logical order) translation.</summary>
        public static string Raw(string key) => StringTable.Get(key, lang);

        /// <summary>Translation ready for display.</summary>
        public static string T(string key) => Display(StringTable.Get(key, lang));

        public static string F(string key, params object[] args) => Display(string.Format(StringTable.Get(key, lang), args));

        /// <summary>Prepares any string (including user text) for display.</summary>
        public static string Display(string s) => ArabicShaper.ContainsArabic(s) ? ArabicShaper.ToVisual(s) : s;
    }
}
