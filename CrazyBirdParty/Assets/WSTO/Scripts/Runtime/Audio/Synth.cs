using System;

namespace WSTO
{
    public enum Sfx
    {
        Jump, Boing, Land, Bonk, Bump, Squawk, FallWhistle, Splash, Laugh, Cry, Angry, Surprise, Chirp, Cheer,
        Click, Coin, Checkpoint, Countdown, Go, Win, Lose, Whoosh, Pop, Honk, Splat, Tag
    }

    public enum MusicTrack { None, Menu, Race, Lobby, Tension, Prank }

    /// <summary>
    /// Tiny software synthesizer. Every sound effect and music loop in the game is generated here,
    /// so all audio is original and needs no licensing.
    /// </summary>
    public static class Synth
    {
        public const int Rate = 22050;

        static float Env(float t, float attack, float length)
        {
            if (t < attack) return t / attack;
            float r = 1f - (t - attack) / Math.Max(0.0001f, length - attack);
            return r < 0 ? 0 : r * r;
        }

        static float Sin(double phase) => (float)Math.Sin(phase * Math.PI * 2);
        static float Saw(double phase) => (float)(2 * (phase - Math.Floor(phase + 0.5)));
        static float Square(double phase) => phase - Math.Floor(phase) < 0.5 ? 1f : -1f;
        static float Tri(double phase) { double p = phase - Math.Floor(phase); return (float)(p < 0.5 ? 4 * p - 1 : 3 - 4 * p); }

        public static float[] Make(Sfx s)
        {
            var rng = new Random((int)s * 7919 + 13);
            switch (s)
            {
                case Sfx.Jump: return Sweep(0.16f, 320, 760, Wave.Sine, 0.01f, 0.5f);
                case Sfx.Boing: return Boing();
                case Sfx.Land: return Thump(0.14f, 90, rng, 0.5f);
                case Sfx.Bump: return Thump(0.09f, 140, rng, 0.35f);
                case Sfx.Bonk: return Mix(Sweep(0.14f, 950, 380, Wave.Square, 0.002f, 0.25f), Noise(0.06f, rng, 0.25f, 0.3f));
                case Sfx.Squawk: return Squawk(rng);
                case Sfx.FallWhistle: return Sweep(1.0f, 1500, 280, Wave.Sine, 0.05f, 0.35f, sustain: true);
                case Sfx.Splash: return Noise(0.55f, rng, 0.6f, 0.08f);
                case Sfx.Laugh: return Laugh();
                case Sfx.Cry: return Cry();
                case Sfx.Angry: return Angry();
                case Sfx.Surprise: return Sweep(0.26f, 420, 1250, Wave.Tri, 0.01f, 0.5f);
                case Sfx.Chirp: return Mix(Sweep(0.08f, 2000, 3100, Wave.Sine, 0.005f, 0.35f), Delay(Sweep(0.08f, 2100, 3300, Wave.Sine, 0.005f, 0.3f), 0.11f));
                case Sfx.Cheer: return Arp(new[] { 523f, 659f, 784f, 1047f }, 0.08f, Wave.Square, 0.25f);
                case Sfx.Click: return Sweep(0.035f, 1600, 1200, Wave.Sine, 0.001f, 0.4f);
                case Sfx.Coin: return Arp(new[] { 988f, 1319f }, 0.08f, Wave.Square, 0.22f, 0.25f);
                case Sfx.Checkpoint: return Arp(new[] { 523f, 659f, 784f, 1047f }, 0.07f, Wave.Tri, 0.45f, 0.25f);
                case Sfx.Countdown: return Tone(0.16f, 660, Wave.Square, 0.25f);
                case Sfx.Go: return Mix(Tone(0.45f, 990, Wave.Square, 0.25f), Tone(0.45f, 1485, Wave.Tri, 0.2f));
                case Sfx.Win: return Arp(new[] { 523f, 659f, 784f, 659f, 784f, 1047f, 1047f }, 0.13f, Wave.Tri, 0.45f, 0.5f);
                case Sfx.Lose: return SadTrombone();
                case Sfx.Whoosh: return Noise(0.3f, rng, 0.4f, 0.5f, rising: true);
                case Sfx.Pop: return Sweep(0.06f, 900, 1800, Wave.Sine, 0.002f, 0.5f);
                case Sfx.Honk: return Honk();
                case Sfx.Splat: return Mix(Noise(0.25f, rng, 0.6f, 0.15f), Thump(0.12f, 120, rng, 0.3f));
                case Sfx.Tag: return Arp(new[] { 784f, 1175f }, 0.07f, Wave.Square, 0.3f);
            }
            return new float[Rate / 10];
        }

