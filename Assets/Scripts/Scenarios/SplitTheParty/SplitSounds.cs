using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Split
{
    /// <summary>What Split the Party sounds like, worked out from nothing on another thread: tones that fade, and noise through a filter.</summary>
    public static class SplitSounds
    {
        public const int Rate = 32000;
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[(int)Snd.Count];

        public static void Prepare()
        {
            if (work != null) return;
            work = new Task<float[]>[(int)Snd.Count];
            for (int k = 0; k < work.Length; k++) { var n = (Snd)k; work[k] = Task.Run(() => Make(n)); }
        }

        /// <summary>The clip, or null as long as it isn't ready.</summary>
        public static AudioClip Get(Snd n)
        {
            int k = (int)n;
            if (clips[k] != null) return clips[k];
            if (work == null || !work[k].IsCompleted || work[k].IsFaulted) return null;
            var v = work[k].Result;
            clips[k] = AudioClip.Create("Split " + n, v.Length, 1, Rate, false);
            clips[k].SetData(v, 0);
            clips[k].hideFlags = HideFlags.DontUnloadUnusedAsset;
            return clips[k];
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        enum Wave { Sine, Triangle, Saw }

        /// <summary>A sound that is put together from parts, each from some moment on.</summary>
        sealed class Mix
        {
            readonly float[] v;
            readonly System.Random luck;
            public Mix(float seconds, int seed) { v = new float[(int)(seconds * Rate)]; luck = new System.Random(seed); }
            public float R => (float)luck.NextDouble();

            static float Loud(float u, float fades, float loud) => u < 0.004f ? loud * u / 0.004f : loud * (float)Math.Pow(0.0008f / loud, (u - 0.004f) / fades);

            public void Tone(float at, float hz, float fades, float loud, Wave wave = Wave.Sine, float to = 0f)
            {
                int first = (int)(at * Rate), n = (int)((fades + 0.05f) * Rate);
                double p = 0;
                for (int i = 0; i < n && first + i < v.Length; i++)
                {
                    float u = (float)i / Rate, f = to > 0f ? hz * (float)Math.Pow(to / hz, Math.Min(1f, u / fades)) : hz;
                    p += f / Rate;
                    double q = p - Math.Floor(p);
                    v[first + i] += Loud(u, fades, loud) * (float)(wave == Wave.Sine ? Math.Sin(q * 2 * Math.PI) : wave == Wave.Saw ? q * 2 - 1 : q < 0.5 ? q * 4 - 1 : 3 - q * 4);
                }
            }

            /// <summary>low: everything below, and not what is around it. sharp: how narrow.</summary>
            public void Hiss(float at, float hz, float fades, float loud, float sharp = 1f, bool low = false, float to = 0f)
            {
                int first = (int)(at * Rate), n = (int)((fades + 0.05f) * Rate);
                double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
                for (int i = 0; i < n && first + i < v.Length; i++)
                {
                    float u = (float)i / Rate, f = Math.Min(Rate * 0.45f, to > 0f ? hz * (float)Math.Pow(to / hz, Math.Min(1f, u / fades)) : hz);
                    double w = 2 * Math.PI * f / Rate, q = low ? Math.Pow(10, sharp / 20) : sharp, k = Math.Sin(w) / (2 * q), c = Math.Cos(w), x = luck.NextDouble() * 2 - 1;
                    double y = low ? ((1 - c) / 2 * x + (1 - c) * x1 + (1 - c) / 2 * x2 + 2 * c * y1 - (1 - k) * y2) / (1 + k) : (k * x - k * x2 + 2 * c * y1 - (1 - k) * y2) / (1 + k);
                    x2 = x1; x1 = x; y2 = y1; y1 = y;
                    v[first + i] += Loud(u, fades, loud) * (float)y;
                }
            }

            /// <summary>All of them equally loud at their loudest; SplitAudio says how loud each should be.</summary>
            public float[] Done()
            {
                float most = 0.001f;
                foreach (float x in v) most = Math.Max(most, Math.Abs(x));
                for (int i = 0; i < v.Length; i++) v[i] *= 0.8f / most;
                for (int i = 0, n = Math.Min(200, v.Length); i < n; i++) v[v.Length - 1 - i] *= i / 200f;
                return v;
            }
            /// <summary>The end runs over into the beginning.</summary>
            public float[] Closed(float over)
            {
                Done();
                int n = (int)(over * Rate);
                var all = new float[v.Length - n];
                Array.Copy(v, all, all.Length);
                for (int i = 0; i < n; i++) { float k = (float)i / n; all[i] = v[i] * (float)Math.Sqrt(k) + v[all.Length + i] * (float)Math.Sqrt(1 - k); }
                return all;
            }
        }

        /// <summary>One of the sounds, for whoever wants to hear them without the game (Tools/SplitPress).</summary>
        public static float[] Make(Snd what)
        {
            Mix M(float seconds) => new Mix(seconds, (int)what * 91 + 7);
            Mix m;
            switch (what)
            {
                case Snd.Step: m = M(0.11f); m.Hiss(0f, 1750f, 0.05f, 0.22f, 3f); m.Tone(0f, 420f, 0.05f, 0.06f); return m.Done();
                case Snd.Stomp: m = M(0.16f); m.Hiss(0f, 260f, 0.06f, 0.5f, 3f); m.Tone(0f, 70f, 0.09f, 0.4f); return m.Done();
                case Snd.Dice: m = M(0.75f); for (int i = 0; i < 7; i++) { float u = 0.03f + i * 0.075f + m.R * 0.03f; m.Hiss(u, 1700f + m.R * 1400f, 0.035f, 0.34f * (1f - i * 0.07f), 6f); m.Tone(u, 700f + m.R * 500f, 0.03f, 0.05f); } return m.Done();
                case Snd.Tok: m = M(0.13f); m.Hiss(0f, 1900f, 0.05f, 0.3f, 4f); m.Tone(0f, 620f, 0.06f, 0.1f); return m.Done();
                case Snd.Crit: m = M(0.75f); m.Tone(0f, 660f, 0.5f, 0.13f, Wave.Triangle); m.Tone(0.07f, 880f, 0.5f, 0.13f, Wave.Triangle); m.Tone(0.14f, 1320f, 0.5f, 0.13f, Wave.Triangle); return m.Done();
                case Snd.Fire: m = M(0.6f); m.Hiss(0f, 400f, 0.5f, 0.35f, 0.7f, false, 1300f); return m.Done();
                case Snd.Bow: m = M(0.26f); m.Tone(0f, 190f, 0.12f, 0.2f, Wave.Triangle, 90f); m.Hiss(0.02f, 2600f, 0.16f, 0.12f, 2f); return m.Done();
                case Snd.Hit: m = M(0.26f); m.Hiss(0f, 900f, 0.12f, 0.6f, 0.8f, true, 200f); m.Tone(0f, 150f, 0.14f, 0.4f, Wave.Sine, 50f); m.Tone(0f, 2100f, 0.16f, 0.05f, Wave.Triangle); return m.Done();
                case Snd.Whiff: m = M(0.26f); m.Hiss(0f, 700f, 0.18f, 0.22f, 1.2f, false, 2400f); return m.Done();
                case Snd.Heal: m = M(0.9f); for (int i = 0; i < 4; i++) m.Tone(i * 0.06f, new[] { 523f, 659f, 784f, 1046f }[i], 0.6f, 0.08f); return m.Done();
                case Snd.Fall: m = M(0.55f); m.Hiss(0.26f, 500f, 0.12f, 0.5f, 1f, true); m.Tone(0.26f, 110f, 0.16f, 0.35f, Wave.Sine, 50f); return m.Done();
                case Snd.Shove: m = M(0.34f); m.Hiss(0.1f, 500f, 0.14f, 0.4f); m.Tone(0.1f, 120f, 0.1f, 0.3f); return m.Done();
                case Snd.Scream: m = M(0.85f); m.Tone(0f, 900f, 0.75f, 0.08f, Wave.Saw, 160f); return m.Done();
                case Snd.Coin: m = M(0.42f); for (int i = 0; i < 6; i++) { float f = 2300f + m.R * 1900f; m.Tone(i * 0.035f, f, 0.16f, 0.05f, Wave.Triangle); m.Tone(i * 0.035f, f * 1.51f, 0.1f, 0.03f); } return m.Done();
                case Snd.Creak: m = M(0.45f); m.Tone(0f, 210f, 0.35f, 0.07f, Wave.Saw, 330f); m.Hiss(0f, 900f, 0.3f, 0.06f, 8f, false, 1500f); return m.Done();
                case Snd.Roar: m = M(1.35f); foreach (float f in new[] { 62f, 71f, 94f }) m.Tone(0f, f * 1.5f, 1.2f, 0.22f, Wave.Saw, f * 0.7f); m.Hiss(0f, 500f, 1.2f, 0.6f, 0.7f, true, 150f); return m.Done();
                case Snd.Boom: m = M(1f); m.Hiss(0f, 900f, 0.9f, 1f, 0.5f, true, 60f); m.Tone(0f, 95f, 0.8f, 0.8f, Wave.Sine, 28f); return m.Done();
                case Snd.Blink: m = M(0.4f); m.Tone(0f, 500f, 0.3f, 0.1f, Wave.Sine, 1900f); m.Hiss(0f, 2000f, 0.3f, 0.1f, 2f, false, 6000f); return m.Done();
                case Snd.Squeak: m = M(0.25f); m.Tone(0f, 1700f, 0.07f, 0.07f, Wave.Sine, 2500f); m.Tone(0.1f, 1900f, 0.07f, 0.07f, Wave.Sine, 2700f); return m.Done();
                case Snd.Pour: m = M(1.5f); for (int i = 0; i < 44; i++) m.Tone(i * 0.028f + m.R * 0.02f, 2200f + m.R * 2400f, 0.13f, 0.035f, Wave.Triangle); return m.Done();
                case Snd.Turn: m = M(0.65f); m.Tone(0f, 392f, 0.3f, 0.1f, Wave.Triangle); m.Tone(0.09f, 587f, 0.45f, 0.1f, Wave.Triangle); return m.Done();
                case Snd.Win: m = M(1.45f); for (int i = 0; i < 5; i++) m.Tone(i * 0.12f, new[] { 392f, 523f, 659f, 784f, 1046f }[i], 0.8f, 0.11f, Wave.Triangle); return m.Done();
                case Snd.Hearth: // the braziers, for as long as it goes on
                    m = M(9f);
                    for (int i = 0; i < 90; i++) m.Hiss(i * 0.1f, 180f + 90f * m.R, 0.9f, 0.05f, 0.7f);
                    for (int i = 0; i < 70; i++) m.Hiss(m.R * 8.9f, 1400f + m.R * 3200f, 0.012f + m.R * 0.03f, 0.05f + 0.25f * m.R * m.R, 3f);
                    return m.Closed(1f);
            }
            return new float[Rate / 10];
        }
    }
}
