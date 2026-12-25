using System;
using System.Collections.Generic;
using System.Threading;
using Flesh.Sim;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Flesh
{
    public enum FleshNoise { Air, Grind, Clang1, Clang2, Clang3, Board1, Board2, Tap, Cut1, Cut2, Stab1, Stab2, Snap, Fall, Drop, Heart, Clack, Count }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class FleshSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)FleshNoise.Count];
        static readonly Queue<KeyValuePair<FleshNoise, Samples>> made = new Queue<KeyValuePair<FleshNoise, Samples>>();
        static int left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(FleshNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)FleshNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            new Thread(Work) { IsBackground = true, Name = "Flesh Wound sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            for (int n = 0; n < (int)FleshNoise.Count; n++)
            {
                Samples samples = null;
                try { samples = FleshSynth.Make((FleshNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<FleshNoise, Samples>((FleshNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<FleshNoise, Samples> one;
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
    public static class FleshSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        // A bar that's free at both ends, which is what a blade is, rings at these.
        static readonly float[] Bar = { 1f, 2.756f, 5.404f, 8.933f, 13.34f }, Loud = { 0.55f, 1f, 0.8f, 0.5f, 0.3f };

        /// <summary>A blade that's been struck. Two notes almost the same for each, so that it shimmers.</summary>
        static float Ring(float t, float hz, float decay)
        {
            float v = 0;
            for (int i = 0; i < Bar.Length; i++) v += (Sin(hz * Bar[i] * t) + 0.6f * Sin(hz * Bar[i] * 1.006f * t + 0.3f)) * Loud[i] * Exp(-t * decay * (1 + i * 0.55f));
            return v * 0.4f;
        }

        public static Samples Make(FleshNoise noise)
        {
            var hiss = new Hiss(211 + (int)noise * 29);
            Filter a, b, c;
            int n = (int)noise;
            switch (noise)
            {
                case FleshNoise.Air: // a thin edge going through it
                    a = new Filter(620, 2.6f); b = new Filter(1500, 1.4f);
                    return HeistSynth.Round(1.6f, 0.7f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Band * (1f + 0.2f * Sin(6 * t)) + b.Band * 0.3f; });
                case FleshNoise.Grind: // steel worked about in a bone
                    a = new Filter(420, 3); b = new Filter(1250, 6); c = new Filter(2600, 5);
                    return HeistSynth.Round(1f, 0.8f, t =>
                    {
                        float w = hiss.Next(), k = t % 0.125f, grip = 0.3f + Exp(-k * 40) * 1.5f;
                        a.Run(w * grip); b.Run(w * grip * (0.6f + 0.4f * Sin(3 * t))); c.Run(w * Exp(-k * 90));
                        return Drive(a.Band * 2.2f + b.Band * 1.5f + c.Band * 0.9f);
                    });

                case FleshNoise.Clang1: case FleshNoise.Clang2: case FleshNoise.Clang3:
                    float hz = 498 + 67 * (n - (int)FleshNoise.Clang1);
                    a = new Filter(5200, 2); b = new Filter(2400, 1.4f);
                    return HeistSynth.One(1.5f, 0.95f, t =>
                    {
                        float w = hiss.Next(), slide = Clamp01((t - 0.03f) * 40) * Exp(-Math.Max(0, t - 0.03f) * 15);
                        a.Run(w); b.Run(w);
                        return Ring(t, hz, 4.2f) + Ring(t, hz * 1.19f, 5.5f) * 0.6f + a.Band * (Exp(-t * 95) * 1.6f + slide * 0.35f) + b.Band * Exp(-t * 130) * 1.2f;
                    });
                case FleshNoise.Board1: case FleshNoise.Board2: // planks on an arm, with iron in the middle
                    a = new Filter(noise == FleshNoise.Board1 ? 410 : 520, 2.4f); b = new Filter(1900, 1.2f);
                    return HeistSynth.One(0.7f, 0.95f, t =>
                    {
                        float w = hiss.Next();
                        a.Run(w); b.Run(w);
                        return Drive(Sin(118 * t - 70 * t * t) * Exp(-t * 21) * 1.5f + a.Band * Exp(-t * 32) * 2.1f + Sin(733 * t) * Exp(-t * 60) * 0.7f + b.Band * Exp(-t * 90)) + Ring(t, 371, 11) * 0.16f;
                    });
                case FleshNoise.Tap: // the flat, or no speed behind it
                    a = new Filter(780, 1.2f);
                    return HeistSynth.One(0.22f, 0.7f, t => { a.Run(hiss.Next()); return Sin(168 * t) * Exp(-t * 48) + a.Band * Exp(-t * 55) * 1.3f; });

                case FleshNoise.Cut1: case FleshNoise.Cut2: // cloth, then what's under it
                    a = new Filter(3000, 1.3f); b = new Filter(560, 2);
                    float high = noise == FleshNoise.Cut1 ? 3400 : 2700;
                    return HeistSynth.One(0.45f, 0.95f, t =>
                    {
                        float w = hiss.Next(), wet = Clamp01((t - 0.02f) * 70) * Exp(-Math.Max(0, t - 0.02f) * 15);
                        a.Tune(high - 2100 * Clamp01(t * 5), 1.5f);
                        a.Run(w); b.Run(w * (0.55f + 0.45f * Sin(53 * t + 2.5f * Sin(17 * t))));
                        return Drive(a.Band * Exp(-t * 17) * 1.5f + b.Band * wet * 2f + Sin(98 * t) * Exp(-t * 30) * 0.8f);
                    });
                case FleshNoise.Stab1: case FleshNoise.Stab2: // a thump, and in
                    a = new Filter(1200, 2); b = new Filter(380, 1.5f);
                    float low = noise == FleshNoise.Stab1 ? 84 : 71;
                    return HeistSynth.One(0.5f, 0.95f, t =>
                    {
                        float w = hiss.Next(), wet = Clamp01((t - 0.04f) * 45) * Exp(-Math.Max(0, t - 0.04f) * 13);
                        a.Tune(1500 - 1100 * Clamp01(t * 3.2f), 2.6f);
                        a.Run(w * (0.6f + 0.4f * Sin(61 * t + 3 * Sin(23 * t)))); b.Run(w);
                        return Drive(Sin(low * t) * Exp(-t * 22) * 1.5f + b.Band * Exp(-t * 24) * 1.6f + a.Band * wet * 1.7f);
                    });
                case FleshNoise.Snap: // a joint going the way it doesn't
                    a = new Filter(1800, 2.4f); b = new Filter(280, 1.2f);
                    return HeistSynth.One(0.9f, 1f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        a.Run(w); b.Run(w);
                        foreach (float at in new[] { 0f, 0.022f, 0.037f, 0.071f }) if (t > at) v += a.Band * Exp(-(t - at) * 130) * 2.4f;
                        return Drive(v + b.Band * Exp(-t * 18) * 1.8f + Sin(63 * t) * Exp(-t * 9) * 1.1f);
                    });

                case FleshNoise.Fall: // knees, then everything else, on old boards
                    a = new Filter(230, 1.1f); b = new Filter(900, 1.2f);
                    return HeistSynth.One(1.3f, 1f, t =>
                    {
                        float w = hiss.Next(), k = Math.Max(0, t - 0.34f);
                        a.Run(w); b.Run(w);
                        float knees = Drive(Sin(94 * t) * Exp(-t * 21) + a.Band * Exp(-t * 22) * 1.3f) * 0.55f;
                        return knees + (t > 0.34f ? Drive(Sin(61 * k) * Exp(-k * 11) * 1.6f + a.Band * Exp(-k * 13) * 1.9f + b.Band * Exp(-k * 30) * 0.9f) : 0);
                    });
                case FleshNoise.Drop: // a shield on the floor, rocking till it lies still
                    a = new Filter(640, 1.8f);
                    return HeistSynth.One(1.3f, 0.8f, t =>
                    {
                        float v = 0, at = 0.28f, gap = 0.21f;
                        a.Run(hiss.Next());
                        for (int i = 0; i < 9 && t > at; i++) { float k = t - at; v += (Sin((205 + 14 * (i % 3)) * k) * Exp(-k * 34) + a.Band * Exp(-k * 60) + Ring(k, 390, 22) * 0.15f) * (1 - i * 0.09f); at += gap; gap *= 0.77f; }
                        return Drive(v);
                    });
                case FleshNoise.Heart:
                    return HeistSynth.One(0.5f, 0.95f, t => Thump(t, 55) + (t > 0.17f ? Thump(t - 0.17f, 45) * 0.7f : 0));
                case FleshNoise.Clack: // two blocks of hard wood: begin
                    return HeistSynth.One(0.5f, 0.8f, t => (Sin(1130 * t) * Exp(-t * 38) + 0.6f * Sin(1870 * t) * Exp(-t * 55) + 0.35f * Sin(3140 * t) * Exp(-t * 90)) + hiss.Next() * Exp(-t * 320) * 0.6f);
            }
            return HeistSynth.One(0.05f, 0.01f, t => 0);

            float Thump(float t, float pitch) => Drive(Sin(pitch * t + 0.64f * (1 - Exp(-t * 34))) * 1.6f) * Exp(-t * 17) * Clamp01(t * 260);
        }
    }

    /// <summary>Each machine makes the sound of the fight itself, from the state.</summary>
    public sealed class FleshAudio
    {
        readonly AudioSource[] air = new AudioSource[2], shots = new AudioSource[14];
        readonly AudioSource grind;
        readonly Vector2[] tips = new Vector2[2];
        readonly float[] rush = new float[2];
        int next, turn;
        float beat, tapped;
        bool begun;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public FleshAudio(GameObject host)
        {
            FleshSounds.Prepare();
            for (int i = 0; i < 2; i++) air[i] = Source(host, true);
            grind = Source(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        /// <summary>A new bout.</summary>
        public void Begin() => begun = false;

        static void Loop(AudioSource s, FleshNoise noise, float volume, float pitch, float pan)
        {
            if (s.clip == null) s.clip = FleshSounds.Get(noise);
            bool heard = volume > 0.004f && s.clip != null;
            if (heard) { s.volume = Mathf.Clamp01(volume); s.pitch = pitch; s.panStereo = pan; }
            if (heard == s.isPlaying) return;
            if (heard) s.Play(); else s.Pause();
        }

        void Shot(FleshNoise noise, float volume, float pan = 0f, float pitch = 1f, float spread = 0.05f)
        {
            var clip = FleshSounds.Get(noise);
            if (clip == null || volume * Master < 0.004f) return;
            var s = shots[next++ % shots.Length];
            s.clip = clip; s.volume = Mathf.Clamp01(volume * Master); s.pitch = pitch * UnityEngine.Random.Range(1f - spread, 1f + spread); s.panStereo = Mathf.Clamp(pan, -1f, 1f) * 0.6f;
            s.Play();
        }

        public void Update(FleshState s, float dt, float middle, bool[] mine)
        {
            FleshSounds.Collect();
            tapped -= dt;
            float wrench = 0f, side = 0f, faint = 1f;
            foreach (var f in s.Figures)
            {
                var tip = f.Tip();
                float fast = dt > 0f && !f.Down ? (tip - tips[f.Who]).magnitude / dt : 0f;
                tips[f.Who] = tip;
                if (fast > 60f) fast = 0f; // a new bout
                rush[f.Who] = Mathf.Lerp(rush[f.Who], fast, 1f - Mathf.Exp(-dt * 30f));
                float v = Mathf.Clamp01((rush[f.Who] - 1.5f) / 9f);
                Loop(air[f.Who], FleshNoise.Air, v * v * 0.55f * Master, 0.7f + v * 1.1f, Mathf.Clamp((tip.x - middle) / 2.8f, -1f, 1f) * 0.6f);
                if (f.Burst.sqrMagnitude > wrench * wrench) { wrench = f.Burst.magnitude; side = (f.StuckAt.x - middle) / 2.8f; }
                if (mine[f.Who] && !f.Down) faint = Mathf.Min(faint, f.Blood);
            }
            Loop(grind, FleshNoise.Grind, wrench / 1000f * 0.8f * Master, 0.8f + wrench / 1000f * 0.5f, Mathf.Clamp(side, -1f, 1f) * 0.6f);
            if (!begun && s.Pace > 0f && FleshSounds.Get(FleshNoise.Clack) != null) { begun = true; Shot(FleshNoise.Clack, 0.55f); }
            // Your own heart, once there isn't much blood left for it.
            beat -= dt * s.Pace;
            if (faint < 0.45f && s.Called == 0 && s.Pace > 0f && beat <= 0f) { beat = Mathf.Lerp(0.28f, 0.5f, faint / 0.45f); Shot(FleshNoise.Heart, Mathf.Lerp(0.8f, 0.25f, faint / 0.45f), 0f, 1f, 0f); }
        }

        public void Happen(Moment m, float pan)
        {
            float force = (float)m.Force;
            turn++;
            switch (m.Kind)
            {
                case Happening.Clash:
                    if (m.Flag) Shot(turn % 2 == 0 ? FleshNoise.Board1 : FleshNoise.Board2, Mathf.Clamp(force / 13f, 0.2f, 0.9f), pan);
                    else Shot(FleshNoise.Clang1 + turn % 3, Mathf.Clamp(force / 17f, 0.12f, 0.8f), pan);
                    break;
                case Happening.Tap: if (tapped <= 0f) { tapped = 0.15f; Shot(FleshNoise.Tap, Mathf.Clamp(force / 14f, 0.12f, 0.5f), pan); } break;
                case Happening.Snap: Shot(FleshNoise.Snap, 0.95f, pan); break;
                case Happening.Down: Shot(FleshNoise.Fall, 0.75f, pan); break;
                case Happening.Swap: Shot(FleshNoise.Drop, 0.5f, pan); break;
            }
        }

        /// <summary>A blade going in.</summary>
        public void Hit(bool thrust, float depth, float pan)
        {
            var noise = thrust ? (turn % 2 == 0 ? FleshNoise.Stab1 : FleshNoise.Stab2) : turn % 2 == 0 ? FleshNoise.Cut1 : FleshNoise.Cut2;
            Shot(noise, Mathf.Clamp(0.25f + depth * 7f, 0.25f, 0.9f), pan);
        }
    }
}
