using System;
using System.Collections.Generic;

namespace WSTO.Logic
{
    public class RacerProgress
    {
        public int racerId;
        public string name;
        public bool isBot;
        public int checkpoint;          // index of last reached checkpoint
        public float distanceToNext;    // metres to the next checkpoint
        public bool finished;
        public float finishTime;        // seconds since race start
        public bool eliminated;
    }

    public static class RaceStandings
    {
        /// <summary>Sorts racers: finishers by time, then by checkpoint (desc), then distance (asc); eliminated last.</summary>
        public static List<RacerProgress> Sort(IEnumerable<RacerProgress> racers)
        {
            var list = new List<RacerProgress>(racers);
            list.Sort(Compare);
            return list;
        }

        public static int Compare(RacerProgress a, RacerProgress b)
        {
            if (a.eliminated != b.eliminated) return a.eliminated ? 1 : -1;
            if (a.finished != b.finished) return a.finished ? -1 : 1;
            if (a.finished) return a.finishTime.CompareTo(b.finishTime);
            if (a.checkpoint != b.checkpoint) return b.checkpoint.CompareTo(a.checkpoint);
            int d = a.distanceToNext.CompareTo(b.distanceToNext);
            return d != 0 ? d : a.racerId.CompareTo(b.racerId);
        }

        public static int PlacementOf(IEnumerable<RacerProgress> racers, int racerId)
        {
            var sorted = Sort(racers);
            for (int i = 0; i < sorted.Count; i++) if (sorted[i].racerId == racerId) return i + 1;
            return 0;
        }

        public static string FormatTime(float seconds)
        {
            if (seconds < 0) seconds = 0;
            int m = (int)(seconds / 60);
            float s = seconds - m * 60;
            return m.ToString("00") + ":" + s.ToString("00.00", System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Very small client-side chat guard. Real moderation must also happen on the server.</summary>
    public static class ChatModeration
    {
        public const int MaxLength = 120;
        static readonly string[] Blocked = { "fuck", "shit", "bitch", "cunt", "nigg", "fag", "whore", "slut", "rape", "kill yourself", "kys" };

        public static string Sanitize(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            text = text.Replace('\n', ' ').Replace('\r', ' ').Trim();
            if (text.Length > MaxLength) text = text.Substring(0, MaxLength);
            string lower = text.ToLowerInvariant();
            var chars = text.ToCharArray();
            foreach (var w in Blocked)
            {
                int idx = 0;
                while ((idx = lower.IndexOf(w, idx, StringComparison.Ordinal)) >= 0)
                {
                    for (int i = idx; i < idx + w.Length && i < chars.Length; i++) if (!char.IsWhiteSpace(chars[i])) chars[i] = '*';
                    idx += w.Length;
                }
            }
            return new string(chars);
        }

        /// <summary>Simple per-sender flood protection: at most N messages per window.</summary>
        public class RateLimiter
        {
            readonly int max; readonly double window;
            readonly Queue<double> stamps = new Queue<double>();
            public RateLimiter(int maxMessages, double windowSeconds) { max = maxMessages; window = windowSeconds; }
            public bool Allow(double now)
            {
                while (stamps.Count > 0 && now - stamps.Peek() > window) stamps.Dequeue();
                if (stamps.Count >= max) return false;
                stamps.Enqueue(now);
                return true;
            }
        }
    }
}