        enum Wave { Sine, Square, Saw, Tri }

        static float Osc(Wave w, double ph)
        {
            switch (w)
            {
                case Wave.Square: return Square(ph) * 0.6f;
                case Wave.Saw: return Saw(ph) * 0.6f;
                case Wave.Tri: return Tri(ph);
                default: return Sin(ph);
            }
        }

        static float[] Sweep(float len, float f0, float f1, Wave w, float attack, float vol, bool sustain = false)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, k = t / len;
                float f = f0 * (float)Math.Pow(f1 / f0, k);
                ph += f / Rate;
                float env = sustain ? Math.Min(1f, t / attack) * (k > 0.85f ? (1 - k) / 0.15f : 1f) : Env(t, attack, len);
                d[i] = Osc(w, ph) * env * vol;
            }
            return d;
        }

        static float[] Tone(float len, float f, Wave w, float vol) => Sweep(len, f, f, w, 0.005f, vol, true);

        static float[] Noise(float len, Random rng, float vol, float smooth, bool rising = false)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, k = t / len;
                float a = rising ? (float)Math.Sin(k * Math.PI) : Env(t, 0.005f, len);
                float sm = rising ? 0.05f + k * 0.5f : smooth;
                lp += ((float)rng.NextDouble() * 2 - 1 - lp) * sm;
                d[i] = lp * a * vol * 2f;
            }
            return d;
        }

        static float[] Thump(float len, float f, Random rng, float vol)
        {
            var d = Sweep(len, f * 1.8f, f * 0.6f, Wave.Sine, 0.002f, vol);
            var nz = Noise(len * 0.4f, rng, vol * 0.4f, 0.2f);
            return Mix(d, nz);
        }

        static float[] Arp(float[] notes, float step, Wave w, float vol, float tail = 0.15f)
        {
            int n = (int)((notes.Length * step + tail) * Rate);
            var d = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                int start = (int)(k * step * Rate);
                float len = k == notes.Length - 1 ? step + tail : step * 1.3f;
                var tone = Sweep(len, notes[k], notes[k], w, 0.004f, vol);
                for (int i = 0; i < tone.Length && start + i < n; i++) d[start + i] += tone[i];
            }
            return d;
        }

        static float[] Mix(float[] a, float[] b)
        {
            var d = new float[Math.Max(a.Length, b.Length)];
            for (int i = 0; i < d.Length; i++) d[i] = (i < a.Length ? a[i] : 0) + (i < b.Length ? b[i] : 0);
            return d;
        }

        static float[] Delay(float[] a, float seconds)
        {
            int off = (int)(seconds * Rate);
            var d = new float[a.Length + off];
            Array.Copy(a, 0, d, off, a.Length);
            return d;
        }

        static float[] Boing()
        {
            int n = (int)(0.45f * Rate);
            var d = new float[n]; double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = 180 + 420 * (float)Math.Exp(-t * 6) + 40 * Sin(t * 18);
                ph += f / Rate;
                d[i] = Sin(ph) * Env(t, 0.005f, 0.45f) * 0.5f;
            }
            return d;
        }

        static float[] Squawk(Random rng)
        {
            int n = (int)(0.28f * Rate);
            var d = new float[n]; double ph = 0, ph2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = 620 + 180 * Sin(t * 9) - t * 600;
                ph2 += 90.0 / Rate;
                ph += (f + 140 * Sin(ph2)) / Rate;
                float v = Saw(ph) * 0.5f + ((float)rng.NextDouble() - 0.5f) * 0.15f;
                d[i] = v * Env(t, 0.01f, 0.28f) * 0.45f;
            }
            return d;
        }

        static float[] Laugh()
        {
            int n = (int)(1.0f * Rate);
            var d = new float[n]; double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float pulse = Math.Max(0, Sin(t * 7.5f - 0.25f));
                float f = 520 - t * 140 + 30 * Sin(t * 40);
                ph += f / Rate;
                float formant = Saw(ph) * 0.6f + Sin(ph * 2.01) * 0.3f;
                d[i] = formant * pulse * pulse * Env(t, 0.02f, 1.0f) * 0.5f;
            }
            return d;
        }

        static float[] Cry()
        {
            int n = (int)(1.1f * Rate);
            var d = new float[n]; double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = 640 - t * 260 + 35 * Sin(t * 7);
                ph += f / Rate;
                d[i] = (Tri(ph) * 0.7f + Sin(ph * 2) * 0.2f) * Env(t, 0.06f, 1.1f) * 0.45f;
            }
            return d;
        }

        static float[] Angry()
        {
            int n = (int)(0.5f * Rate);
            var d = new float[n]; double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                ph += (170 + 25 * Sin(t * 13)) / Rate;
                float am = 0.6f + 0.4f * Sin(t * 32);
                d[i] = Saw(ph) * am * Env(t, 0.02f, 0.5f) * 0.45f;
            }
            return d;
        }

        static float[] Honk()
        {
            int n = (int)(0.4f * Rate);
            var d = new float[n]; double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                ph += (240 - t * 60) / Rate;
                d[i] = (Square(ph) * 0.4f + Saw(ph * 2) * 0.2f) * Env(t, 0.01f, 0.4f) * 0.55f;
            }
            return d;
        }

        static float[] SadTrombone()
        {
            float[] notes = { 392f, 370f, 349f, 330f };
            float[] lens = { 0.35f, 0.35f, 0.35f, 1.1f };
            int total = 0; foreach (var l in lens) total += (int)(l * Rate);
            var d = new float[total]; int pos = 0; double ph = 0;
            for (int k = 0; k < notes.Length; k++)
            {
                int n = (int)(lens[k] * Rate);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    float vib = k == 3 ? 8 * Sin(t * 6) : 0;
                    ph += (notes[k] * 0.5f + vib) / Rate;
                    d[pos + i] = (Saw(ph) * 0.5f + Sin(ph) * 0.3f) * Env(t, 0.03f, lens[k]) * 0.5f;
                }
                pos += n;
            }
            return d;
        }

        // ---------------------------------------------------------------- music

        struct Style { public float bpm; public int[] scale; public int root; public int[] chords; public float swing; public float drive; public bool minor; }

        static Style StyleFor(MusicTrack t)
        {
            switch (t)
            {
                case MusicTrack.Race: return new Style { bpm = 138, root = 50, scale = new[] { 0, 2, 4, 7, 9 }, chords = new[] { 0, 5, 3, 4 }, drive = 1f };
                case MusicTrack.Lobby: return new Style { bpm = 112, root = 48, scale = new[] { 0, 2, 4, 7, 9 }, chords = new[] { 0, 3, 5, 4 }, swing = 0.12f, drive = 0.7f };
                case MusicTrack.Tension: return new Style { bpm = 100, root = 45, scale = new[] { 0, 3, 5, 7, 10 }, chords = new[] { 0, 5, 3, 4 }, drive = 0.5f, minor = true };
                case MusicTrack.Prank: return new Style { bpm = 128, root = 52, scale = new[] { 0, 2, 4, 7, 9 }, chords = new[] { 0, 4, 5, 3 }, swing = 0.08f, drive = 0.9f };
                default: return new Style { bpm = 100, root = 48, scale = new[] { 0, 2, 4, 7, 9 }, chords = new[] { 0, 5, 3, 4 }, swing = 0.1f, drive = 0.45f };
            }
        }

        static float Midi(float n) => 440f * (float)Math.Pow(2, (n - 69) / 12.0);

        /// <summary>Generates a seamless 8 bar loop (thread-safe, no Unity API).</summary>
        public static float[] MakeMusic(MusicTrack track)
        {
            var st = StyleFor(track);
            var rng = new Random((int)track * 101 + 7);
            float beat = 60f / st.bpm;
            int bars = 8, steps = bars * 16;
            float step = beat / 4f;
            int n = (int)(steps * step * Rate);
            var d = new float[n];

            // melody: pentatonic random walk with repetition per 2 bars
            var motif = new int[32];
            int deg = 2;
            for (int i = 0; i < 32; i++)
            {
                deg = Math.Max(0, Math.Min(st.scale.Length * 2 - 1, deg + rng.Next(-2, 3)));
                motif[i] = rng.NextDouble() < 0.35 ? -1 : deg;
            }

            for (int s = 0; s < steps; s++)
            {
                int bar = s / 16, inBar = s % 16;
                float swing = (inBar % 2 == 1) ? st.swing * step : 0f;
                int start = (int)((s * step + swing) * Rate);
                int chordRoot = st.root + ScaleNote(st, st.chords[(bar / 2) % st.chords.Length]);

                // kick on beats, snare on 2 & 4, hats on 8ths
                if (inBar % 4 == 0 && (st.drive > 0.6f || inBar % 8 == 0)) AddKick(d, start, 0.55f);
                if (inBar == 4 || inBar == 12) AddSnare(d, start, rng, 0.22f * (0.5f + st.drive * 0.5f));
                if (inBar % 2 == 0) AddHat(d, start, rng, 0.06f * st.drive + 0.02f);

                // bass on 8ths (root/fifth)
                if (inBar % 2 == 0)
                {
                    int bn = chordRoot - 12 + ((inBar % 8 == 4) ? 7 : 0);
                    AddNote(d, start, step * 1.8f, Midi(bn), Wave.Tri, 0.22f);
                }
                // chord stabs
                if (inBar == 0 || inBar == 6 || inBar == 10)
                {
                    int third = st.minor ? 3 : 4;
                    AddNote(d, start, step * 3f, Midi(chordRoot + 12), Wave.Square, 0.035f);
                    AddNote(d, start, step * 3f, Midi(chordRoot + 12 + third), Wave.Square, 0.03f);
                    AddNote(d, start, step * 3f, Midi(chordRoot + 19), Wave.Square, 0.03f);
                }
                // lead on 8ths, phrase repeats, last 2 bars vary
                if (inBar % 2 == 0 && bar >= 2)
                {
                    int mi = ((bar % 2) * 8 + inBar / 2) + (bar >= 6 ? 16 : 0);
                    int dg = motif[mi % 32];
                    if (dg >= 0)
                    {
                        int note = st.root + 12 + ScaleNote(st, dg);
                        AddNote(d, start, step * 1.6f, Midi(note), Wave.Tri, 0.09f);
                    }
                }
            }
            // soft limiter
            for (int i = 0; i < n; i++) d[i] = (float)Math.Tanh(d[i] * 1.2f) * 0.8f;
            return d;
        }

        static int ScaleNote(Style st, int degree)
        {
            int oct = degree / st.scale.Length;
            return st.scale[degree % st.scale.Length] + 12 * oct;
        }

        static void AddNote(float[] d, int start, float len, float f, Wave w, float vol)
        {
            int n = (int)(len * Rate);
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                int idx = (start + i) % d.Length; // wrap for seamless loop
                float t = i / (float)Rate;
                ph += f / Rate;
                d[idx] += Osc(w, ph) * Env(t, 0.006f, len) * vol;
            }
        }

        static void AddKick(float[] d, int start, float vol)
        {
            int n = (int)(0.18f * Rate); double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                ph += (50 + 110 * (float)Math.Exp(-t * 30)) / Rate;
                d[(start + i) % d.Length] += Sin(ph) * Env(t, 0.001f, 0.18f) * vol;
            }
        }

        static void AddSnare(float[] d, int start, Random rng, float vol)
        {
            int n = (int)(0.14f * Rate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                d[(start + i) % d.Length] += ((float)rng.NextDouble() * 2 - 1) * Env(t, 0.001f, 0.14f) * vol;
            }
        }

        static void AddHat(float[] d, int start, Random rng, float vol)
        {
            int n = (int)(0.035f * Rate); float prev = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float w = (float)rng.NextDouble() * 2 - 1;
                float hp = w - prev; prev = w;
                d[(start + i) % d.Length] += hp * Env(t, 0.001f, 0.035f) * vol;
            }
        }
    }
}
