using System;
using System.Text;

namespace WSTO.Logic
{
    /// <summary>Human friendly room codes: 6 characters without ambiguous glyphs (0/O, 1/I/L).</summary>
    public static class RoomCode
    {
        public const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
        public const int Length = 6;

        public static string Generate(Random rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var sb = new StringBuilder(Length);
            for (int i = 0; i < Length; i++) sb.Append(Alphabet[rng.Next(Alphabet.Length)]);
            return sb.ToString();
        }

        /// <summary>Uppercases, trims and maps commonly confused characters. Returns null if invalid.</summary>
        public static string Normalize(string input)
        {
            if (string.IsNullOrEmpty(input)) return null;
            var sb = new StringBuilder(Length);
            foreach (char raw in input)
            {
                if (char.IsWhiteSpace(raw) || raw == '-') continue;
                char c = char.ToUpperInvariant(raw);
                if (Alphabet.IndexOf(c) < 0) return null; // rejects 0/O/1/I/L and symbols
                sb.Append(c);
            }
            return sb.Length == Length ? sb.ToString() : null;
        }

        public static bool IsValid(string code) => Normalize(code) != null;
    }
}
