using System;
using System.Collections.Generic;
using System.Threading;
using Quiet.Sim;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Quiet
{
    /// <summary>What there is besides the sounds that are in the game itself (see Snd in Sim/Match.cs): a typewriter, a heart, her when she has heard you, midnight, and the quiet.</summary>
    public enum QuietNoise { Type = Sounds.Count, Heart, Sting, Dong, Room, Count }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class QuietSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)QuietNoise.Count];
        static readonly Queue<KeyValuePair<int, Samples>> made = new Queue<KeyValuePair<int, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet. which: a Snd or a QuietNoise.</summary>
        public static AudioClip Get(int which) => clips[which];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = clips.Length;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Quiet Please sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= clips.Length) return;
                Samples samples = null;
                try { samples = QuietSynth.Make(n); }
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
            var clip = AudioClip.Create("Quiet " + one.Key, s.data.Length / s.channels, s.channels, s.rate, false);
            clip.SetData(s.data, 0);
            clip.hideFlags = HideFlags.DontUnloadUnusedAsset; // outlives the scene it was made in
            clips[one.Key] = clip;
        }
    }

    /// <summary>The sounds themselves, made from nothing but tones and noise. All but the nearest of them ring on in the hall.</summary>
    public static class QuietSynth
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

            /// <summary>up: how long it takes to get loud. square: how much of a square wave there is in it.</summary>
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
                    o[first + i] += s * loud * Falls(t, lasts, up);
                }
                return this;
            }

            public Sheet Puff(float hz, float q, float lasts, float loud, float at = 0f, float up = 0.004f)
            {
                var f = new Filter(hz, q); var hiss = new Hiss(911 + 37 * ++puffs + (int)hz);
                int first = (int)(at * Rate), n = Math.Min((int)(lasts * Rate), o.Length - first);
                for (int i = 0; i < n; i++) { f.Run(hiss.Next()); o[first + i] += f.Band * loud * Falls((float)i / Rate, lasts, up); }
                return this;
            }

            /// <summary>Loud at once, and then less and less until it's gone.</summary>
            static float Falls(float t, float lasts, float up) => t < up ? t / up : (float)Math.Exp(-7f * (t - up) / Math.Max(0.001f, lasts - up));

            /// <param name="room">How much of the hall is heard with it.</param>
            public Samples Done(float loud, float room = 0.28f)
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
                float peak = 1e-4f;
                foreach (float v in o) peak = Math.Max(peak, Math.Abs(v));
                int fade = Math.Min(o.Length, Rate / 30);
                for (int i = 0; i < o.Length; i++) o[i] *= loud / peak * Math.Min(1f, (o.Length - i) / (float)fade);
                return new Samples(o);
            }
        }

        /// <param name="which">A Snd or a QuietNoise.</param>
        public static Samples Make(int which)
        {
            var s = new Sheet(which == (int)QuietNoise.Dong ? 4.5f : which == (int)Snd.Ding || which == (int)Snd.Shh || which == (int)QuietNoise.Sting ? 2.2f : 1.2f, 31 + which * 17);
            switch (which)
            {
                case (int)Snd.Tap: return s.Puff(420f, 1.4f, 0.07f, 1.5f).Tone(120f, 0.06f, 0.35f).Done(0.5f);
                case (int)Snd.Stomp: return s.Puff(300f, 1f, 0.13f, 2f).Tone(86f, 0.14f, 0.9f, 0f, 50f).Done(0.9f);
                case (int)Snd.Creak:
                    for (int i = 0; i < 11; i++) s.Tone(190f + i * 15f + s.Luck(40f), 0.055f, 0.22f, i * 0.042f + s.Luck(0.01f), 0f, 0.9f);
                    return s.Done(0.7f);
                case (int)Snd.Breath: return s.Puff(1100f, 0.7f, 0.55f, 0.16f, 0f, 0.18f).Puff(750f, 0.7f, 0.5f, 0.12f, 0.62f, 0.15f).Done(0.3f, 0.1f);
                case (int)Snd.Pant: return s.Puff(1300f, 0.8f, 0.3f, 0.2f, 0f, 0.09f).Puff(850f, 0.8f, 0.32f, 0.18f, 0.34f, 0.08f).Done(0.4f, 0.1f);
                case (int)Snd.Gasp: return s.Puff(1500f, 0.8f, 0.5f, 0.9f, 0f, 0.28f).Puff(800f, 0.8f, 0.6f, 0.6f, 0.55f, 0.1f).Done(0.85f);
                case (int)Snd.Slip: return s.Puff(1900f, 0.7f, 0.3f, 0.5f, 0f, 0.12f).Tone(170f, 0.09f, 0.3f, 0.24f).Done(0.6f);
                case (int)Snd.Stamp: return s.Tone(96f, 0.16f, 1.1f, 0f, 48f).Puff(700f, 1f, 0.07f, 1f).Puff(1800f, 1.5f, 0.05f, 0.4f, 0.13f).Done(0.95f);
                case (int)Snd.Ding: return s.Tone(2093f, 1.3f, 0.3f).Tone(4200f, 1f, 0.16f).Tone(5610f, 0.7f, 0.1f).Tone(7900f, 0.4f, 0.05f).Done(0.8f);
                case (int)Snd.Ring:
                    for (int i = 0; i < 4; i++) s.Tone(2450f, 0.09f, 0.22f, i * 0.075f, 0f, 0.6f).Tone(3120f, 0.09f, 0.14f, i * 0.075f + 0.03f, 0f, 0.6f);
                    return s.Done(0.8f);
                case (int)Snd.Clack: return s.Puff(2600f, 2f, 0.05f, 1.2f).Puff(900f, 3f, 0.09f, 1f, 0.045f).Tone(310f, 0.07f, 0.5f, 0f, 0f, 0.5f).Done(0.9f);
                case (int)Snd.Fft: return s.Puff(3000f, 0.8f, 0.24f, 0.5f, 0f, 0.03f).Done(0.5f);
                case (int)Snd.Wind: // the alarm clock, before it goes off
                case (int)Snd.Tick: return s.Tone(1250f, 0.03f, 0.25f, 0f, 0f, 0.6f).Puff(2600f, 3f, 0.02f, 0.3f).Done(0.45f);
                case (int)Snd.Tock: return s.Tone(900f, 0.035f, 0.25f, 0f, 0f, 0.6f).Puff(1900f, 3f, 0.02f, 0.3f).Done(0.45f);
                case (int)Snd.Here: // three syllables of nothing
                    for (int i = 0; i < 3; i++) s.Puff(2400f + i * 900f, 3f, 0.13f, 0.5f, i * 0.11f, 0.04f);
                    return s.Done(0.5f, 0.5f);
                case (int)Snd.Jingle:
                    for (int i = 0; i < 5; i++) s.Tone(3600f + s.Luck(2600f), 0.16f, 0.07f, i * 0.055f + s.Luck(0.03f));
                    return s.Puff(260f, 0.8f, 0.5f, 0.35f, 0f, 0.2f).Done(0.5f);
                case (int)Snd.Hmm: return s.Tone(176f, 0.75f, 0.5f, 0f, 150f, 0.12f, 0.09f).Tone(352f, 0.7f, 0.12f, 0f, 300f, 0f, 0.09f).Done(0.5f);
                case (int)Snd.Shh: return s.Puff(5200f, 0.6f, 1.7f, 1.5f, 0f, 0.12f).Puff(3100f, 0.8f, 1.6f, 0.9f, 0f, 0.1f).Done(1f);
                case (int)QuietNoise.Type: return s.Puff(2800f, 3f, 0.03f, 0.9f).Tone(480f, 0.02f, 0.1f, 0f, 0f, 0.6f).Done(0.5f, 0.1f);
                case (int)QuietNoise.Heart: return s.Tone(62f, 0.18f, 1f, 0f, 42f, 0f, 0.01f).Tone(56f, 0.2f, 0.7f, 0.21f, 38f, 0f, 0.01f).Done(0.95f, 0f);
                case (int)QuietNoise.Sting:
                    foreach (float hz in new[] { 233f, 247f, 349f, 370f }) s.Tone(hz, 1.7f, 0.14f, 0f, hz * 1.06f, 0.7f, 0.012f);
                    return s.Done(0.75f);
                case (int)QuietNoise.Dong: return s.Tone(98f, 4.2f, 0.9f).Tone(196f, 3.4f, 0.5f).Tone(233f, 2.6f, 0.3f).Tone(294f, 2.2f, 0.22f).Tone(587f, 1f, 0.1f).Puff(900f, 1.5f, 0.05f, 0.5f).Done(0.95f);
                default: // an old building at night
                    var hiss = new Hiss(5); var low = new Filter(140f, 0.8f); var high = new Filter(900f, 0.5f);
                    return HeistSynth.Round(7f, 0.5f, t => { float n = hiss.Next(); low.Tune(140f + 40f * Synth.Sin(t / 7f), 0.8f); low.Run(n); high.Run(n); return low.Low + 0.05f * high.Band + 0.10f * Synth.Sin(55f * t) * (0.6f + 0.4f * Synth.Sin(t * 2f / 7f)); });
            }
        }
    }
}
