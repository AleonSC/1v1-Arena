using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using UnityEngine;

namespace Watch
{
    /// <summary>A step of its own comes three times: far off and dull, nearer, and right there. The last four go round and round.</summary>
    public enum WatchNoise { StepFar, StepNear, StepHere, Work, Work2, Pin, Slip, Cloth, Creak, Zap, Heart, Grab, Caught, Open, Win, Lose, Hum, Deep, Stare, Count }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Apex Rush's: see Synth.</summary>
    public static class WatchSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)WatchNoise.Count];
        static readonly Queue<KeyValuePair<int, Samples>> made = new Queue<KeyValuePair<int, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(WatchNoise which) => clips[(int)which];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = clips.Length;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "You Watch It sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= clips.Length) return;
                Samples samples = null;
                try { samples = WatchSynth.Make((WatchNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<int, Samples>(n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<int, Samples> one;
            lock (made)
            {
                if (made.Count == 0) return;
                one = made.Dequeue();
            }
            left--;
            var s = one.Value;
            if (s == null) return;
            var clip = AudioClip.Create("Watch " + (WatchNoise)one.Key, s.data.Length / s.channels, s.channels, s.rate, false);
            clip.SetData(s.data, 0);
            clip.hideFlags = HideFlags.DontUnloadUnusedAsset; // outlives the scene it was made in
            clips[one.Key] = clip;
        }
    }

    /// <summary>The sounds themselves, made from nothing but tones and noise, in a room with a wooden floor.</summary>
    public static class WatchSynth
    {
        const int Rate = Synth.Rate;
        enum Wave { Round, Bent, Saw, Square }

        /// <summary>One sound that is put together from tones and puffs of noise.</summary>
        sealed class Sheet
        {
            readonly float[] o;
            readonly Hiss random;
            int puffs;
            public Sheet(float seconds, int seed) { o = new float[(int)(seconds * Rate)]; random = new Hiss(seed); }
            public float Luck(float to) => random.Range(0f, to);

            public Sheet Tone(float hz, float lasts, float loud, Wave wave = Wave.Round, float at = 0f, float to = 0f)
            {
                double phase = 0;
                int first = (int)(at * Rate), n = Math.Min((int)(lasts * Rate), o.Length - first);
                for (int i = 0; i < n; i++)
                {
                    float k = (float)i / Rate / lasts;
                    phase += (to > 0f ? hz * Math.Pow(to / hz, k) : hz) / Rate;
                    o[first + i] += Shape(wave, (float)(phase % 1.0)) * loud * Falls((float)i / Rate, lasts, 0.004f);
                }
                return this;
            }

            /// <param name="to">The filter glides there.</param>
            public Sheet Puff(float hz, float q, float lasts, float loud, float at = 0f, float up = 0.004f, float to = 0f)
            {
                var f = new Filter(hz, q); var hiss = new Hiss(911 + 37 * ++puffs + (int)hz);
                int first = (int)(at * Rate), n = Math.Min((int)(lasts * Rate), o.Length - first);
                for (int i = 0; i < n; i++)
                {
                    if (to > 0f && i % 32 == 0) f.Tune(hz * (float)Math.Pow(to / hz, (float)i / n), q);
                    f.Run(hiss.Next());
                    o[first + i] += f.Band * loud * Falls((float)i / Rate, lasts, up);
                }
                return this;
            }

            /// <summary>As if through a wall, or from the other end of the room.</summary>
            public Sheet Dull(float hz)
            {
                var f = new Filter(hz, 0.6f);
                for (int i = 0; i < o.Length; i++) { f.Run(o[i]); o[i] = f.Low; }
                return this;
            }

            static float Shape(Wave w, float p) => w == Wave.Round ? Synth.Sin(p) : w == Wave.Bent ? 1f - 4f * Math.Abs(p - 0.5f) : w == Wave.Saw ? 2f * p - 1f : (float)Math.Tanh(Synth.Sin(p) * 8f);

            /// <summary>Loud at once, and then less and less until it's gone.</summary>
            static float Falls(float t, float lasts, float up) => t < up ? t / up : (float)Math.Exp(-7f * (t - up) / Math.Max(0.001f, lasts - up));

            /// <param name="room">How much of the room is heard with it.</param>
            public Samples Done(float loud, float room = 0.3f)
            {
                if (room > 0f)
                {
                    // Four echoes that go round and round, and get duller each time
                    int[] late = { (int)(0.0137f * Rate), (int)(0.0191f * Rate), (int)(0.0233f * Rate), (int)(0.0277f * Rate) };
                    var hall = new float[o.Length];
                    foreach (int d in late)
                    {
                        var line = new float[d]; float dull = 0f;
                        for (int i = 0; i < o.Length; i++) { float v = line[i % d]; hall[i] += v; dull += (v - dull) * 0.4f; line[i % d] = o[i] + dull * 0.76f; }
                    }
                    for (int i = 0; i < o.Length; i++) o[i] += hall[i] * room * 0.35f;
                }
                float peak = 1e-4f;
                foreach (float v in o) peak = Math.Max(peak, Math.Abs(v));
                int fade = Math.Min(o.Length, Rate / 30);
                for (int i = 0; i < o.Length; i++) o[i] *= loud / peak * Math.Min(1f, (o.Length - i) / (float)fade);
                return new Samples(o);
            }
        }

        public static Samples Make(WatchNoise which)
        {
            float far = which == WatchNoise.Win || which == WatchNoise.Lose || which == WatchNoise.Grab ? 2.6f : which <= WatchNoise.StepHere ? 0.6f : 1.4f;
            var s = new Sheet(far, 31 + (int)which * 17);
            switch (which)
            {
                // It drags its foot, and sets it down: wood on wood
                case WatchNoise.StepFar: return Foot(s).Dull(900f).Done(0.9f, 0.6f);
                case WatchNoise.StepNear: return Foot(s).Dull(2600f).Done(0.92f, 0.4f);
                case WatchNoise.StepHere: return Foot(s).Done(0.95f, 0.25f);
                case WatchNoise.Work: return s.Puff(3900f, 6f, 0.03f, 0.9f).Done(0.35f, 0.15f);
                case WatchNoise.Work2: return s.Puff(4700f, 6f, 0.028f, 0.8f).Tone(2700f, 0.05f, 0.07f, Wave.Bent).Done(0.35f, 0.15f);
                case WatchNoise.Pin: return s.Puff(2600f, 3f, 0.035f, 1.5f).Tone(1560f, 0.28f, 0.2f, Wave.Bent, 0.015f).Tone(2350f, 0.2f, 0.12f, Wave.Bent, 0.03f).Tone(190f, 0.07f, 0.6f, Wave.Square, 0.01f, 120f).Done(0.8f);
                case WatchNoise.Slip: return s.Puff(1500f, 2f, 0.06f, 0.8f).Tone(520f, 0.12f, 0.2f, Wave.Bent, 0f, 210f).Done(0.6f);
                case WatchNoise.Cloth: return s.Puff(900f, 0.7f, 0.24f, 0.4f, 0f, 0.09f, 500f).Done(0.35f, 0.15f);
                case WatchNoise.Creak:
                    for (int i = 0; i < 9; i++) s.Tone(165f + i * 11f + s.Luck(30f), 0.07f, 0.16f, Wave.Saw, i * 0.045f + s.Luck(0.015f));
                    return s.Puff(700f, 2f, 0.3f, 0.3f, 0f, 0.1f).Dull(3600f).Done(0.7f);
                case WatchNoise.Zap: return s.Puff(3800f, 2f, 0.05f, 1f).Puff(5200f, 3f, 0.03f, 0.7f, 0.07f).Tone(100f, 0.09f, 0.25f, Wave.Square).Done(0.6f);
                case WatchNoise.Heart: return s.Tone(62f, 0.18f, 1f, Wave.Round, 0f, 42f).Tone(56f, 0.2f, 0.7f, Wave.Round, 0.19f, 38f).Done(0.95f, 0f);
                case WatchNoise.Grab:
                    foreach (float hz in new[] { 233f, 247f, 349f, 370f, 523f, 740f, 784f }) s.Tone(hz, 1.6f, 0.3f, Wave.Saw, s.Luck(0.015f), hz * 1.05f);
                    return s.Puff(2200f, 0.6f, 0.9f, 2.4f, 0f, 0.004f, 500f).Tone(78f, 1.4f, 1.6f, Wave.Round, 0f, 30f).Puff(700f, 0.5f, 1.4f, 1.2f, 0.5f, 0.2f, 260f).Done(1f, 0.2f);
                case WatchNoise.Caught: return s.Tone(420f, 0.5f, 0.5f, Wave.Saw, 0f, 190f).Puff(1000f, 0.8f, 0.7f, 1.4f, 0.05f, 0.05f, 400f).Tone(90f, 0.5f, 1f, Wave.Round, 0.05f, 42f).Dull(4200f).Done(0.9f, 0.5f);
                case WatchNoise.Open:
                    s.Puff(2000f, 2f, 0.05f, 1.6f).Tone(840f, 0.5f, 0.3f, Wave.Bent).Tone(1270f, 0.4f, 0.2f, Wave.Bent, 0.02f);
                    for (int i = 0; i < 10; i++) s.Tone(1800f + s.Luck(1700f), 0.07f, 0.14f, Wave.Bent, 0.14f + i * 0.045f + s.Luck(0.02f)); // the chain
                    return s.Puff(400f, 1f, 0.22f, 1.2f, 0.62f).Done(0.9f);
                case WatchNoise.Win:
                    foreach (var (hz, at) in new[] { (659f, 0f), (784f, 0.16f), (988f, 0.32f), (784f, 0.48f), (1319f, 0.64f) }) s.Tone(hz, 1.3f, 0.13f, Wave.Round, at).Tone(hz * 4f, 0.35f, 0.03f, Wave.Round, at);
                    return s.Done(0.5f);
                case WatchNoise.Lose:
                    foreach (var (hz, at) in new[] { (659f, 0f), (622f, 0.24f), (554f, 0.5f), (466f, 0.82f) }) s.Tone(hz, 1.6f, 0.13f, Wave.Round, at).Tone(hz * 4.02f, 0.35f, 0.03f, Wave.Round, at);
                    return s.Done(0.5f);
                case WatchNoise.Hum: var low = new Filter(420f, 0.7f); return Round(2f, 0.6f, t => { low.Run(Shape(100f * t)); return low.Low; });
                case WatchNoise.Deep: return Round(4f, 0.9f, t => Synth.Sin(Part(47f * t)) + 0.25f * Synth.Sin(Part(94f * t)) * (0.6f + 0.4f * Synth.Sin(t / 4f)));
                default: return Round(4f, 0.7f, t => Bent(622f * t) + Bent(659.5f * t)); // two notes that don't get on
            }
        }

        /// <summary>Goes round without a seam: everything in it fits into it a whole number of times. The first time round is for the filters to settle.</summary>
        static Samples Round(float seconds, float loud, Func<float, float> at)
        {
            var o = new float[(int)(seconds * Rate)];
            float peak = 1e-4f;
            for (int i = 0; i < o.Length * 2; i++) { float v = o[i % o.Length] = at((float)(i % o.Length) / Rate); if (i >= o.Length) peak = Math.Max(peak, Math.Abs(v)); }
            for (int i = 0; i < o.Length; i++) o[i] *= loud / peak;
            return new Samples(o);
        }

        static Sheet Foot(Sheet s) => s.Puff(620f, 1.4f, 0.13f, 0.8f, 0f, 0.05f, 380f).Tone(128f, 0.16f, 1f, Wave.Round, 0.09f, 66f).Tone(410f, 0.05f, 0.5f, Wave.Bent, 0.09f, 240f).Puff(1500f, 1.5f, 0.035f, 1.4f, 0.09f).Tone(232f, 0.07f, 0.35f, Wave.Bent, 0.15f, 180f);
        static float Part(float p) => p - (float)Math.Floor(p);
        static float Shape(float p) => 2f * Part(p) - 1f;
        static float Bent(float p) => 1f - 4f * Math.Abs(Part(p) - 0.5f);
    }
}
