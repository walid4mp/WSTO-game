using System.Collections.Generic;
using System.Text;

namespace WSTO.Logic
{
    /// <summary>
    /// Minimal Arabic contextual shaping + visual RTL ordering for renderers that do not shape text
    /// (Unity's legacy UI.Text). Converts logical Arabic to Presentation Forms-B glyphs and reverses
    /// the line so it displays correctly in a left-to-right renderer. Latin/digit runs keep their order.
    /// </summary>
    public static class ArabicShaper
    {
        // isolated, final, initial, medial (0 = form does not exist)
        static readonly Dictionary<char, char[]> Forms = new Dictionary<char, char[]>
        {
            { '\u0621', new[] { '\uFE80', '\0', '\0', '\0' } },
            { '\u0622', new[] { '\uFE81', '\uFE82', '\0', '\0' } },
            { '\u0623', new[] { '\uFE83', '\uFE84', '\0', '\0' } },
            { '\u0624', new[] { '\uFE85', '\uFE86', '\0', '\0' } },
            { '\u0625', new[] { '\uFE87', '\uFE88', '\0', '\0' } },
            { '\u0626', new[] { '\uFE89', '\uFE8A', '\uFE8B', '\uFE8C' } },
            { '\u0627', new[] { '\uFE8D', '\uFE8E', '\0', '\0' } },
            { '\u0628', new[] { '\uFE8F', '\uFE90', '\uFE91', '\uFE92' } },
            { '\u0629', new[] { '\uFE93', '\uFE94', '\0', '\0' } },
            { '\u062A', new[] { '\uFE95', '\uFE96', '\uFE97', '\uFE98' } },
            { '\u062B', new[] { '\uFE99', '\uFE9A', '\uFE9B', '\uFE9C' } },
            { '\u062C', new[] { '\uFE9D', '\uFE9E', '\uFE9F', '\uFEA0' } },
            { '\u062D', new[] { '\uFEA1', '\uFEA2', '\uFEA3', '\uFEA4' } },
            { '\u062E', new[] { '\uFEA5', '\uFEA6', '\uFEA7', '\uFEA8' } },
            { '\u062F', new[] { '\uFEA9', '\uFEAA', '\0', '\0' } },
            { '\u0630', new[] { '\uFEAB', '\uFEAC', '\0', '\0' } },
            { '\u0631', new[] { '\uFEAD', '\uFEAE', '\0', '\0' } },
            { '\u0632', new[] { '\uFEAF', '\uFEB0', '\0', '\0' } },
            { '\u0633', new[] { '\uFEB1', '\uFEB2', '\uFEB3', '\uFEB4' } },
            { '\u0634', new[] { '\uFEB5', '\uFEB6', '\uFEB7', '\uFEB8' } },
            { '\u0635', new[] { '\uFEB9', '\uFEBA', '\uFEBB', '\uFEBC' } },
            { '\u0636', new[] { '\uFEBD', '\uFEBE', '\uFEBF', '\uFEC0' } },
            { '\u0637', new[] { '\uFEC1', '\uFEC2', '\uFEC3', '\uFEC4' } },
            { '\u0638', new[] { '\uFEC5', '\uFEC6', '\uFEC7', '\uFEC8' } },
            { '\u0639', new[] { '\uFEC9', '\uFECA', '\uFECB', '\uFECC' } },
            { '\u063A', new[] { '\uFECD', '\uFECE', '\uFECF', '\uFED0' } },
            { '\u0641', new[] { '\uFED1', '\uFED2', '\uFED3', '\uFED4' } },
            { '\u0642', new[] { '\uFED5', '\uFED6', '\uFED7', '\uFED8' } },
            { '\u0643', new[] { '\uFED9', '\uFEDA', '\uFEDB', '\uFEDC' } },
            { '\u0644', new[] { '\uFEDD', '\uFEDE', '\uFEDF', '\uFEE0' } },
            { '\u0645', new[] { '\uFEE1', '\uFEE2', '\uFEE3', '\uFEE4' } },
            { '\u0646', new[] { '\uFEE5', '\uFEE6', '\uFEE7', '\uFEE8' } },
            { '\u0647', new[] { '\uFEE9', '\uFEEA', '\uFEEB', '\uFEEC' } },
            { '\u0648', new[] { '\uFEED', '\uFEEE', '\0', '\0' } },
            { '\u0649', new[] { '\uFEEF', '\uFEF0', '\0', '\0' } },
            { '\u064A', new[] { '\uFEF1', '\uFEF2', '\uFEF3', '\uFEF4' } },
        };

        static bool IsTransparent(char c) => (c >= '\u064B' && c <= '\u065F') || c == '\u0670';
        static bool IsTatweel(char c) => c == '\u0640';
        static bool IsArabicLetter(char c) => Forms.ContainsKey(c) || IsTatweel(c);
        static bool JoinsForward(char c) => IsTatweel(c) || (Forms.TryGetValue(c, out var f) && f[2] != '\0');

