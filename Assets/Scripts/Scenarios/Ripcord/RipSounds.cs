using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Rip
{
    /// <summary>What the two places and the fight can sound like. The three of the music run side by side and are faded into each other.</summary>
    public enum RipNoise
    {
        Calm, Drums, Fury, // the music
        Desert, Embers, Hum, Grind, Gale, Whirl, // loops; the first two are the places, in the order of Place
        Move, Lock, Ready, Swing, Pull, Gold, Launch, Land, Hit1, Hit2, Hit3, Smash, Wall, Wake,
        CryPhoenix, CryWyvern, CryTortoise, CryStag, CryMammoth, CryOctopus, // in the order of Beast
        Gust, Dive, Shell, Wind, Quake, Drain, Reached, Saved, Out, Lava, Topple, Won, Lost,
        YellAttack, YellCounter, YellDefend, YellFlee, YellBeast, // in the order of Shout
        Slam, Clash, Slip, Brace,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them.</summary>
    public static class RipSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)RipNoise.Count];
        static readonly Queue<KeyValuePair<RipNoise, Samples>> made = new Queue<KeyValuePair<RipNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(RipNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)RipNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Ripcord sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)RipNoise.Count) return;
                Samples samples = null;
                try { samples = RipSynth.Make((RipNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<RipNoise, Samples>((RipNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<RipNoise, Samples> one;
            lock (made)
            {
                if (made.Count == 0) return;
                one = made.Dequeue();
            }
            left--;
            var s = one.Value;
            if (s == null) return;
            var clip = AudioClip.Create(one.Key.ToString(), s.data.Length / s.channels, s.channels, s.rate, false);
            clip.SetData(s.data, 0);
            clip.hideFlags = HideFlags.DontUnloadUnusedAsset; // outlives the scene it was made in
            clips[(int)one.Key] = clip;
        }
    }

    /// <summary>The sounds themselves, made from nothing but sines and noise.</summary>
    public static class RipSynth
    {
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Saw(float p) => HeistSynth.Saw(p);
        static float Hz(int note) => HeistSynth.Hz(note);
        static Samples One(float seconds, float loud, Func<float, float> at) => HeistSynth.One(seconds, loud, at);
        static Samples Round(float seconds, float loud, Func<float, float> at) => HeistSynth.Round(seconds, loud, at);

        /// <summary>Struck steel: a handful of partials that don't fit together.</summary>
        static float Steel(float t, float hz, float ring) =>
            Sin(hz * t) * Exp(-t * ring) + 0.7f * Sin(hz * 1.506f * t) * Exp(-t * ring * 1.3f) + 0.55f * Sin(hz * 2.32f * t) * Exp(-t * ring * 1.9f) + 0.4f * Sin(hz * 3.77f * t) * Exp(-t * ring * 2.8f) + 0.25f * Sin(hz * 5.43f * t) * Exp(-t * ring * 4f);

        /// <summary>A horn section: the notes of a chord, or of a fanfare one after the other.</summary>
        static float Brass(float t, float step, float hold, params int[] notes)
        {
            float v = 0;
            for (int i = 0; i < notes.Length; i++)
            {
                float k = t - i * step;
                if (k < 0) break;
                float hz = Hz(notes[i]), on = Clamp01(k * 30) * Exp(-Math.Max(0, k - hold) * 5);
                v += (Saw(hz * k) + Saw(hz * 1.005f * k) + 0.6f * Sin(hz * k)) * 0.35f * on;
            }
            return v;
        }

        /// <summary>A throat: a rough voice at `hz`, shaped by two formants.</summary>
        static float Throat(ref float phase, float hz, float rough, Hiss hiss, Filter low, Filter high)
        {
            phase += hz * (1f + rough * hiss.Next()) / Rate;
            float v = Saw(phase) + 0.5f * Saw(phase * 0.5f) + hiss.Next() * 0.35f;
            low.Run(v); high.Run(v);
            return Drive(low.Band * 1.6f + high.Band * 1.1f + low.Low * 0.3f);
        }

        /// <summary>
        /// Somebody young shouts: for each syllable when it starts, how long it is, and its vowel, a large letter for the loud one.
        /// Every one of them starts with a hard breath, and the last goes up before it breaks off.
        /// </summary>
        static Samples Yell(Hiss hiss, float seconds, params (float at, float length, char vowel)[] parts)
        {
            var f = new[] { new Filter(800, 5f), new Filter(1300, 6f), new Filter(2900, 6f), new Filter(4600, 1f) };
            float phase = 0, was = -1;
            return One(seconds, 0.95f, t =>
            {
                float v = 0, w = hiss.Next();
                for (int i = 0; i < parts.Length; i++)
                {
                    var (at, length, vowel) = parts[i];
                    float k = t - at;
                    if (k < -0.03f || k > length + 0.12f) continue;
                    if (was != i) { was = i; var (x, y, z) = char.ToLowerInvariant(vowel) switch { 'a' => (930f, 1500f, 3000f), 'e' => (680f, 2150f, 3100f), 'i' => (390f, 2650f, 3500f), _ => (560f, 1050f, 2900f) }; f[0].Tune(x, 5f); f[1].Tune(y, 7f); f[2].Tune(z, 7f); }
                    f[3].Run(w);
                    v += f[3].Band * Exp(-Math.Abs(k) * 70) * 1.1f;
                    if (k < 0) continue;
                    bool loud = char.IsUpper(vowel);
                    float hz = (loud ? 415 : 330) * (1f + 0.16f * Clamp01(k / length) - 0.30f * Clamp01((k - length * 0.8f) * 6)) * (1f + 0.012f * Sin(6.5f * t) + 0.02f * w);
                    phase += hz / Rate;
                    float throat = Saw(phase) + 0.25f * Saw(phase * 2) + w * 0.22f, on = Clamp01(k * 60) * Clamp01((length + 0.10f - k) * 12) * (loud ? 1f : 0.7f);
                    f[0].Run(throat); f[1].Run(throat); f[2].Run(throat);
                    v += Drive(f[0].Band * 1.5f + f[1].Band * 1.0f + f[2].Band * 0.6f + throat * 0.08f) * on;
                }
                return v;
            });
        }

        public static Samples Make(RipNoise noise)
        {
            var hiss = new Hiss(701 + (int)noise * 19);
            Filter a, b, c;
            float p = 0, q = 0;
            switch (noise)
            {
                case RipNoise.Calm: case RipNoise.Drums: case RipNoise.Fury: return new RipMusic(noise).Made;

                // ---- Loops
                case RipNoise.Desert: // wind between the walls, now and then a whistle in it
                    a = new Filter(420, 1.6f); b = new Filter(1300, 5f); c = new Filter(3200, 0.8f);
                    return Round(8f, 0.55f, t =>
                    {
                        float w = hiss.Next(), gust = 0.55f + 0.28f * Sin(t / 8f) + 0.17f * Sin(t * 0.375f + 0.2f);
                        a.Tune(300 + 340 * gust, 1.6f); b.Tune(900 + 700 * gust, 7f);
                        a.Run(w); b.Run(w); c.Run(w);
                        return (a.Band * 1.6f + b.Band * 0.30f * gust + c.Band * 0.12f) * gust;
                    });
                case RipNoise.Embers: // the lava rolls and bursts, a long way down
                    a = new Filter(95, 1.2f); b = new Filter(330, 1.2f); c = new Filter(2600, 1f);
                    return Round(8f, 0.6f, t =>
                    {
                        float w = hiss.Next(), roll = 0.7f + 0.2f * Sin(t * 0.25f) + 0.1f * Sin(t * 0.875f + 0.3f);
                        a.Run(w); b.Run(w); c.Run(hiss.Next() > 0.9985f ? 26f : 0f); // it crackles
                        float k = t * 1.375f % 1f, blub = Sin(62 * t + 26 * k * k) * Exp(-k * 9) * Clamp01(k * 40) * (0.5f + 0.5f * Sin(t * 0.625f));
                        return a.Low * 2.6f * roll + b.Band * 0.5f * roll + c.Band * 0.35f + blub * 0.45f;
                    });
                case RipNoise.Hum: // a blade on its tip; the pitch is turned with its speed
                    a = new Filter(1900, 2f); b = new Filter(420, 1.2f);
                    return Round(2f, 0.5f, t =>
                    {
                        float w = hiss.Next(), chop = 0.6f + 0.4f * Sin(18 * t);
                        a.Run(w); b.Run(w);
                        return Saw(90 * t) * 0.22f + Sin(180 * t) * 0.5f + Sin(361 * t) * 0.28f + Sin(722 * t) * 0.1f + (a.Band * 0.5f + b.Band * 0.5f) * chop;
                    });
                case RipNoise.Grind: // its rim on the floor
                    a = new Filter(3100, 4f); b = new Filter(1150, 2f);
                    return Round(1.2f, 0.6f, t => { float w = hiss.Next() * (0.6f + 0.4f * Sin(25 * t)); a.Run(w); b.Run(w); return Drive(a.Band * 1.8f + b.Band * 1.2f) + Sin(2470 * t + Sin(35 * t)) * 0.08f; });
                case RipNoise.Gale:
                    a = new Filter(500, 1.4f); b = new Filter(1500, 0.8f);
                    return Round(2f, 0.7f, t => { a.Tune(480 + 260 * Sin(1.5f * t), 1.5f); float w = hiss.Next(); a.Run(w); b.Run(w); return a.Band * 1.6f + b.Band * 0.5f; });
                case RipNoise.Whirl: // water going round
                    a = new Filter(420, 2.4f); b = new Filter(1800, 1.2f);
                    return Round(2f, 0.7f, t =>
                    {
                        a.Tune(380 + 200 * Sin(2f * t), 2.4f);
                        float w = hiss.Next();
                        a.Run(w); b.Run(w * (0.5f + 0.5f * Sin(9 * t)));
                        return a.Band * 1.5f + b.Band * 0.4f + Sin(65 * t) * 0.35f * (0.6f + 0.4f * Sin(4 * t));
                    });

                // ---- Choosing and pulling
                case RipNoise.Move: return One(0.09f, 0.55f, t => (Sin(1180 * t) + 0.5f * Sin(1770 * t)) * Exp(-t * 60));
                case RipNoise.Lock: // snaps into place
                    a = new Filter(2600, 2.5f);
                    return One(0.45f, 0.85f, t => { a.Run(hiss.Next()); float k = t - 0.055f; return a.Band * Exp(-t * 130) * 1.5f + (k > 0 ? Steel(k, 640, 16) * 0.55f + a.Band * Exp(-k * 90) * 2f + Sin(150 * k) * Exp(-k * 26) : 0); });
                case RipNoise.Ready: return One(0.9f, 0.7f, t => Brass(t, 0.09f, 0.18f, 62, 69, 74));
                case RipNoise.Swing: // the cord creaks as it is drawn tighter
                    a = new Filter(900, 7f);
                    return One(0.16f, 0.6f, t => { p += (120 + 240 * t) / Rate; a.Run(p % 1f < 0.12f ? 3f : 0f); return a.Band * Clamp01(t * 80) * Exp(-t * 12) + Sin(860 * t) * Exp(-t * 55) * 0.6f; });
                case RipNoise.Pull: // a toothed strip torn through a gear: faster and faster
                    a = new Filter(2300, 1.6f); b = new Filter(5200, 1.2f);
                    return One(0.62f, 0.95f, t =>
                    {
                        float on = t < 0.26f ? 1f : Exp(-(t - 0.26f) * 14);
                        p += (55 + 900 * Math.Min(t, 0.26f)) / Rate; // teeth
                        float tooth = Exp(-(p % 1f) * 7);
                        float w = hiss.Next();
                        a.Run(w * tooth); b.Run(w);
                        return Drive((a.Band * 3f + Saw(p * 2) * tooth * 0.6f) * on + b.Band * 0.8f * Clamp01(t * 5) * on + Sin((140 + 900 * t) * t) * 0.35f * Exp(-Math.Max(0, t - 0.2f) * 7));
                    });
                case RipNoise.Gold: return One(1.3f, 0.7f, t => Steel(t, 1318.5f, 4.5f) * 0.35f + Steel(Math.Max(0, t - 0.06f), 1975.5f, 4f) * (t > 0.06f ? 0.35f : 0) + (t > 0.12f ? Sin(2637 * (t - 0.12f)) * Exp(-(t - 0.12f) * 4) * 0.4f : 0));
                case RipNoise.Launch:
                    a = new Filter(900, 1f);
                    return One(0.85f, 0.9f, t => { a.Tune(500 + 2600 * Sin(Clamp01(t / 0.7f) * 0.5f), 1.2f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 12) * Clamp01((0.8f - t) * 3) * 1.4f + Sin((210 + 420 * t) * t) * 0.3f * Clamp01((0.6f - t) * 4); });
                case RipNoise.Land:
                    a = new Filter(1500, 1.6f); b = new Filter(170, 1.4f);
                    return One(0.6f, 0.95f, t => { float w = hiss.Next(); a.Run(w * Exp(-t * 90)); b.Run(w * Exp(-t * 40)); return Drive(a.Band * 2f + b.Band * 2.4f + Sin((96 - 50 * t) * t) * Exp(-t * 14) * 1.5f) + Steel(t, 890, 17) * 0.35f; });

                // ---- Blades
                case RipNoise.Hit1: case RipNoise.Hit2: case RipNoise.Hit3: // steel teeth on steel teeth
                    float hz = noise == RipNoise.Hit1 ? 1040 : noise == RipNoise.Hit2 ? 1230 : 1410;
                    a = new Filter(4300, 1.4f);
                    return One(0.5f, 0.9f, t =>
                    {
                        a.Run(hiss.Next());
                        float k = t % 0.028f, again = t < 0.085f ? Exp(-k * 160) : 0; // three teeth
                        return Drive(a.Band * (Exp(-t * 70) + again * 0.6f) * 2.2f + Steel(t, hz, 15) * 0.8f + Sin(210 * t) * Exp(-t * 34) * 0.9f);
                    });
                case RipNoise.Smash:
                    a = new Filter(2600, 0.9f); b = new Filter(140, 1f);
                    return One(1.2f, 1f, t =>
                    {
                        float w = hiss.Next();
                        a.Run(w); b.Run(w);
                        return Drive((Sin((88 - 34 * t) * t) * Exp(-t * 8) * 1.6f + b.Low * Exp(-t * 7) * 2.4f + a.Band * Exp(-t * 16) * 2.2f + w * Exp(-t * 110) * 1.2f) * 1.2f) + Steel(t, 760, 6) * 0.4f;
                    });
                case RipNoise.Wall:
                    a = new Filter(1900, 1.8f);
                    return One(0.4f, 0.75f, t => { a.Run(hiss.Next()); return Drive(a.Band * Exp(-t * 60) * 2f + Sin(170 * t) * Exp(-t * 28) * 1.2f) + Steel(t, 520, 20) * 0.35f; });
                case RipNoise.Wake: // the air is sucked in, and then it is there
                    a = new Filter(700, 1f); b = new Filter(110, 1f);
                    return One(2.3f, 1f, t =>
                    {
                        const float at = 0.42f;
                        float w = hiss.Next();
                        a.Tune(t < at ? 300 + 3600 * t : 300 + 2400 * Exp(-(t - at) * 4), 1.1f);
                        a.Run(w); b.Run(w);
                        p += (t < at ? 110 + 700 * t * t * 4 : 60) / Rate;
                        if (t < at) return (a.Band + Sin(p) * 0.6f) * t / at * (t / at);
                        float k = t - at;
                        return Drive(Sin((62 - 14 * k) * k) * Exp(-k * 3.4f) * 1.8f + b.Low * Exp(-k * 5) * 2f + a.Band * Exp(-k * 5) * 1.4f) + Brass(k, 0f, 0.55f, 38, 50, 57, 62, 65) * 0.42f;
                    });

                // ---- Voices
                case RipNoise.CryPhoenix: // a scream that falls, and rings
                    a = new Filter(2400, 3f); b = new Filter(3900, 3f);
                    return One(1.35f, 0.9f, t => { float f = 980 + 900 * Clamp01(t * 9) * Exp(-t * 1.7f) + 45 * Sin(27 * t); return (Throat(ref p, f, 0.05f, hiss, a, b) + Sin(p) * 0.7f) * Clamp01(t * 30) * Exp(-Math.Max(0, t - 0.45f) * 3.2f); });
                case RipNoise.CryWyvern: // lower, and torn
                    a = new Filter(1300, 2.2f); b = new Filter(2700, 2.4f);
                    return One(1.3f, 0.95f, t => { float f = 330 + 420 * Clamp01(t * 6) * Exp(-t * 2.2f) + 30 * Sin(34 * t); return Throat(ref p, f, 0.5f, hiss, a, b) * (0.75f + 0.25f * Sin(41 * t)) * Clamp01(t * 24) * Exp(-Math.Max(0, t - 0.5f) * 3.6f); });
                case RipNoise.CryTortoise: // stone moves over stone
                    a = new Filter(260, 1.8f); b = new Filter(620, 2f);
                    return One(1.5f, 0.95f, t => { float f = 62 + 16 * Sin(0.6f * t) + 5 * Sin(17 * t); return Throat(ref p, f, 0.9f, hiss, a, b) * Clamp01(t * 9) * Exp(-Math.Max(0, t - 0.7f) * 3f); });
                case RipNoise.CryStag: // a bugle in the mist
                    a = new Filter(1100, 2.4f); b = new Filter(2100, 2.4f);
                    return One(1.7f, 0.8f, t => { float f = 440 + 340 * Clamp01(t * 3.2f) + 12 * Sin(6 * t); return (Throat(ref p, f, 0.02f, hiss, a, b) * 0.4f + Sin(p) + 0.45f * Sin(p * 2)) * Clamp01(t * 10) * Exp(-Math.Max(0, t - 0.75f) * 3f); });
                case RipNoise.CryMammoth: // a trumpet, and the chest under it
                    a = new Filter(850, 2f); b = new Filter(1750, 2.4f);
                    return One(1.5f, 1f, t => { float f = 185 + 260 * Clamp01(t * 5) * Exp(-t * 1.1f) + 16 * Sin(29 * t); q += 0.33f * f / Rate; return (Throat(ref p, f, 0.25f, hiss, a, b) + Drive(Saw(q) * 1.5f) * 0.4f) * Clamp01(t * 18) * Exp(-Math.Max(0, t - 0.65f) * 3f); });
                case RipNoise.CryOctopus: // from under water
                    a = new Filter(420, 2.4f); b = new Filter(900, 3f);
                    return One(1.6f, 0.9f, t => { a.Tune(260 + 330 * Clamp01(0.5f + 0.5f * Sin(2.4f * t)), 3f); float f = 88 + 60 * Exp(-t * 2) + 14 * Sin(7 * t); return Throat(ref p, f, 0.35f, hiss, a, b) * Clamp01(t * 10) * Exp(-Math.Max(0, t - 0.8f) * 3f); });

                // ---- What they do
                case RipNoise.Gust: // two beats of a wing
                    a = new Filter(700, 1f);
                    return One(1f, 0.95f, t =>
                    {
                        float beat = Exp(-Math.Abs(t - 0.10f) * 16) + Exp(-Math.Abs(t - 0.38f) * 11) * 1.2f;
                        a.Tune(350 + 1500 * beat, 0.9f); a.Run(hiss.Next());
                        return Drive(a.Low * beat * 2.2f + Sin(58 * t) * beat * 0.7f);
                    });
                case RipNoise.Dive:
                    a = new Filter(1500, 1.6f);
                    return One(0.8f, 0.9f, t => { a.Tune(3800 * Exp(-t * 3.4f) + 300, 1.8f); a.Run(hiss.Next()); p += (1400 * Exp(-t * 3) + 120) / Rate; return a.Band * 1.5f * Clamp01(t * 14) * Clamp01((0.75f - t) * 4) + Saw(p) * 0.22f * Exp(-t * 3); });
                case RipNoise.Shell: // a heavy door of light
                    return One(1.1f, 0.85f, t => { p += (130 + 90 * Clamp01(t * 6)) / Rate; return Drive(Saw(p) * 0.4f + Sin(p) + Sin(p * 1.5f) * 0.6f) * Clamp01(t * 40) * Exp(-t * 3.4f) + Steel(t, 392, 5) * 0.4f; });
                case RipNoise.Wind: // spring, all at once
                    return One(1.5f, 0.75f, t =>
                    {
                        float v = 0;
                        int[] notes = { 74, 78, 81, 86, 90, 93 };
                        for (int i = 0; i < notes.Length; i++) { float k = t - i * 0.055f; if (k > 0) v += (Sin(Hz(notes[i]) * k) + 0.35f * Sin(Hz(notes[i]) * 2.01f * k)) * Exp(-k * 3.6f) * Clamp01(k * 200); }
                        return v * 0.4f + Sin((180 + 260 * t) * t) * Exp(-t * 4) * 0.5f;
                    });
                case RipNoise.Quake:
                    a = new Filter(120, 0.8f); b = new Filter(700, 1f);
                    return One(1.7f, 1f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive((Sin((70 - 22 * t) * t) * Exp(-t * 4) * 1.9f + a.Low * Exp(-t * 2.6f) * 3f * (0.7f + 0.3f * Sin(13 * t)) + b.Band * Exp(-t * 14) * 2f) * 1.4f); });
                case RipNoise.Drain:
                    a = new Filter(500, 2.4f);
                    return One(1.4f, 0.8f, t => { a.Tune(1300 * Exp(-t * 2) + 160, 2.6f); a.Run(hiss.Next()); p += (320 * Exp(-t * 2.2f) + 45) / Rate; return (a.Band * 1.3f + Sin(p + Sin(5 * t) * 0.8f) * 0.8f) * Clamp01(t * 12) * Clamp01((1.35f - t) * 3); });
                case RipNoise.Reached: // it has got to the other one
                    a = new Filter(1300, 1f);
                    return One(0.55f, 0.85f, t => { a.Run(hiss.Next()); return Drive(Sin((190 - 160 * t) * t) * Exp(-t * 13) * 1.5f + a.Band * Exp(-t * 22) * 1.8f); });
                case RipNoise.Saved: // it stretches, and throws it back
                    return One(1.1f, 0.9f, t => { p += (t < 0.2f ? 340 - 900 * t : 160 + 620 * Clamp01((t - 0.2f) * 3)) / Rate; return Drive(Sin(p) + 0.4f * Saw(p)) * Exp(-t * 3) + (t > 0.22f ? Steel(t - 0.22f, 1046, 6) * 0.4f : 0); });
                case RipNoise.Out: // off into the dark
                    a = new Filter(300, 0.9f);
                    return One(1.9f, 1f, t => { a.Run(hiss.Next()); float k = t - 0.75f; return Drive(Sin((120 - 40 * t) * t) * Exp(-t * 6) * 1.5f + a.Low * Exp(-t * 4) * 2f) + Steel(t, 610, 5) * 0.4f + (k > 0 ? Steel(k % 0.23f, 480 + 90 * (float)Math.Floor(k / 0.23f), 16) * Exp(-k * 2.4f) * 0.5f : 0); });
                case RipNoise.Topple: // round and round on its rim, quicker and quicker, still
                    a = new Filter(2100, 2f);
                    return One(1.9f, 0.9f, t => { p += (7 + 26 * t * t) / Rate; a.Run(hiss.Next()); float k = p % 1f; return ((a.Band * 1.6f + Steel(k * 0.06f, 700, 30)) * Exp(-k * 5) + Sin(150 * t) * Exp(-k * 7) * 0.4f) * Clamp01((1.75f - t) * 3) * (0.5f + 0.5f * Exp(-t)); });

                // ---- The end
                case RipNoise.Won:
                    return One(3.4f, 0.95f, t => Drive(Brass(t, 0.14f, 0.12f, 62, 66, 69) * 0.9f + (t > 0.42f ? Brass(t - 0.42f, 0f, 1.5f, 50, 62, 66, 69, 74) * 0.55f : 0)) + (t > 0.42f ? Sin((74 - 12 * (t - 0.42f)) * (t - 0.42f)) * Exp(-(t - 0.42f) * 3.4f) : 0));
                case RipNoise.Lost: return One(2.2f, 0.8f, t => Drive(Brass(t, 0.26f, 0.2f, 62, 61, 60) * 0.7f + (t > 0.78f ? Brass(t - 0.78f, 0f, 0.6f, 47, 59, 62, 65) * 0.5f : 0)));

                // ---- What the players do. The voice is that of nobody in particular: what is shouted stands there to be read.
                case RipNoise.YellAttack: return Yell(hiss, 0.62f, (0f, 0.10f, 'a'), (0.14f, 0.34f, 'A'));
                case RipNoise.YellCounter: return Yell(hiss, 0.95f, (0f, 0.13f, 'o'), (0.15f, 0.10f, 'e'), (0.29f, 0.12f, 'a'), (0.44f, 0.32f, 'A'));
                case RipNoise.YellDefend: return Yell(hiss, 0.68f, (0f, 0.11f, 'i'), (0.14f, 0.36f, 'E'));
                case RipNoise.YellFlee: return Yell(hiss, 0.62f, (0.04f, 0.44f, 'I'));
                case RipNoise.YellBeast: return Yell(hiss, 1.15f, (0f, 0.14f, 'o'), (0.17f, 0.75f, 'A'));
                case RipNoise.Slam: // the word comes down
                    a = new Filter(1700, 0.9f);
                    return One(1.1f, 1f, t =>
                    {
                        a.Run(hiss.Next());
                        float whoosh = t < 0.10f ? a.Band * t * 14 : 0, k = t - 0.10f;
                        return k < 0 ? whoosh : Drive(Sin((104 - 46 * k) * k) * Exp(-k * 7) * 2f + a.Band * Exp(-k * 26) * 1.8f) + Brass(k, 0f, 0.10f, 50, 62, 69) * 0.30f;
                    });
                case RipNoise.Clash: // neither gives way
                    a = new Filter(5200, 1f);
                    return One(1.5f, 1f, t => { a.Run(hiss.Next()); return Drive(a.Band * Exp(-t * 30) * 2f + Sin(120 * t) * Exp(-t * 18) * 1.4f) + (Steel(t, 1180, 4) + Steel(t, 1251, 3.6f)) * 0.42f; });
                case RipNoise.Slip: // missed
                    a = new Filter(1800, 2.4f);
                    return One(0.55f, 0.85f, t => { a.Tune(900 + 5200 * t, 2.4f); a.Run(hiss.Next()); return a.Band * 1.6f * Clamp01(t * 16) * Clamp01((0.5f - t) * 5); });
                case RipNoise.Brace: // it runs up against something that doesn't move
                    a = new Filter(420, 1.4f);
                    return One(0.8f, 0.95f, t => { a.Run(hiss.Next()); return Drive(Sin((132 - 40 * t) * t) * Exp(-t * 9) * 1.8f + a.Band * Exp(-t * 20) * 2f) + Steel(t, 330, 8) * 0.5f; });
                case RipNoise.Lava: // in it goes, and what's left hisses
                    a = new Filter(210, 1f); b = new Filter(4200, 0.8f);
                    return One(2.4f, 1f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(Sin((84 - 26 * t) * t) * Exp(-t * 5) * 1.6f + a.Low * Exp(-t * 3) * 2.6f) + b.Band * 0.8f * Clamp01(t * 5 - 0.6f) * Exp(-t * 1.9f) + (t < 0.4f ? Steel(t, 610, 9) * 0.4f : 0); });
            }
            return One(0.05f, 0.01f, t => 0);
        }
    }

    /// <summary>
    /// The music: sixteen bars in D minor at 144 beats a minute, in three layers that fit on top of each other. Calm is a bass line
    /// and a plucked figure for the cards; Drums are big ones, for the fight; Fury puts brass and a tune on it once a beast is awake.
    /// </summary>
    sealed class RipMusic
    {
        public const float BeatsPerSecond = 2.4f;
        const int Rate = 32000, Step = 3333, Bar = Step * 16, Bars = 16, Length = Bar * Bars;
        static readonly int[] Roots = { 50, 50, 46, 46, 43, 43, 45, 45, 50, 50, 46, 48, 43, 46, 45, 45 };
        static readonly int[] Thirds = { 3, 3, 4, 4, 3, 3, 4, 4, 3, 3, 4, 4, 3, 4, 4, 4 }; // minor or major
        /// <summary>The tune: for each pair of bars, which sixteenth and which note.</summary>
        static readonly int[][] Lead =
        {
            new[] { 0, 74, 6, 77, 8, 81, 14, 79, 16, 77, 22, 76, 24, 74, 28, 76 },
            new[] { 0, 77, 6, 74, 8, 70, 14, 72, 16, 74, 28, 72 },
            new[] { 0, 70, 6, 74, 8, 79, 14, 77, 16, 76, 22, 74, 24, 70, 28, 74 },
            new[] { 0, 73, 6, 76, 8, 81, 16, 79, 20, 76, 24, 73, 28, 69 },
            new[] { 0, 86, 6, 84, 8, 81, 14, 79, 16, 81, 22, 77, 24, 74, 28, 77 },
            new[] { 0, 82, 6, 81, 8, 77, 14, 74, 16, 79, 22, 76, 24, 72, 28, 76 },
            new[] { 0, 74, 4, 79, 8, 82, 12, 81, 16, 82, 20, 77, 24, 74, 28, 77 },
            new[] { 0, 81, 8, 76, 12, 79, 16, 73, 20, 76, 24, 81, 28, 85 },
        };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(977);
        public readonly Samples Made;

        public RipMusic(RipNoise layer)
        {
            for (int bar = 0; bar < Bars; bar++)
            {
                if (layer == RipNoise.Calm) Calm(bar * Bar, bar, Roots[bar], Thirds[bar]);
                else if (layer == RipNoise.Drums) Drums(bar * Bar, bar, Roots[bar]);
                else Fury(bar * Bar, bar, Roots[bar], Thirds[bar]);
            }
            Echo();
            float peak = 1e-4f;
            for (int i = 0; i < mix.Length; i++) { mix[i] = Synth.Drive(mix[i]); peak = Math.Max(peak, Math.Abs(mix[i])); }
            for (int i = 0; i < mix.Length; i++) mix[i] *= 0.85f / peak;
            Made = new Samples(mix, 2, Rate);
        }

        static float Exp(float v) => (float)Math.Exp(v);

        void Put(int at, float v, float pan, float wet)
        {
            int i = at % Length * 2;
            float l = v * (1 - pan), r = v * pan;
            mix[i] += l; mix[i + 1] += r;
            room[i] += l * wet; room[i + 1] += r * wet;
        }

        /// <summary>Dotted eighths, from ear to ear.</summary>
        void Echo()
        {
            const int back = Step * 3 * 2;
            for (int turn = 0; turn < 2; turn++) // twice round, so that the end is heard in the start
                for (int i = 0; i < room.Length; i++)
                {
                    float v = room[(i - back + room.Length) % room.Length ^ 1] * 0.36f;
                    if (turn == 1) mix[i] += v;
                    else room[i] += v;
                }
        }

        void Saws(int at, int length, int note, float loud, float bright, float decay, float pan, float wet, float soft = 60f)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(bright, 1.1f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate;
                if (i % 32 == 0) f.Tune(bright * (0.25f + 0.75f * Exp(-t * decay * 1.6f)), 1.2f, Rate);
                f.Run(HeistSynth.Saw(hz * t) + HeistSynth.Saw(hz * 1.006f * t + 0.4f) + HeistSynth.Saw(hz * 0.994f * t + 0.7f));
                Put(at + i, f.Low * 0.33f * loud * Exp(-t * decay) * Math.Min(1, i / soft) * Math.Min(1, (length - i) / 400f), pan, wet);
            }
        }

        /// <summary>A string plucked with a nail.</summary>
        void Pluck(int at, int note, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note);
            for (int i = 0; i < Rate * 2 / 5; i++)
            {
                float t = (float)i / Rate;
                float v = Synth.Sin(hz * t) + 0.6f * Synth.Sin(hz * 2.002f * t) * Exp(-t * 9) + 0.5f * Synth.Sin(hz * 3.006f * t) * Exp(-t * 16) + 0.35f * Synth.Sin(hz * 5.02f * t) * Exp(-t * 30);
                Put(at + i, v * loud * Exp(-t * 8) * Math.Min(1, i / 25f), pan, 0.6f);
            }
        }

        void Bass(int at, int note, float loud, int length)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(500, 1.2f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate;
                if (i % 32 == 0) f.Tune(160 + 1000 * Exp(-t * 16), 1.3f, Rate);
                f.Run(HeistSynth.Saw(hz * t) + HeistSynth.Saw(hz * 1.004f * t) * 0.5f);
                Put(at + i, (f.Low * 0.7f + Synth.Sin(hz * t) * 0.7f) * loud * Exp(-t * 4) * Math.Min(1, i / 40f) * Math.Min(1, (length - i) / 300f), 0.5f, 0f);
            }
        }

        /// <summary>A drum as big as a barrel, struck with a club.</summary>
        void Taiko(int at, float hz, float loud, float pan)
        {
            var f = new Filter(700, 1f, Rate);
            for (int i = 0; i < Rate * 3 / 5; i++)
            {
                float t = (float)i / Rate;
                f.Run(noise.Next());
                Put(at + i, Synth.Drive((Synth.Sin(hz * t + 1.1f * (1 - Exp(-t * 38))) * Exp(-t * 7.5f) * 1.5f + f.Band * Exp(-t * 55) * 1.3f) * 1.2f) * loud, pan, 0.12f);
            }
        }

        void Snare(int at, float loud, float decay)
        {
            var f = new Filter(1900, 0.8f, Rate);
            for (int i = 0; i < Rate / 4; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, ((f.Band + f.High * 0.5f) * Exp(-t * decay) + Synth.Sin(205 * t) * Exp(-t * 32) * 0.6f) * loud, 0.5f, 0.2f); }
        }

        void Tick(int at, float loud, float decay, float pan)
        {
            var f = new Filter(7600, 0.8f, Rate);
            for (int i = 0; i < Rate / 7; i++) { f.Run(noise.Next()); Put(at + i, f.High * loud * Exp(-(float)i / Rate * decay), pan, 0.05f); }
        }

        void Calm(int at, int bar, int root, int third)
        {
            int[] beats = { 0, 6, 10, 12 };
            foreach (int s in beats) Bass(at + s * Step, root - 12 + (s == 10 ? 12 : 0), s == 0 ? 0.62f : 0.45f, Step * 3);
            int[] run = { 0, 7, 12, 12 + third, 7, 12, 19, 12 };
            for (int s = 0; s < 16; s += 2) Pluck(at + s * Step, root + 12 + run[(s / 2 + bar % 2 * 3) % 8], s % 8 == 0 ? 0.30f : 0.21f, s % 4 == 0 ? 0.3f : 0.7f);
            foreach (int n in new[] { 0, third, 7 }) Saws(at, Bar, root + 12 + n, 0.11f, 800, 0.4f, 0.5f, 0.3f, 3000f);
            for (int s = 2; s < 16; s += 4) Tick(at + s * Step, 0.08f, 55, 0.62f);
        }

        void Drums(int at, int bar, int root)
        {
            int[][] deep = { new[] { 0, 3, 8, 11 }, new[] { 0, 3, 6, 8, 12, 14 } };
            foreach (int s in deep[bar % 2]) Taiko(at + s * Step, 58, s == 0 ? 1f : 0.72f, 0.5f);
            foreach (int s in new[] { 5, 10, 13 }) Taiko(at + s * Step, 96, 0.42f, s == 10 ? 0.72f : 0.28f);
            Snare(at + 4 * Step, 0.55f, 19); Snare(at + 12 * Step, 0.6f, 17);
            for (int s = 0; s < 16; s++) Tick(at + s * Step, s % 4 == 2 ? 0.22f : 0.09f, s % 4 == 2 ? 26 : 75, 0.56f);
            if (bar % 4 == 3) for (int s = 12; s < 16; s++) { Snare(at + s * Step, 0.24f + 0.08f * (s - 12), 28); Taiko(at + s * Step, 120 - 14 * (s - 12), 0.5f, 0.25f + 0.17f * (s - 12)); }
            for (int s = 0; s < 16; s += 2) Bass(at + s * Step, root - 12 + (s % 8 == 6 ? 12 : 0), 0.30f, Step * 2);
        }

        void Fury(int at, int bar, int root, int third)
        {
            // Short chords that push from behind, and a tune over them.
            foreach (int s in new[] { 0, 3, 6, 10, 13 }) foreach (int n in new[] { 0, 7, 12, 12 + third }) Saws(at + s * Step, Step * 2, root + n, 0.20f, 2300, 7f, 0.35f + 0.1f * (n % 4), 0.2f);
            if (bar % 2 != 0) return;
            var tune = Lead[bar / 2];
            for (int i = 0; i < tune.Length; i += 2)
            {
                int until = i + 2 < tune.Length ? tune[i + 2] : 32;
                Saws(at + tune[i] * Step, Math.Min(8, until - tune[i]) * Step, tune[i + 1], 0.46f, 3600, 2.2f, 0.45f, 0.5f);
                Saws(at + tune[i] * Step, Math.Min(8, until - tune[i]) * Step, tune[i + 1] - 12, 0.20f, 2200, 2.2f, 0.6f, 0.3f);
            }
        }
    }
}
