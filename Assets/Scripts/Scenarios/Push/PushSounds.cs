using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Push
{
    /// <summary>What Pushover can sound like. The first four go on and on.</summary>
    public enum Noise { Slide, Hum, Roll, Room, Clink1, Clink2, Clink3, Clink4, Shot, Ram, Thud, Clang, Bonk, Gate, Block, Smash, Magnet, Tilt, Flat, Tray, No, Rush, Edge, Fall, Win, Lose, Come, Count }

    /// <summary>All its sounds, worked out from nothing on another thread the first time it is played: metal on metal, in a box that is lit up.</summary>
    public static class PushSounds
    {
        internal const int Rate = 32000;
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
            clips[k] = AudioClip.Create("Pushover " + n, v.Length, 1, Rate, false);
            clips[k].SetData(v, 0);
            clips[k].hideFlags = HideFlags.DontUnloadUnusedAsset;
            return clips[k];
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        internal static float Sin(double phase) => (float)Math.Sin(phase * 2 * Math.PI);
        internal static float Exp(double v) => (float)Math.Exp(v);
        internal static float Hz(double note) => 440f * (float)Math.Pow(2, (note - 69) / 12.0);

        /// <summary>A band of sound that rings.</summary>
        internal struct Ringing
        {
            float low, band;
            public float Run(float v, float hz, float sharp, bool lows = false)
            {
                float f = 2f * (float)Math.Sin(Math.PI * Math.Min(hz, Rate * 0.16f) / Rate);
                low += f * band; float high = v - low - band / sharp; band += f * high;
                return lows ? low : band;
            }
        }

        // How a round flat plate rings: its lowest note, and the rest of them against that
        static readonly float[] Plate = { 1f, 1.73f, 2.33f, 3.91f, 4.11f, 6.30f }, Loud = { 1f, 0.75f, 0.6f, 0.4f, 0.35f, 0.2f };

        /// <summary>A disc that is struck. fades: how fast its lowest note does; the high ones go first.</summary>
        static float Disc(float t, float hz, float fades)
        {
            if (t < 0f) return 0f;
            float v = 0f;
            for (int k = 0; k < Plate.Length; k++) if (hz * Plate[k] < 15000f) v += Sin(hz * Plate[k] * t + k * 0.21) * Loud[k] * Exp(-t * fades * (0.7f + 0.35f * Plate[k]));
            return v * Math.Min(1f, t * 3000f);
        }

        /// <summary>A little of a room: some echoes that feed on themselves.</summary>
        static float[] Echoed(float[] dry, float much, float lasts)
        {
            int[] combs = { 811, 907, 1013, 1153 };
            var wet = new float[dry.Length];
            foreach (int late in combs)
            {
                var line = new float[late]; float dull = 0f; int p = 0;
                float keep = (float)Math.Pow(0.001, late / (lasts * Rate));
                for (int i = 0; i < dry.Length; i++) { float v = line[p]; dull += (v - dull) * 0.5f; line[p] = dry[i] + dull * keep; if (++p == late) p = 0; wet[i] += v * 0.3f; }
            }
            for (int i = 0; i < wet.Length; i++) wet[i] = dry[i] + wet[i] * much;
            return wet;
        }

        static float[] Level(float[] v, float to)
        {
            float peak = 1e-4f;
            for (int i = 0; i < v.Length; i++) { v[i] = (float)Math.Tanh(v[i]); peak = Math.Max(peak, Math.Abs(v[i])); }
            for (int i = 0; i < v.Length; i++) v[i] *= to / peak;
            return v;
        }

        static float[] Of(float seconds, Func<float, float> at, float room, float lasts, float loud)
        {
            int n = (int)(Rate * seconds), tail = room > 0f ? (int)(Rate * lasts) : 0;
            var dry = new float[n + tail];
            for (int i = 0; i < n; i++) dry[i] = at(i / (float)Rate) * Math.Min(1f, (n - i) / 300f);
            return Level(room > 0f ? Echoed(dry, room, lasts) : dry, loud);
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

        /// <summary>Notes one after the other on something between a bell and a toy piano.</summary>
        static float Notes(float t, float each, float fades, params int[] notes)
        {
            float v = 0f;
            for (int k = 0; k < notes.Length; k++)
            {
                float u = t - k * each;
                if (u < 0f || notes[k] == 0) continue;
                float hz = Hz(notes[k]);
                v += (Sin(hz * u) + 0.5f * Sin(hz * 2 * u) * Exp(-u * 6) + 0.35f * Sin(hz * 4.02 * u) * Exp(-u * 14)) * Exp(-u * fades) * Math.Min(1f, u * 900f);
            }
            return v * 0.5f;
        }

        static float[] Make(Noise what)
        {
            var rng = new System.Random((int)what * 91 + 7);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            float Any(float x, float y) => x + (float)rng.NextDouble() * (y - x);
            Ringing a = default, b = default, c = default;
            double p = 0, q = 0;
            const float dt = 1f / Rate;
            // So many small knocks, spread over so long
            float[][] Knocks(int many, float over, float low, float high)
            {
                var k = new float[many][];
                for (int i = 0; i < many; i++) k[i] = new[] { over * (float)Math.Pow(rng.NextDouble(), 1.6), Any(low, high), Any(0.25f, 1f) };
                return k;
            }
            float Shower(float[][] knocks, float t, float fades) { float v = 0f; foreach (var k in knocks) { float u = t - k[0]; if (u >= 0f && u < 0.35f) v += Disc(u, k[1], fades) * k[2]; } return v; }

            switch (what)
            {
                case Noise.Slide: // a heap of coins on the move: no single one of them, but all of them rubbing
                {
                    var knocks = new float[150][];
                    for (int i = 0; i < knocks.Length; i++) knocks[i] = new[] { Any(-0.2f, 2.3f), Any(2600f, 5600f), Any(0.1f, 0.5f) };
                    return Loop(2f, t => a.Run(Hiss(), 3400f, 1.1f) * 0.35f + b.Run(Hiss(), 6200f, 1.6f) * 0.35f + Shower(knocks, t, 40f) * 0.30f, 0.7f);
                }
                case Noise.Hum: return Loop(1f, t => (Sin(60 * t) + 0.6f * Sin(120 * t) + 0.4f * Sin(180 * t + 0.3) + 0.3f * Sin(300 * t)) * (0.75f + 0.25f * Sin(8 * t)) * 0.8f + 0.12f * Sin(1440 * t) * (0.5f + 0.5f * Sin(16 * t)), 0.7f);
                case Noise.Roll: return Loop(1.5f, t => { float turn = 0.6f + 0.4f * Sin(t * 4 / 1.5); return (a.Run(Hiss(), 170f, 1.4f, true) * 2.2f + b.Run(Hiss(), 900f, 3f) * 0.5f + c.Run(Hiss(), 2300f, 9f) * 0.35f) * turn; }, 0.8f);
                case Noise.Room: // the other machines, further off
                {
                    var tunes = new[] { 0f, 0.7f, 1.9f, 3.1f, 4.0f, 5.2f, 6.4f };
                    return Loop(8f, t =>
                    {
                        float v = a.Run(Hiss(), 420f, 0.8f, true) * 0.16f;
                        for (int k = 0; k < tunes.Length; k++) { float u = t - tunes[k]; if (u > 0f && u < 1.2f) { int step = (int)(u * 9f); v += Sin(Hz(72 + new[] { 0, 4, 7, 12, 7, 4, 9, 5, 2, 0, 12 }[(step * (k + 1)) % 11] + k % 3 * 5) * u) * 0.05f * Math.Min(1f, u * 30f) * (1.2f - u); } }
                        return b.Run(v, 1500f, 0.7f, true);
                    }, 0.5f);
                }
                case Noise.Clink1: return Of(0.35f, t => Disc(t, 3300f, 20f) + 0.5f * Disc(t - 0.031f, 3900f, 26f) + Hiss() * Exp(-t * 500) * 0.6f, 0.25f, 0.25f, 0.75f);
                case Noise.Clink2: return Of(0.35f, t => Disc(t, 3950f, 24f) + 0.35f * Disc(t - 0.047f, 3100f, 30f) + Hiss() * Exp(-t * 600) * 0.6f, 0.25f, 0.25f, 0.75f);
                case Noise.Clink3: return Of(0.3f, t => Disc(t, 2700f, 26f) + 0.6f * Disc(t - 0.019f, 4400f, 34f) + 0.3f * Disc(t - 0.058f, 3500f, 34f) + Hiss() * Exp(-t * 450) * 0.7f, 0.25f, 0.25f, 0.75f);
                case Noise.Clink4: return Of(0.3f, t => Disc(t, 4700f, 30f) + Hiss() * Exp(-t * 700) * 0.6f, 0.25f, 0.25f, 0.7f);
                case Noise.Shot: // spat out by air
                    return Of(0.2f, t => { p += (180 + 700 * Exp(-t * 60)) * dt; return Sin(p) * Exp(-t * 32) * 0.7f + a.Run(Hiss(), 1500f + 2500f * Exp(-t * 30), 1.2f) * Exp(-t * 26) * 0.8f + Disc(t - 0.008f, 4100f, 45f) * 0.3f; }, 0f, 0f, 0.6f);
                case Noise.Ram: // valve, air, and a lot of steel getting under way
                    return Of(0.7f, t =>
                    {
                        p += (55 + 70 * Math.Min(1f, t * 3)) * dt;
                        float go = Math.Min(1f, Math.Max(0f, (t - 0.10f) * 14f)) * Exp(-Math.Max(0f, t - 0.45f) * 14f);
                        return Disc(t, 900f, 40f) * 0.5f * Exp(-t * 20) + (a.Run(Hiss(), 700f + 1900f * t, 1.3f) * 0.9f + Sin(p) * 0.7f + b.Run(Hiss(), 160f, 1.2f, true) * 1.6f) * go;
                    }, 0.2f, 0.3f, 0.85f);
                case Noise.Thud:
                    return Of(0.5f, t => { p += (44 + 130 * Exp(-t * 34)) * dt; return Sin(p) * Exp(-t * 9) * 1.5f + a.Run(Hiss(), 420f, 1f, true) * Exp(-t * 24) * 1.6f + Disc(t, 620f, 26f) * 0.25f; }, 0.35f, 0.4f, 0.95f);
                case Noise.Clang: // the ram against solid gold: a bell that somebody drove into
                    return Of(1.6f, t =>
                    {
                        p += (62 + 150 * Exp(-t * 40)) * dt;
                        float bell = Sin(311 * t) * Exp(-t * 2.6) + 0.8f * Sin(622.7 * t) * Exp(-t * 3.2) + 0.7f * Sin(746 * t) * Exp(-t * 4) + 0.6f * Sin(933 * t + 0.1) * Exp(-t * 5) + 0.5f * Sin(1256 * t) * Exp(-t * 6) + 0.35f * Sin(1863 * t) * Exp(-t * 9) + 0.3f * Sin(2734 * t) * Exp(-t * 13);
                        return Sin(p) * Exp(-t * 11) * 1.3f + bell * 0.45f + Hiss() * Exp(-t * 160) * 0.8f;
                    }, 0.4f, 0.7f, 0.95f);
                case Noise.Bonk: return Of(0.6f, t => (Sin(233 * t) * Exp(-t * 9) + 0.6f * Sin(559 * t) * Exp(-t * 12) + 0.4f * Sin(941 * t) * Exp(-t * 17)) * 0.8f + a.Run(Hiss(), 900f, 1f) * Exp(-t * 80) * 0.6f, 0.3f, 0.4f, 0.7f);
                case Noise.Gate: // steel comes up, and locks
                    return Of(0.55f, t =>
                    {
                        float u = t - 0.09f;
                        return a.Run(Hiss(), 900f + 9000f * Math.Min(0.1f, t), 1.6f) * Exp(-Math.Max(0f, u) * 40) * Math.Min(1f, t * 25f) * 0.9f + Disc(u, 520f, 12f) * 0.8f + Disc(u - 0.02f, 1130f, 20f) * 0.4f + (u > 0f ? Sin(78 * u) * Exp(-u * 18) * 1.2f : 0f);
                    }, 0.3f, 0.4f, 0.85f);
                case Noise.Block:
                    return Of(1f, t => { p += (50 + 120 * Exp(-t * 30)) * dt; return Sin(p) * Exp(-t * 10) * 1.3f + Disc(t, 392f, 6f) * 0.7f + Disc(t - 0.012f, 587f, 8f) * 0.5f + Hiss() * Exp(-t * 90) * 0.8f; }, 0.35f, 0.6f, 0.95f);
                case Noise.Smash:
                {
                    var bits = Knocks(26, 0.7f, 1200f, 4200f);
                    return Of(1.3f, t => { p += (40 + 160 * Exp(-t * 26)) * dt; return Sin(p) * Exp(-t * 8) * 1.4f + Disc(t, 330f, 9f) * 0.6f + a.Run(Hiss(), 1700f, 0.8f) * Exp(-t * 11) * 1.1f + Shower(bits, t, 22f) * 0.35f; }, 0.35f, 0.6f, 0.95f);
                }
                case Noise.Magnet: return Of(0.7f, t => { p += (90 + 420 * t / 0.7f) * dt; q += (180.7 + 840 * t / 0.7f) * dt; return (Sin(p) + 0.6f * Sin(q) + 0.3f * Sin(q * 2)) * Math.Min(1f, t * 8f) * Exp(-Math.Max(0f, t - 0.4f) * 9) * (0.7f + 0.3f * Sin(30 * t)); }, 0.25f, 0.4f, 0.7f);
                case Noise.Tilt: // the whole machine groans, and an alarm goes
                    return Of(1.2f, t =>
                    {
                        p += (70 + 26 * Math.Sin(t * 9)) * dt;
                        float saw = (float)(2 * (p - Math.Floor(p)) - 1), alarm = Math.Sign(Sin((t % 0.24f < 0.12f ? 740 : 587) * t)) * 0.16f;
                        return a.Run(saw + Hiss() * 0.5f, 340f + 160f * Sin(t * 1.3), 4f) * 0.9f * Math.Min(1f, t * 12f) * Exp(-Math.Max(0f, t - 0.8f) * 6) + alarm * (t < 0.72f ? 1f : 0f) + b.Run(Hiss(), 130f, 1.2f, true) * 1.4f * Exp(-t * 3);
                    }, 0.3f, 0.5f, 0.8f);
                case Noise.Flat: // a plate that has fallen over, faster and faster until it lies still
                {
                    var falls = new float[16]; float at = 0f, gap = 0.17f;
                    for (int k = 0; k < falls.Length; k++) { falls[k] = at; at += gap; gap *= 0.80f; }
                    return Of(1.2f, t => { float v = 0f; for (int k = 0; k < falls.Length; k++) { float u = t - falls[k]; if (u >= 0f && u < 0.5f) v += (Disc(u, 760f + 12f * k, 14f) * 0.6f + Sin(96 * u) * Exp(-u * 26)) * (1f - k / 20f) * (k == 0 ? 1.4f : 0.6f); } return v; }, 0.3f, 0.4f, 0.85f);
                }
                case Noise.Tray: return Of(0.3f, t => Notes(t, 0.05f, 16f, 88, 95) + Disc(t, 3600f, 24f) * 0.35f, 0.2f, 0.25f, 0.6f);
                case Noise.No: return Of(0.22f, t => (Math.Sign(Sin(147 * t)) * 0.5f + Math.Sign(Sin(139 * t)) * 0.3f) * (t % 0.11f < 0.075f ? 1f : 0f) * Exp(-t * 5), 0f, 0f, 0.4f);
                case Noise.Rush: return Of(1.5f, t => Notes(t, 0.09f, 6f, 65, 69, 72, 77, 81, 84, 89, 0, 84, 89) + a.Run(Hiss(), 800f + 5000f * Math.Min(1f, t), 1.4f) * 0.4f * Math.Min(1f, t * 2f) * Exp(-Math.Max(0f, t - 0.6f) * 7), 0.4f, 0.7f, 0.85f);
                case Noise.Edge: return Of(0.9f, t => { float u = t % 0.3f; return (Sin(880 * u) + 0.4f * Sin(1760 * u)) * Exp(-u * 9) * Math.Min(1f, u * 200f) * 0.8f + (t < 0.6f ? 0.3f * Sin(698 * u) * Exp(-u * 9) : 0f); }, 0.3f, 0.4f, 0.6f);
                case Noise.Fall: // the statue goes over the edge, into a tray of coins
                {
                    var bits = Knocks(70, 1.3f, 2300f, 5200f);
                    return Of(2.6f, t =>
                    {
                        float u = t - 0.35f;
                        p += (u < 0f ? 620 - 900 * t : 40 + 170 * Exp(-u * 22)) * dt;
                        if (u < 0f) return Sin(p) * 0.35f * Math.Min(1f, t * 10f);
                        return Sin(p) * Exp(-u * 6) * 1.6f + (Sin(233 * u) * Exp(-u * 2.4) + 0.7f * Sin(466 * u) * Exp(-u * 3) + 0.6f * Sin(587 * u) * Exp(-u * 4) + 0.4f * Sin(987 * u) * Exp(-u * 7)) * 0.4f + Shower(bits, u, 20f) * 0.30f + Hiss() * Exp(-u * 60) * 0.8f;
                    }, 0.4f, 0.8f, 0.98f);
                }
                case Noise.Win: return Of(2.2f, t => Notes(t, 0.115f, 3.2f, 65, 69, 72, 77, 0, 72, 77, 81, 84, 0, 0, 84, 89) + 0.5f * Notes(t - 1.38f, 0f, 2.2f, 65, 69, 72), 0.4f, 0.8f, 0.8f);
                case Noise.Lose: return Of(1.6f, t => Notes(t, 0.21f, 3.4f, 72, 71, 70, 69) * (1f - 0.15f * Sin(6 * t)), 0.4f, 0.8f, 0.65f);
                default: // Come: a coin goes in, and the machine wakes up
                    return Of(1.7f, t => Disc(t, 3500f, 12f) * 0.5f + Disc(t - 0.16f, 3900f, 16f) * 0.4f + Disc(t - 0.27f, 3300f, 20f) * 0.35f + (t > 0.45f ? Notes(t - 0.45f, 0.075f, 6f, 60, 65, 69, 72, 77, 81, 84) : 0f), 0.4f, 0.7f, 0.75f);
            }
        }
    }
}
