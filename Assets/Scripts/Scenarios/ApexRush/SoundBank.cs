using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using UnityEngine;

namespace Racing
{
    /// <summary>What the race can sound like.</summary>
    public enum Noise
    {
        Wind, Squeal, Scrape, Kerb, Turbo, Afterburner, Rocket, Crowd, Warp,
        Shift, BlowOff, Boost, BigBoost, Charge, PassBy, Crash, Bump, Land,
        Box, Tick, Ready, Launch, Warning, Mine, Bang, Pulse, Block, ShieldUp, ShieldDown, PhaseOut, PhaseIn, Portal, WarpIn, WarpOut,
        Lap, FinalLap, Won, Lost, Building,
        Pull0, Pull1, Pull2, Pull3, Pull4, Coast0, Coast1, Tunnel0, Tunnel1, // the engine
        Music, Count
    }

    /// <summary>
    /// Every sound of the race. They take a few seconds to work out, so that happens in the background the first
    /// time the game is played, and they are kept from then on. Until one is ready it is simply not heard.
    /// </summary>
    public static class SoundBank
    {
        static readonly AudioClip[] clips = new AudioClip[(int)Noise.Count];
        static readonly Queue<KeyValuePair<Noise, Samples>> made = new Queue<KeyValuePair<Noise, Samples>>();
        static int next, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(Noise noise) => clips[(int)noise];

        public static void Prepare()
        {
            // Unity can throw the clips away and still leave the list of them, when Play is pressed again without a reload of the scripts.
            if (started && left == 0 && Array.Exists(clips, c => !(c is null) && c == null))
            {
                Array.Clear(clips, 0, clips.Length);
                next = 0;
                started = false;
            }
            if (started) return;
            started = true;
            left = (int)Noise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) // has no threads
            {
                Work();
                return;
            }
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Race sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                // The engines first: they are needed as soon as the race is on the screen.
                int n = Interlocked.Increment(ref next) - 1;
                if (n >= (int)Noise.Count) return;
                var noise = (Noise)((n + (int)Noise.Pull0) % (int)Noise.Count);
                Samples samples = null;
                try { samples = Make(noise); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<Noise, Samples>(noise, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Returns false when there was none.</summary>
        public static bool Collect()
        {
            if (left == 0) return false;
            KeyValuePair<Noise, Samples> one;
            lock (made)
            {
                if (made.Count == 0) return false;
                one = made.Dequeue();
            }
            left--;
            Samples s = one.Value;
            if (s == null) return true;
            var clip = AudioClip.Create(one.Key.ToString(), s.data.Length / s.channels, s.channels, s.rate, false);
            clip.SetData(s.data, 0);
            clip.hideFlags = HideFlags.DontUnloadUnusedAsset; // outlives the scene it was made in
            clips[(int)one.Key] = clip;
            return true;
        }

        static Samples Make(Noise noise)
        {
            switch (noise)
            {
                case Noise.Wind: return Synth.Wind();
                case Noise.Squeal: return Synth.Squeal();
                case Noise.Scrape: return Synth.Scrape();
                case Noise.Kerb: return Synth.Kerb();
                case Noise.Turbo: return Synth.Turbo();
                case Noise.Afterburner: return Synth.Afterburner();
                case Noise.Rocket: return Synth.Rocket();
                case Noise.Crowd: return Synth.Crowd();
                case Noise.Warp: return Synth.Warp();
                case Noise.Shift: return Synth.Shift();
                case Noise.BlowOff: return Synth.BlowOff();
                case Noise.Boost: return Synth.Boost();
                case Noise.BigBoost: return Synth.BigBoost();
                case Noise.Charge: return Synth.Charge();
                case Noise.PassBy: return Synth.PassBy();
                case Noise.Crash: return Synth.Crash();
                case Noise.Bump: return Synth.Bump();
                case Noise.Land: return Synth.Land();
                case Noise.Box: return Synth.Box();
                case Noise.Tick: return Synth.Tick();
                case Noise.Ready: return Synth.Ready();
                case Noise.Launch: return Synth.Launch();
                case Noise.Warning: return Synth.Warning();
                case Noise.Mine: return Synth.Mine();
                case Noise.Bang: return Synth.Bang();
                case Noise.Pulse: return Synth.Pulse();
                case Noise.Block: return Synth.Block();
                case Noise.ShieldUp: return Synth.ShieldUp();
                case Noise.ShieldDown: return Synth.ShieldDown();
                case Noise.PhaseOut: return Synth.PhaseOut();
                case Noise.PhaseIn: return Synth.PhaseIn();
                case Noise.Portal: return Synth.Portal();
                case Noise.WarpIn: return Synth.WarpIn();
                case Noise.WarpOut: return Synth.WarpOut();
                case Noise.Lap: return Synth.Lap();
                case Noise.FinalLap: return Synth.FinalLap();
                case Noise.Won: return Synth.Finish(true);
                case Noise.Lost: return Synth.Finish(false);
                case Noise.Building: return IntroSound.Make();
                case Noise.Music: return Soundtrack.Make();
            }
            if (noise >= Noise.Tunnel0) return EngineSound.Tunnel(EngineSound.Coasting[noise - Noise.Tunnel0]);
            if (noise >= Noise.Coast0) return EngineSound.Coast(EngineSound.Coasting[noise - Noise.Coast0]);
            return EngineSound.Pull(EngineSound.Revs[noise - Noise.Pull0]);
        }
    }
}
