using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using UnityEngine;

namespace Picnic
{
    public enum Snd { Build, Gone, Up, Ketchup, Salt, Soda, Swatter, Squash, Grab, Taken, Won, Back, Slap, Pay, Send, No, Knock, Over, Birds, Count }

    /// <summary>Works all sounds out in the background the first time the game is played, and keeps them.</summary>
    public static class PicnicSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)Snd.Count];
        static readonly Queue<KeyValuePair<int, Samples>> made = new Queue<KeyValuePair<int, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(Snd which) => clips[(int)which];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = clips.Length;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            new Thread(Work) { IsBackground = true, Name = "No Picnic sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= clips.Length) return;
                Samples samples = null;
                try { samples = PicnicSynth.Make((Snd)n); }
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
            var clip = AudioClip.Create("Picnic " + (Snd)one.Key, s.data.Length / s.channels, s.channels, s.rate, false);
            clip.SetData(s.data, 0);
            clip.hideFlags = HideFlags.DontUnloadUnusedAsset; // outlives the scene it was made in
            clips[one.Key] = clip;
        }
    }

    /// <summary>The sounds themselves: a few tones and puffs of air each.</summary>
    public static class PicnicSynth
    {
        const int Rate = Synth.Rate;

        sealed class Sheet
        {
            readonly float[] o;
            int puffs;
            public Sheet(float seconds) { o = new float[(int)(seconds * Rate)]; }

            /// <summary>wave: 0 a sine, 1 a triangle, 2 a square.</summary>
            public Sheet Tone(float hz, float to, float at, float lasts, float loud, int wave = 0)
            {
                double phase = 0;
                int first = (int)(at * Rate), n = Math.Min((int)(lasts * Rate), o.Length - first);
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / Rate, p = (float)(phase % 1.0);
                    phase += hz * Math.Pow(to / hz, t / lasts) / Rate;
                    float s = wave == 0 ? Synth.Sin(p) : wave == 1 ? 1f - 4f * Math.Abs((p + 0.25f) % 1f - 0.5f) : (float)Math.Tanh(Synth.Sin(p) * 6f);
                    o[first + i] += s * loud * (t < 0.006f ? t / 0.006f : (float)Math.Pow(0.0008f / loud, (t - 0.006f) / (lasts - 0.006f)));
                }
                return this;
            }

            public Sheet Hiss(float hz, float q, float at, float lasts, float loud)
            {
                var f = new Filter(hz, q); var hiss = new Hiss(911 + 37 * ++puffs + (int)hz);
                int first = (int)(at * Rate), n = Math.Min((int)(lasts * Rate), o.Length - first);
                for (int i = 0; i < n; i++) { float k = 1f - (float)i / n; f.Run(hiss.Next() * k * k); o[first + i] += f.Band / q * loud; }
                return this;
            }

            public Samples Done()
            {
                int fade = Math.Min(o.Length, Rate / 100);
                for (int i = 0; i < o.Length; i++) o[i] = (float)Math.Tanh(o[i]) * Math.Min(1f, (o.Length - i) / (float)fade);
                return new Samples(o);
            }
        }

        static Samples Tune(float each, float lasts, float loud, float bend, params float[] hz)
        {
            var s = new Sheet((hz.Length - 1) * each + lasts + 0.02f);
            for (int i = 0; i < hz.Length; i++) s.Tone(hz[i], hz[i] * bend, i * each, lasts, loud, 1);
            return s.Done();
        }

        public static Samples Make(Snd which)
        {
            switch (which)
            {
                case Snd.Build: return new Sheet(0.16f).Hiss(700f, 0.8f, 0f, 0.12f, 0.7f).Tone(190f, 120f, 0f, 0.12f, 0.5f).Done();
                case Snd.Gone: return new Sheet(0.2f).Tone(300f, 120f, 0f, 0.16f, 0.4f).Done();
                case Snd.Up: return Tune(0.06f, 0.2f, 0.25f, 1f, 523f, 659f, 784f);
                case Snd.Ketchup: return new Sheet(0.1f).Hiss(900f, 2.5f, 0f, 0.07f, 0.28f).Done();
                case Snd.Salt: return new Sheet(0.08f).Hiss(5200f, 1.5f, 0f, 0.06f, 0.1f).Done();
                case Snd.Soda: return new Sheet(0.4f).Hiss(1900f, 0.6f, 0f, 0.34f, 0.5f).Tone(140f, 60f, 0f, 0.16f, 0.4f).Done();
                case Snd.Swatter: return new Sheet(0.2f).Hiss(1300f, 0.7f, 0.08f, 0.07f, 0.9f).Tone(160f, 70f, 0.08f, 0.08f, 0.5f).Done();
                case Snd.Squash: return new Sheet(0.12f).Tone(420f, 130f, 0f, 0.09f, 0.22f).Hiss(2600f, 1f, 0f, 0.06f, 0.16f).Done();
                case Snd.Grab: return new Sheet(0.22f).Tone(600f, 900f, 0f, 0.08f, 0.3f, 1).Tone(900f, 600f, 0.09f, 0.1f, 0.3f, 1).Done();
                case Snd.Taken: return Tune(0.11f, 0.22f, 0.3f, 0.97f, 494f, 440f, 370f, 294f);
                case Snd.Won: return Tune(0.08f, 0.22f, 0.3f, 1f, 523f, 659f, 784f, 1047f);
                case Snd.Back: return new Sheet(0.15f).Tone(440f, 880f, 0f, 0.12f, 0.3f, 1).Done();
                case Snd.Slap: return new Sheet(0.22f).Hiss(900f, 0.6f, 0.07f, 0.1f, 1f).Tone(130f, 50f, 0.07f, 0.12f, 0.7f).Done();
                case Snd.Pay: return new Sheet(0.22f).Tone(1320f, 1320f, 0f, 0.07f, 0.12f, 1).Tone(1760f, 1760f, 0.06f, 0.12f, 0.12f, 1).Done();
                case Snd.Send: return new Sheet(0.2f).Tone(240f, 420f, 0f, 0.16f, 0.3f, 1).Done();
                case Snd.No: return new Sheet(0.17f).Tone(170f, 140f, 0f, 0.14f, 0.2f, 2).Done();
                case Snd.Knock: return new Sheet(0.3f).Tone(200f, 60f, 0f, 0.25f, 0.6f).Hiss(500f, 0.8f, 0f, 0.2f, 0.6f).Done();
                case Snd.Over: return Tune(0.13f, 0.5f, 0.3f, 1f, 392f, 523f, 659f, 784f, 1047f);
                default: // a summer's day: a few birds far off, each with its own little call
                    var s = new Sheet(12f);
                    var luck = new Hiss(7);
                    for (int b = 0; b < 9; b++)
                    {
                        float at = 0.4f + b * 1.25f + luck.Range(0f, 0.5f), hz = luck.Range(2300f, 3900f), to = hz * luck.Range(0.72f, 1.3f);
                        int calls = 2 + (int)luck.Range(0f, 3.99f);
                        for (int i = 0; i < calls; i++) s.Tone(hz, to, at + i * 0.11f, 0.08f, luck.Range(0.03f, 0.1f));
                    }
                    return s.Done();
            }
        }
    }
}
