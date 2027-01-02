using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Belt
{
    /// <summary>What Mixed Signals can sound like. The first two go on and on.</summary>
    public enum Noise { Motor, Muzak, Grab, Drop, File, Bin, Turn, Paper, Whoosh, Thud, No, Tool, Flaps, Zap, Chime, Stop, Lever, Tick, Honk, Win, Lose, Count }

    /// <summary>All its sounds, worked out from nothing on another thread the first time it is played: rubber, enamel, and the music of an elevator.</summary>
    public static class BeltSounds
    {
        const int Rate = 32000;
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[(int)Noise.Count];

        public static void Prepare()
        {
            if (work != null) return;
            work = new Task<float[]>[(int)Noise.Count];
            for (int k = 0; k < work.Length; k++) { var n = (Noise)k; work[k] = Task.Run(() => Make(n)); }
        }

        /// <summary>The clip, or null as long as it isn't ready.</summary>
        public static AudioClip Get(Noise n)
        {
            int k = (int)n;
            if (clips[k] != null) return clips[k];
            if (work == null || !work[k].IsCompleted || work[k].IsFaulted) return null;
            var v = work[k].Result;
            clips[k] = AudioClip.Create("Mixed Signals " + n, v.Length, 1, Rate, false);
            clips[k].SetData(v, 0);
            clips[k].hideFlags = HideFlags.DontUnloadUnusedAsset;
            return clips[k];
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Sin(double turns) => (float)Math.Sin(turns * 2 * Math.PI);
        static float Exp(double v) => (float)Math.Exp(v);
        static float Hz(double note) => 440f * (float)Math.Pow(2, (note - 69) / 12.0);

        /// <summary>A band of noise that rings.</summary>
        struct Ringing
        {
            float low, band;
            public float Run(float v, float hz, float sharp, bool lows = false)
            {
                float f = 2f * (float)Math.Sin(Math.PI * Math.Min(hz, Rate * 0.16f) / Rate);
                low += f * band; float high = v - low - band / sharp; band += f * high;
                return lows ? low : band;
            }
        }

        static float[] Level(float[] v, float to)
        {
            float peak = 1e-4f;
            for (int i = 0; i < v.Length; i++) { v[i] = (float)Math.Tanh(v[i]); peak = Math.Max(peak, Math.Abs(v[i])); }
            for (int i = 0; i < v.Length; i++) v[i] *= to / peak;
            return v;
        }

        /// <summary>A little of a tiled hall: echoes that feed on themselves. round: the end of it runs into the start, for a loop.</summary>
        static float[] Echoed(float[] dry, float much, float lasts, bool round = false)
        {
            var wet = new float[dry.Length];
            foreach (int late in new[] { 941, 1087, 1223, 1361 })
            {
                var line = new float[late]; float dull = 0f, keep = (float)Math.Pow(0.001, late / (lasts * Rate)); int p = 0;
                for (int lap = round ? 0 : 1; lap < 2; lap++)
                    for (int i = 0; i < dry.Length; i++) { float v = line[p]; dull += (v - dull) * 0.45f; line[p] = dry[i] + dull * keep; if (++p == late) p = 0; if (lap == 1) wet[i] += v * 0.3f; }
            }
            for (int i = 0; i < wet.Length; i++) wet[i] = dry[i] + wet[i] * much;
            return wet;
        }

        static float[] Of(float seconds, Func<float, float> at, float room, float loud)
        {
            int n = (int)(Rate * seconds), tail = room > 0f ? Rate / 3 : 0;
            var dry = new float[n + tail];
            for (int i = 0; i < n; i++) dry[i] = at(i / (float)Rate) * Math.Min(1f, (n - i) / 300f);
            return Level(room > 0f ? Echoed(dry, room, 0.4f) : dry, loud);
        }

        /// <summary>Makes a loop of it: the piece past the end fades into the beginning.</summary>
        static float[] Loop(float seconds, Func<float, float> at, float loud)
        {
            int n = (int)(Rate * seconds), over = Rate / 4;
            var raw = new float[n + over]; var o = new float[n];
            for (int i = 0; i < raw.Length; i++) raw[i] = at(i / (float)Rate);
            for (int i = 0; i < n; i++) { float u = Math.Min(1f, i / (float)over); o[i] = i < over ? raw[i] * (float)Math.Sqrt(u) + raw[n + i] * (float)Math.Sqrt(1f - u) : raw[i]; }
            return Level(o, loud);
        }

        /// <summary>A bar of a vibraphone, struck softly.</summary>
        static float Vibe(float t, float note, float fades = 3f)
        {
            if (t < 0f) return 0f;
            float hz = Hz(note);
            return (Sin(hz * t) * (1f + 0.25f * Sin(5.2 * t)) + 0.22f * Sin(hz * 4 * t) * Exp(-t * 9)) * Exp(-t * fades) * Math.Min(1f, t * 400f);
        }

        /// <summary>A knock on something: how low, how long it rings.</summary>
        static float Knock(float t, float hz, float fades) => t < 0f ? 0f : (Sin(hz * t) + 0.5f * Sin(hz * 2.76 * t) * Exp(-t * fades) + 0.25f * Sin(hz * 5.4 * t) * Exp(-t * fades * 2)) * Exp(-t * fades) * Math.Min(1f, t * 2500f);

        internal static float[] Make(Noise what)
        {
            var rng = new System.Random((int)what * 77 + 3);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            Ringing a = default, b = default;
            double p = 0;
            const float dt = 1f / Rate;
            float Tune(float t, float each, float fades, params int[] notes) { float v = 0f; for (int k = 0; k < notes.Length; k++) if (notes[k] != 0) v += Vibe(t - k * each, notes[k], fades); return v * 0.5f; }

            switch (what)
            {
                case Noise.Motor: // a belt over its rollers
                    return Loop(2f, t => (Sin(50 * t) * 0.5f + Sin(100 * t) * 0.35f + Sin(149.5 * t) * 0.12f) * (0.85f + 0.15f * Sin(3 * t)) + a.Run(Hiss(), 260f, 1.2f, true) * 0.7f + b.Run(Hiss(), 1500f, 2f) * 0.10f * (0.5f + 0.5f * Sin(6 * t)), 0.6f);
                case Noise.Muzak: return Muzak();
                case Noise.Grab: return Of(0.10f, t => { p += (260 + 500 * t * 8) * dt; return Sin(p) * Exp(-t * 45) * 0.6f + a.Run(Hiss(), 1300f, 1.5f) * Exp(-t * 60) * 0.7f; }, 0f, 0.5f);
                case Noise.Drop: return Of(0.16f, t => { p += (95 + 130 * Exp(-t * 60)) * dt; return Sin(p) * Exp(-t * 26) + a.Run(Hiss(), 700f, 1f, true) * Exp(-t * 50) * 0.7f; }, 0.15f, 0.6f);
                case Noise.File: return Of(0.26f, t => { p += (110 + 160 * Exp(-t * 50)) * dt; return Sin(p) * Exp(-t * 20) + Knock(t - 0.012f, 410f, 30f) * 0.25f + a.Run(Hiss(), 900f + 1800f * t, 1.2f) * Exp(-t * 16) * 0.35f; }, 0.2f, 0.65f);
                case Noise.Bin: return Of(0.5f, t => Knock(t - 0.10f, 170f, 13f) * 0.8f + Knock(t - 0.19f, 236f, 17f) * 0.5f + Knock(t - 0.26f, 203f, 20f) * 0.35f + a.Run(Hiss(), 1500f - 1500f * t, 1.3f) * Exp(-Math.Abs(t - 0.05f) * 25) * 0.4f, 0.35f, 0.65f);
                case Noise.Turn: return Of(0.2f, t => a.Run(Hiss(), 700f + 5200f * t, 1.8f) * Math.Min(1f, t * 25f) * Exp(-t * 14) + Knock(t - 0.13f, 330f, 45f) * 0.5f, 0f, 0.45f);
                case Noise.Paper: return Of(0.42f, t => a.Run(Hiss(), 3600f + 1800f * Sin(t * 13), 1.1f) * (0.35f + 0.65f * Math.Abs(Sin(t * 31 + 2 * Sin(t * 9)))) * Exp(-t * 7) * Math.Min(1f, t * 40f), 0.1f, 0.6f);
                case Noise.Whoosh: return Of(0.55f, t => a.Run(Hiss(), 420f + 1500f * Sin(t * 0.9), 1.7f) * Sin(Math.Min(0.5, t * 0.91)), 0.2f, 0.55f);
                case Noise.Thud: return Of(0.4f, t => { p += (62 + 150 * Exp(-t * 42)) * dt; return Sin(p) * Exp(-t * 12) * 1.4f + Knock(t - 0.10f, 240f, 28f) * 0.35f + a.Run(Hiss(), 500f, 1f, true) * Exp(-t * 30); }, 0.3f, 0.85f);
                case Noise.No: return Of(0.2f, t => (Knock(t, 185f, 22f) + Knock(t - 0.09f, 155f, 22f)) * 0.8f, 0f, 0.5f);
                case Noise.Tool: return Of(0.9f, t => Tune(t, 0.075f, 5f, 76, 81, 88), 0.4f, 0.55f);
                case Noise.Flaps: // plates falling over each other, four a sign
                    return Of(0.72f, t => { float v = 0f; for (int k = 0; k < 13; k++) { float u = t - k * 0.052f - 0.012f * Sin(k * 0.37); if (u >= 0f && u < 0.07f) v += (Knock(u, 900f + 130f * (k % 4), 95f) * 0.5f + Hiss() * Exp(-u * 210)) * (k % 4 == 3 ? 1f : 0.6f); } return v; }, 0.2f, 0.6f);
                case Noise.Zap: return Of(0.8f, t => { p += (520 - 380 * t + 26 * Sin(t * 11)) * dt; return (Sin(p) + 0.4f * Sin(p * 2.01)) * Exp(-t * 4) * Math.Min(1f, t * 60f) * 0.8f; }, 0.4f, 0.6f);
                case Noise.Chime: return Of(1.7f, t => Vibe(t, 79, 2.6f) + Vibe(t - 0.32f, 76, 2.6f) + Vibe(t - 0.64f, 72, 2.2f), 0.5f, 0.6f);
                case Noise.Stop: // everything runs down
                    return Of(1.5f, t => { p += (150 * Exp(-t * 2.1) + 24) * dt; float saw = (float)(2 * (p - Math.Floor(p)) - 1); return a.Run(saw, 700f * Exp(-t * 1.5) + 90f, 1.4f, true) * Exp(-t * 1.6) + Knock(t, 98f, 9f) * 0.8f + Vibe(t - 0.02f, 60, 2f) * 0.3f; }, 0.4f, 0.8f);
                case Noise.Lever: return Of(0.45f, t => Knock(t, 290f, 30f) * 0.7f + Knock(t - 0.13f, 130f, 14f) + a.Run(Hiss(), 1900f, 2f) * Exp(-Math.Abs(t - 0.07f) * 40) * 0.4f, 0.35f, 0.7f);
                case Noise.Tick: return Of(0.22f, t => Vibe(t, 84, 16f) + 0.4f * Vibe(t, 96, 26f), 0.1f, 0.45f);
                case Noise.Honk: // a rubber horn that has had enough
                    return Of(0.34f, t => { p += (214 - 150 * t) * dt; float saw = (float)(2 * (p - Math.Floor(p)) - 1); return (a.Run(saw, 760f, 3f) + 0.5f * b.Run(saw, 1500f, 4f)) * Math.Min(1f, t * 60f) * (t < 0.2f ? 1f : Exp(-(t - 0.2f) * 26)); }, 0.15f, 0.5f);
                case Noise.Win: return Of(2.3f, t => Tune(t, 0.12f, 2.4f, 72, 76, 79, 83, 84, 0, 83, 84, 88) + 0.4f * (Vibe(t - 1.1f, 60, 1.6f) + Vibe(t - 1.1f, 64, 1.6f) + Vibe(t - 1.1f, 67, 1.6f)), 0.5f, 0.7f);
                default: return Of(1.6f, t => Tune(t, 0.22f, 3f, 76, 75, 74, 73) + 0.4f * Vibe(t - 0.9f, 57, 2f), 0.5f, 0.6f);
            }
        }

        /// <summary>Sixteen bars of something nobody ever chose to listen to, and nobody minds: a slow bossa nova.</summary>
        static float[] Muzak()
        {
            const float beat = 60f / 104f;
            const int bars = 16;
            int n = (int)(Rate * beat * 4 * bars);
            var v = new float[n];
            void Hit(float at, float lasts, Func<float, float> f, float loud)
            {
                int from = (int)(at * beat * Rate), many = (int)(lasts * Rate);
                for (int i = 0; i < many; i++) v[(from + i) % n] += f(i / (float)Rate) * loud * Math.Min(1f, (many - i) / 800f);
            }
            // Fmaj7 D7 Gm7 C7, and a way round: Am7 D7 Gm7 C7 / Bbmaj7 Bbm6 Am7 D7
            int[][] chords = { new[] { 53, 57, 60, 64 }, new[] { 50, 54, 60, 64 }, new[] { 55, 58, 62, 65 }, new[] { 48, 58, 62, 64 }, new[] { 57, 60, 64, 67 }, new[] { 58, 62, 65, 69 }, new[] { 58, 61, 65, 67 } };
            int[] order = { 0, 0, 2, 3, 4, 1, 2, 3, 5, 6, 4, 1, 2, 3, 0, 3 };
            int[] roots = { 41, 38, 43, 36, 45, 46, 46 };
            float[] stabs = { 0f, 1.5f, 3f };
            var rng = new System.Random(9);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            for (int bar = 0; bar < bars; bar++)
            {
                var c = chords[order[bar]]; float at = bar * 4f; int root = roots[order[bar]];
                foreach (float s in stabs) foreach (int note in c) { float hz = Hz(note + 12); Hit(at + s + (bar % 2 == 1 && s > 1f ? 0.5f : 0f), 0.75f, t => (Sin(hz * t) + 0.35f * Sin(hz * 2 * t) * Exp(-t * 7) + 0.12f * Sin(hz * 7 * t) * Exp(-t * 22)) * Exp(-t * 4) * Math.Min(1f, t * 300f), 0.085f); }
                foreach (var (b, up) in new[] { (0f, 0), (1.5f, 7), (2f, 7), (3.5f, 0) }) { float hz = Hz(root + up); Hit(at + b, 0.5f, t => (Sin(hz * t) + 0.3f * Sin(hz * 2 * t)) * Exp(-t * 5) * Math.Min(1f, t * 250f), 0.24f); }
                for (int k = 0; k < 8; k++) { float loud = k % 2 == 1 ? 0.030f : 0.018f, last = 0f; Hit(at + k * 0.5f, 0.07f, t => { float h = Hiss(), o = h - last; last = h; return o * Exp(-t * 60); }, loud); }
                foreach (float r in bar % 2 == 0 ? new[] { 0f, 1.5f, 3f } : new[] { 1f, 2f }) Hit(at + r, 0.08f, t => Knock(t, 1650f, 70f), 0.035f);
            }
            // The vibraphone, in no hurry: beats from the start, and the note
            var tune = new[] { (0f, 81), (1.5f, 79), (2f, 76), (3.5f, 77), (6f, 72), (8f, 74), (9.5f, 77), (10f, 81), (11.5f, 79), (13f, 76), (16f, 79), (17.5f, 76), (18f, 72), (19.5f, 74), (21f, 78), (24f, 77), (25.5f, 74), (26f, 70), (28f, 72), (30f, 76),
                               (32f, 81), (33f, 82), (34f, 81), (35.5f, 77), (36f, 79), (38f, 73), (40f, 76), (41.5f, 72), (42f, 69), (44f, 72), (45.5f, 74), (46f, 78), (48f, 77), (49.5f, 74), (50f, 70), (52f, 76), (53.5f, 74), (54f, 72), (56f, 69), (57.5f, 72), (58f, 77) };
            foreach (var (b, note) in tune) Hit(b, 1.6f, t => Vibe(t, note, 2.4f), 0.15f);
            return Level(Echoed(v, 0.35f, 0.6f, true), 0.6f);
        }
    }
}
