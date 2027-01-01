using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Manor
{
    /// <summary>All there is to hear. Bell is the last one, and there is one for each room of the house.</summary>
    public enum ManorNoise
    {
        Foot, Door, Rattle, Shot, Shove, Click, Tug, Snap, Search, Key, Take, Dust, Drink, Bite, Pop, Hurt, Hit, Fall, Butler, Hound, Cook, Windup, Play, Hop, Dark, No, Pick, Heart, Tick, Chime, Out, Lost, Drone,
        Bell, All = Bell + Sim.House.Rooms,
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class ManorSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)ManorNoise.All];
        static readonly Queue<KeyValuePair<int, Samples>> made = new Queue<KeyValuePair<int, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet. which: a ManorNoise, or Bell and the room it rings for.</summary>
        public static AudioClip Get(ManorNoise which, int more = 0) => clips[(int)which + more];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = clips.Length;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Guest of Horror sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= clips.Length) return;
                Samples samples = null;
                try { samples = ManorSynth.Make(n); }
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
            var clip = AudioClip.Create("Manor " + one.Key, s.data.Length / s.channels, s.channels, s.rate, false);
            clip.SetData(s.data, 0);
            clip.hideFlags = HideFlags.DontUnloadUnusedAsset; // outlives the scene it was made in
            clips[one.Key] = clip;
        }
    }

    /// <summary>The sounds themselves, made from nothing but tones and noise, as the mockup made them.</summary>
    public static class ManorSynth
    {
        const int Rate = Synth.Rate;

        /// <summary>One sound that is put together from tones and puffs of noise.</summary>
        sealed class Sheet
        {
            readonly float[] o;
            readonly Hiss random;
            int puffs;
            public Sheet(float seconds, int seed) { o = new float[(int)(seconds * Rate)]; random = new Hiss(seed); }
            public float Luck(float to) => random.Range(0f, to);

            /// <summary>up: how long it takes to get loud. square: how much of a square wave there is in it, or under 0 of a sawtooth.</summary>
            public Sheet Tone(float hz, float lasts, float loud, float at = 0f, float to = 0f, float square = 0f, float up = 0.004f)
            {
                double phase = 0;
                int first = (int)(at * Rate), n = Math.Min((int)(lasts * Rate), o.Length - first);
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / Rate, k = t / lasts;
                    phase += (to > 0f ? hz * Math.Pow(to / hz, k) : hz) / Rate;
                    float s = Synth.Sin((float)(phase % 1.0));
                    if (square > 0f) s = s * (1f - square) + (float)Math.Tanh(s * 6f) * square;
                    else if (square < 0f) { float u = (float)(phase % 1.0) * 2f; s = s * (1f + square) - (u > 1f ? u - 2f : u) * square; }
                    o[first + i] += s * loud * Falls(t, lasts, up);
                }
                return this;
            }

            /// <summary>low: all that is under that pitch, and not only what is near it.</summary>
            public Sheet Puff(float hz, float q, float lasts, float loud, float at = 0f, float to = 0f, bool low = false, float up = 0.004f)
            {
                var f = new Filter(hz, q); var hiss = new Hiss(911 + 37 * ++puffs + (int)hz);
                int first = (int)(at * Rate), n = Math.Min((int)(lasts * Rate), o.Length - first);
                for (int i = 0; i < n; i++) { if (to > 0f && i % 32 == 0) f.Tune(hz * (float)Math.Pow(to / hz, (float)i / n), q); f.Run(hiss.Next()); o[first + i] += (low ? f.Low : f.Band) * loud * Falls((float)i / Rate, lasts, up); }
                return this;
            }

            /// <summary>Loud at once, and then less and less until it's gone.</summary>
            static float Falls(float t, float lasts, float up) => t < up ? t / up : (float)Math.Exp(-7f * (t - up) / Math.Max(0.001f, lasts - up));

            /// <param name="room">How much of the house is heard with it.</param>
            public Samples Done(float loud, float room = 0.3f)
            {
                if (room > 0f)
                {
                    // Four echoes that go round and round, and get duller each time
                    int[] late = { (int)(0.0297f * Rate), (int)(0.0371f * Rate), (int)(0.0411f * Rate), (int)(0.0437f * Rate) };
                    var hall = new float[o.Length];
                    foreach (int d in late)
                    {
                        var line = new float[d]; float dull = 0f;
                        for (int i = 0; i < o.Length; i++) { float v = line[i % d]; hall[i] += v; dull += (v - dull) * 0.45f; line[i % d] = o[i] + dull * 0.82f; }
                    }
                    for (int i = 0; i < o.Length; i++) o[i] += hall[i] * room * 0.35f;
                }
                // Half the rate and eight bits or so, as if it had to fit on the disc
                for (int i = 0; i + 1 < o.Length; i += 2) o[i] = o[i + 1] = (o[i] + o[i + 1]) * 0.5f;
                float peak = 1e-4f;
                foreach (float v in o) peak = Math.Max(peak, Math.Abs(v));
                int fade = Math.Min(o.Length, Rate / 30);
                for (int i = 0; i < o.Length; i++) o[i] *= loud / peak * Math.Min(1f, (o.Length - i) / (float)fade);
                return new Samples(o);
            }
        }

        public static Samples Make(int which)
        {
            if (which == (int)ManorNoise.Drone)
            {
                // Something large that is asleep: three notes that don't quite agree, and dull
                var a = new Filter(210f, 0.8f); var b = new Filter(160f, 0.8f);
                return HeistSynth.Round(16f, 0.8f, t =>
                {
                    a.Run(Saw(55f * t) + 0.7f * Synth.Sin(82.25f * t)); b.Run(Saw(55.5625f * t));
                    return a.Low * (0.7f + 0.3f * Synth.Sin(t / 16f)) + b.Low * (0.6f + 0.4f * Synth.Sin(t * 2f / 16f + 0.3f));
                });
            }
            var s = new Sheet(which == (int)ManorNoise.Out || which == (int)ManorNoise.Lost ? 4f : which == (int)ManorNoise.Door || which == (int)ManorNoise.Chime || which == (int)ManorNoise.Butler || which == (int)ManorNoise.Cook || which == (int)ManorNoise.Search ? 2.4f : 1.3f, 31 + which * 17);
            if (which >= (int)ManorNoise.Bell)
            {
                float hz = 1180f + (which - (int)ManorNoise.Bell) * 105f; // each room has its own
                for (int i = 0; i < 4; i++) s.Tone(hz, 0.5f, 0.3f, i * 0.085f).Tone(hz * 2.76f, 0.3f, 0.12f, i * 0.085f);
                return s.Done(0.6f);
            }
            switch ((ManorNoise)which)
            {
                case ManorNoise.Foot: return s.Puff(470f, 2f, 0.07f, 0.9f, 0f, 0f, true).Tone(95f, 0.07f, 0.5f, 0f, 60f).Done(0.5f);
                case ManorNoise.Door:
                    s.Puff(1800f, 4f, 0.05f, 1f).Tone(180f, 0.08f, 0.4f, 0.02f, 90f, 0.8f);
                    for (int i = 0; i < 7; i++) s.Tone(260f + i * 34f + s.Luck(60f), 0.16f, 0.09f, 0.38f + i * 0.1f, 200f + i * 30f, -1f, 0.03f);
                    return s.Puff(260f, 1f, 0.25f, 1.4f, 1.38f, 0f, true).Tone(80f, 0.22f, 0.9f, 1.38f, 45f).Done(0.85f);
                case ManorNoise.Rattle:
                    for (int i = 0; i < 4; i++) s.Puff(2400f, 5f, 0.05f, 1.2f, i * 0.07f).Tone(220f, 0.05f, 0.25f, i * 0.07f, 120f, 0.8f);
                    return s.Done(0.7f);
                case ManorNoise.Shot: return s.Puff(3800f, 0.7f, 0.34f, 1.6f, 0f, 300f, true).Tone(170f, 0.24f, 0.8f, 0f, 38f).Puff(900f, 1f, 0.95f, 0.25f, 0.05f, 200f, true).Done(1f, 0.5f);
                case ManorNoise.Shove: return s.Puff(700f, 2f, 0.18f, 1f, 0f, 1500f).Done(0.5f);
                case ManorNoise.Click: return s.Puff(3000f, 5f, 0.03f, 1f).Done(0.5f);
                case ManorNoise.Tug: return s.Puff(2800f, 7f, 0.06f, 1f).Tone(420f, 0.05f, 0.1f, 0f, 380f, 0.6f).Done(0.45f);
                case ManorNoise.Snap: return s.Puff(4200f, 2f, 0.1f, 1.6f).Tone(1240f, 0.5f, 0.22f, 0f, 1190f, 0.7f).Tone(120f, 0.13f, 0.5f, 0f, 50f).Done(0.95f);
                case ManorNoise.Search: for (int i = 0; i < 6; i++) s.Puff(2600f + s.Luck(1500f), 2f, 0.1f, 0.8f, i * 0.24f + s.Luck(0.06f)); return s.Done(0.35f);
                case ManorNoise.Key: return s.Tone(660f, 0.6f, 0.3f).Tone(880f, 0.6f, 0.3f, 0.09f).Tone(1320f, 0.8f, 0.3f, 0.18f).Done(0.7f);
                case ManorNoise.Take: return s.Tone(520f, 0.5f, 0.3f).Tone(780f, 0.5f, 0.3f, 0.09f).Done(0.6f);
                case ManorNoise.Dust: return s.Tone(196f, 0.5f, 0.3f).Puff(900f, 0.8f, 0.4f, 0.2f).Done(0.45f);
                case ManorNoise.Drink: for (int i = 0; i < 3; i++) s.Tone(180f + i * 25f, 0.12f, 0.5f, i * 0.2f, 330f + i * 30f); return s.Done(0.5f);
                case ManorNoise.Bite: return s.Puff(1600f, 3f, 0.14f, 1.6f).Tone(300f, 0.34f, 0.5f, 0f, 70f, -1f).Tone(880f, 0.22f, 0.08f, 0.1f, 0f, 0.9f).Tone(740f, 0.22f, 0.08f, 0.2f, 0f, 0.9f).Tone(622f, 0.3f, 0.08f, 0.3f, 0f, 0.9f).Done(0.95f);
                case ManorNoise.Pop: return s.Puff(1400f, 1f, 0.22f, 1f, 0f, 0f, true).Done(0.6f);
                case ManorNoise.Hurt: return s.Tone(320f, 0.25f, 0.4f, 0f, 170f, -0.8f).Puff(600f, 1f, 0.14f, 1f, 0f, 0f, true).Done(0.85f);
                case ManorNoise.Hit: return s.Puff(900f, 1f, 0.13f, 1.3f, 0f, 0f, true).Tone(130f, 0.12f, 0.5f, 0f, 60f).Done(0.7f);
                case ManorNoise.Fall: return s.Tone(90f, 0.33f, 0.9f, 0f, 36f).Puff(300f, 1f, 0.34f, 1.2f, 0f, 0f, true).Done(0.85f);
                case ManorNoise.Butler: return s.Tone(92f, 1.8f, 0.5f, 0f, 70f, -0.8f, 0.3f).Tone(139f, 1.6f, 0.3f, 0.1f, 98f, -0.8f, 0.3f).Puff(500f, 2f, 1.5f, 0.3f, 0.1f, 260f, false, 0.3f).Done(0.75f);
                case ManorNoise.Hound: for (int i = 0; i < 3; i++) s.Tone(260f, 0.14f, 0.5f, i * 0.17f, 110f, -1f).Puff(900f, 2f, 0.12f, 1f, i * 0.17f); return s.Done(0.85f);
                case ManorNoise.Cook: return s.Tone(74f, 1.3f, 0.7f, 0f, 48f, -0.9f, 0.1f).Puff(400f, 3f, 1.1f, 0.6f, 0.1f).Tone(2100f, 1f, 0.1f, 0.9f, 2000f).Done(0.9f);
                case ManorNoise.Windup: return s.Puff(300f, 2f, 0.38f, 1f, 0f, 1400f, false, 0.1f).Done(0.45f);
                case ManorNoise.Play: return s.Tone(62f, 1f, 0.5f, 0f, 124f, -1f, 0.2f).Puff(300f, 2f, 0.8f, 0.5f, 0f, 1200f).Done(0.6f);
                case ManorNoise.Hop: return s.Puff(5200f, 0.7f, 0.3f, 1f).Done(0.3f, 0f);
                case ManorNoise.Dark: return s.Puff(1500f, 1f, 0.7f, 1f, 0f, 200f).Tone(70f, 0.8f, 0.4f, 0f, 40f).Done(0.7f);
                case ManorNoise.No: return s.Tone(110f, 0.14f, 0.4f, 0f, 90f, 0.9f).Done(0.35f, 0f);
                case ManorNoise.Pick: return s.Tone(330f, 0.09f, 0.4f, 0f, 440f, 0.9f).Done(0.3f, 0f);
                case ManorNoise.Heart: return s.Tone(62f, 0.14f, 1f, 0f, 44f).Tone(56f, 0.14f, 0.7f, 0.2f, 40f).Done(0.9f, 0f);
                case ManorNoise.Tick: return s.Puff(2600f, 8f, 0.03f, 1f).Tone(1250f, 0.03f, 0.2f, 0f, 0f, 0.6f).Done(0.4f);
                case ManorNoise.Chime: // a tall clock, twice
                    for (int i = 0; i < 2; i++) s.Tone(330f, 1.1f, 0.5f, i * 0.75f).Tone(332.5f, 1.1f, 0.3f, i * 0.75f).Tone(911f, 0.7f, 0.2f, i * 0.75f).Tone(1780f, 0.35f, 0.1f, i * 0.75f);
                    return s.Done(0.7f);
                case ManorNoise.Out: return s.Puff(500f, 1f, 2.4f, 0.6f, 0f, 3000f, true).Tone(392f, 2.4f, 0.3f, 0.3f, 0f, 0f, 0.05f).Tone(494f, 2.4f, 0.3f, 0.52f, 0f, 0f, 0.05f).Tone(587f, 2.4f, 0.3f, 0.74f, 0f, 0f, 0.05f).Tone(784f, 2.6f, 0.3f, 0.96f, 0f, 0f, 0.05f).Done(0.8f);
                default: // Lost: down the stairs, and midnight strikes
                    float[] down = { 196f, 185f, 147f, 98f };
                    for (int i = 0; i < 4; i++) s.Tone(down[i], 1.9f, 0.3f, i * 0.35f, down[i] * 0.97f, -0.9f, 0.05f);
                    for (int i = 0; i < 3; i++) s.Tone(220f, 2.2f, 0.4f, 0.4f + i * 0.9f, 219f).Tone(607f, 1.2f, 0.12f, 0.4f + i * 0.9f);
                    return s.Done(0.85f);
            }
        }

        static float Saw(float p) => (p - (float)Math.Floor(p)) * 2f - 1f;
    }
}