        public static bool ContainsArabic(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s) if ((c >= '\u0600' && c <= '\u06FF') || (c >= '\uFE70' && c <= '\uFEFF')) return true;
            return false;
        }

        static int PrevSolid(string s, int i) { for (int j = i - 1; j >= 0; j--) if (!IsTransparent(s[j])) return j; return -1; }
        static int NextSolid(string s, int i) { for (int j = i + 1; j < s.Length; j++) if (!IsTransparent(s[j])) return j; return -1; }

        static char LamAlef(char alef, bool final)
        {
            switch (alef)
            {
                case '\u0622': return final ? '\uFEF6' : '\uFEF5';
                case '\u0623': return final ? '\uFEF8' : '\uFEF7';
                case '\u0625': return final ? '\uFEFA' : '\uFEF9';
                case '\u0627': return final ? '\uFEFC' : '\uFEFB';
                default: return '\0';
            }
        }

        /// <summary>Contextual shaping in logical order (no reordering).</summary>
        public static string Shape(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!Forms.TryGetValue(c, out var forms)) { sb.Append(c); continue; }

                int p = PrevSolid(s, i);
                bool prevJoins = p >= 0 && JoinsForward(s[p]);
                int n = NextSolid(s, i);

                if (c == '\u0644' && n >= 0)
                {
                    char lig = LamAlef(s[n], prevJoins);
                    if (lig != '\0')
                    {
                        sb.Append(lig);
                        // keep any harakat between lam and alef
                        for (int k = i + 1; k < n; k++) sb.Append(s[k]);
                        i = n;
                        continue;
                    }
                }

                bool nextJoins = n >= 0 && IsArabicLetter(s[n]) && forms[2] != '\0';
                char outc;
                if (prevJoins && nextJoins) outc = forms[3];
                else if (prevJoins) outc = forms[1] != '\0' ? forms[1] : forms[0];
                else if (nextJoins) outc = forms[2];
                else outc = forms[0];
                sb.Append(outc == '\0' ? c : outc);
            }
            return sb.ToString();
        }

        static bool IsStrongLtr(char c) => (c < '\u0590' && char.IsLetterOrDigit(c)) || (c >= '\u0700' && c < '\uFB1D' && char.IsLetterOrDigit(c));

        static char Mirror(char c)
        {
            switch (c)
            {
                case '(': return ')'; case ')': return '(';
                case '[': return ']'; case ']': return '[';
                case '{': return '}'; case '}': return '{';
                case '<': return '>'; case '>': return '<';
                case '«': return '»'; case '»': return '«';
                default: return c;
            }
        }

        /// <summary>Shapes and reorders one line for display in a left-to-right renderer.</summary>
        public static string ToVisual(string logical)
        {
            if (!ContainsArabic(logical)) return logical;
            var lines = logical.Split('\n');
            for (int li = 0; li < lines.Length; li++) lines[li] = VisualLine(Shape(lines[li]));
            return string.Join("\n", lines);
        }

        static string VisualLine(string s)
        {
            // Build runs: LTR runs (strong LTR chars plus neutrals sandwiched between them) stay in order.
            var runs = new List<string>();
            var cur = new StringBuilder();
            bool curLtr = false;
            int i = 0;
            while (i < s.Length)
            {
                char c = s[i];
                bool ltr = IsStrongLtr(c);
                if (!ltr && curLtr && (c == ' ' || c == '.' || c == ':' || c == '-' || c == '/' || c == ',' || c == '%' || c == '+'))
                {
                    // neutral inside an LTR run if the next strong char is LTR too
                    int j = i + 1;
                    while (j < s.Length && !IsStrongLtr(s[j]) && !ArabicChar(s[j])) j++;
                    if (j < s.Length && IsStrongLtr(s[j])) ltr = true;
                }
                if (cur.Length > 0 && ltr != curLtr) { runs.Add((curLtr ? "L" : "R") + cur); cur.Clear(); }
                curLtr = ltr;
                cur.Append(c);
                i++;
            }
            if (cur.Length > 0) runs.Add((curLtr ? "L" : "R") + cur);

            var outSb = new StringBuilder(s.Length);
            for (int r = runs.Count - 1; r >= 0; r--)
            {
                string run = runs[r];
                if (run[0] == 'L') outSb.Append(run, 1, run.Length - 1);
                else for (int k = run.Length - 1; k >= 1; k--) outSb.Append(Mirror(run[k]));
            }
            return outSb.ToString();
        }

        static bool ArabicChar(char c) => (c >= '\u0600' && c <= '\u06FF') || (c >= '\uFE70' && c <= '\uFEFF');
    }
}
