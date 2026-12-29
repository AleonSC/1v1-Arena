using Rip.Sim;
using UnityEngine;

namespace Rip
{
    /// <summary>The sound of the canyon, the volcano and the fight. Each machine makes its own from what happens in its Arena.</summary>
    public sealed class RipAudio
    {
        sealed class Loop
        {
            public readonly AudioSource Source;
            readonly RipNoise noise;

            public Loop(GameObject host, RipNoise noise) { this.noise = noise; Source = Add(host, true); }
            public bool Ready => Source.clip != null || (Source.clip = RipSounds.Get(noise)) != null;

            public void Set(float volume, float pitch = 1f, float pan = 0f)
            {
                bool heard = volume > 0.003f && Ready;
                if (heard) { Source.volume = Mathf.Clamp01(volume); Source.pitch = Mathf.Clamp(pitch, 0.05f, 3f); Source.panStereo = pan; }
                if (heard == Source.isPlaying) return;
                if (heard) Source.Play(); else Source.Pause();
            }
        }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop calm, drums, fury;
        readonly Loop[] places = new Loop[2];
        readonly Loop[] hum = new Loop[2], grind = new Loop[2], gale = new Loop[2], whirl = new Loop[2];
        readonly AudioSource[] shots = new AudioSource[18];
        readonly int viewer;
        int nextShot, vary;
        bool musicOn;
        float fight, rage, duck;

        /// <summary>0..1: 1 as a beat falls, and gone before the next. For the lights.</summary>
        public float Beat { get; private set; }

        static AudioSource Add(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public RipAudio(GameObject host, int viewer)
        {
            this.viewer = viewer;
            RipSounds.Prepare();
            calm = new Loop(host, RipNoise.Calm); drums = new Loop(host, RipNoise.Drums); fury = new Loop(host, RipNoise.Fury); places[0] = new Loop(host, RipNoise.Desert); places[1] = new Loop(host, RipNoise.Embers);
            for (int p = 0; p < 2; p++) { hum[p] = new Loop(host, RipNoise.Hum); grind[p] = new Loop(host, RipNoise.Grind); gale[p] = new Loop(host, RipNoise.Gale); whirl[p] = new Loop(host, RipNoise.Whirl); }
            for (int i = 0; i < shots.Length; i++) shots[i] = Add(host, false);
        }

        static float Pan(Vector2 at) => Mathf.Clamp(at.x / Ground.Edge, -1f, 1f) * 0.5f;
        static float Side(int p) => p == 0 ? -0.35f : 0.35f;
        /// <summary>So that you hear which of them it was.</summary>
        static float Voice(int p) => p == 0 ? 1.04f : 0.90f;

        void Shot(RipNoise n, float volume, float pan = 0f, float pitch = 1f, float spread = 0.03f)
        {
            var clip = RipSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-spread, spread));
            s.panStereo = pan;
            s.Play();
        }

        public void React(Arena arena, Moment m)
        {
            float pan = Pan(m.At);
            switch (m.Kind)
            {
                case Happening.Moved: Shot(RipNoise.Move, viewer == m.Who ? 0.35f : 0.15f, Side(m.Who), 1f + 0.05f * m.What, 0f); break;
                case Happening.Locked:
                    Shot(RipNoise.Lock, 0.6f, Side(m.Who), 0.94f + 0.06f * m.What, 0.01f);
                    if ((int)m.What == Rules.Rows - 1) Shot(RipNoise.Ready, 0.45f, Side(m.Who), m.Who == 0 ? 1f : 0.89f, 0f);
                    break;
                case Happening.Swing: Shot(RipNoise.Swing, 0.5f, 0f, 1f + 0.09f * m.What, 0f); break;
                case Happening.Pulled:
                    Shot(RipNoise.Pull, 0.55f + 0.4f * m.What, Side(m.Who), 0.8f + 0.32f * m.What, 0.02f);
                    if (arena.Seats[m.Who].Clean) Shot(RipNoise.Gold, 0.55f, Side(m.Who), m.What > 0.995f ? 1f : 0.89f, 0f);
                    break;
                case Happening.Launched: Shot(RipNoise.Launch, 0.8f); break;
                case Happening.Landed: Shot(RipNoise.Land, 0.75f, pan); break;
                case Happening.Hit:
                    float hard = Mathf.Clamp01(m.What / 11f);
                    Shot(RipNoise.Hit1 + vary++ % 3, 0.22f + 0.65f * hard, pan, 1.12f - 0.2f * hard, 0.05f);
                    if (hard > 0.5f) { Shot(RipNoise.Smash, 0.45f + 0.5f * hard, pan); duck = Mathf.Max(duck, 0.3f * hard); }
                    break;
                case Happening.Wall: Shot(RipNoise.Wall, 0.15f + 0.08f * m.What, pan); break;
                case Happening.Woke:
                    Shot(RipNoise.Wake, 0.95f, pan, 1f, 0f); Shot(RipNoise.CryPhoenix + (int)arena.Of(m.Who), 0.85f, pan, 1f, 0.02f);
                    duck = 1f;
                    break;
                case Happening.Shouted: Shot(RipNoise.YellAttack + (int)m.What - 1, viewer == m.Who ? 0.75f : 0.6f, Side(m.Who), Voice(m.Who), 0.015f); break;
                case Happening.Read:
                    var what = (Outcome)(int)m.What;
                    if (what == Outcome.Slipped) { Shot(RipNoise.Slip, 0.8f, pan); break; }
                    if (what == Outcome.Braced) { Shot(RipNoise.Brace, 0.9f, pan); break; }
                    Shot(RipNoise.Slam, 0.95f, 0f, 1f, 0f);
                    if (what == Outcome.Clash) Shot(RipNoise.Clash, 0.9f, pan, 1f, 0.01f); else Shot(RipNoise.Smash, 0.8f, pan);
                    duck = Mathf.Max(duck, 0.7f);
                    break;
                case Happening.Called:
                    Shot(RipNoise.YellBeast, 0.85f, Side(m.Who), Voice(m.Who), 0.01f); Shot(RipNoise.Slam, 0.7f, 0f, 0.94f, 0f); Shot(RipNoise.CryPhoenix + (int)arena.Of(m.Who), 0.6f, pan, 1f, 0.02f);
                    duck = 1f;
                    break;
                case Happening.Power:
                    var beast = arena.Of(m.Who);
                    Shot(RipNoise.Gust + (int)beast, 0.8f, pan);
                    // Not every time: it would wear off.
                    if (vary++ % 2 == 0) Shot(RipNoise.CryPhoenix + (int)beast, 0.4f, pan, 1.1f);
                    break;
                case Happening.Reached: if (arena.Of(m.Who) != Beast.Octopus) Shot(RipNoise.Reached, 0.6f, pan); break;
                case Happening.Saved: Shot(RipNoise.Saved, 0.95f, pan, 1f, 0f); break;
                case Happening.Out: Shot(m.What > 0.5f ? RipNoise.Lava : RipNoise.Out, 1f, pan, 1f, 0f); break;
                case Happening.Toppled: Shot(RipNoise.Topple, 0.9f, pan, 1f, 0f); break;
                case Happening.Won:
                    Shot(viewer < 2 && m.Who != viewer ? RipNoise.Lost : RipNoise.Won, 0.8f, 0f, 1f, 0f);
                    duck = 1f;
                    break;
            }
        }

        /// <summary>live: the round is about to begin or has.</summary>
        public void Update(Arena arena, bool live, float dt)
        {
            RipSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;

            float master = Time.timeScale > 0f ? Sfx.Volume : 0f;
            for (int i = 0; i < 2; i++) places[i].Set(i == (int)arena.Place ? 0.26f * master : 0f);
            bool still = arena.Hold > 0f, turning = arena.Phase >= Phase.Fly;
            for (int p = 0; p < 2; p++)
            {
                ref var t = ref arena.Tops[p];
                float spin = turning && !t.Out ? Mathf.Clamp01(t.Spin / 100f) : 0f, pan = Pan(t.At), lean = t.Lean.magnitude;
                hum[p].Set((spin > 0f ? 0.05f + 0.10f * spin : 0f) * master * (still ? 0.3f : 1f), 0.45f + 0.95f * spin + (p == 0 ? 0f : 0.04f), pan);
                grind[p].Set(arena.Phase == Phase.Fight && !still && t.Up <= 0f ? Mathf.Clamp01((lean - 0.22f) * 4f) * 0.4f * master : 0f, 0.7f + 0.6f * spin, pan);
                gale[p].Set(!still && arena.Blowing(p) ? 0.55f * master : 0f, 1.2f, pan);
                whirl[p].Set(!still && arena.Whirling(p) ? 0.6f * master : 0f, 1f, pan);
            }
            Music(arena, live, dt);
        }

        void Music(Arena arena, bool live, float dt)
        {
            if (!musicOn && calm.Ready && drums.Ready && fury.Ready)
            {
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                calm.Source.PlayScheduled(when); drums.Source.PlayScheduled(when); fury.Source.PlayScheduled(when);
            }
            Beat = 0f;
            if (!musicOn) return;
            bool on = live && arena.Phase >= Phase.Fly && arena.Phase < Phase.Over, awake = on && (arena.Tops[0].Awake || arena.Tops[1].Awake);
            // Only a heartbeat of it while they pull, so that nobody has to aim against the music.
            float pull = arena.Phase == Phase.Pull ? 0.45f : 1f;
            fight = Mathf.MoveTowards(fight, on ? 1f : 0f, dt * 1.6f);
            rage = Mathf.MoveTowards(rage, awake ? 1f : 0f, dt * 1.2f);
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.8f);
            float v = 0.40f * (1f - 0.65f * duck) * (arena.Phase == Phase.Over ? 0.5f : 1f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            calm.Source.volume = v * Mathf.Lerp(0.8f * pull, 0.5f, fight);
            drums.Source.volume = v * fight;
            fury.Source.volume = v * rage * 0.85f;
            if (!Sfx.MusicOff) Beat = Mathf.Lerp(0.35f, 1f, fight) * Mathf.Pow(1f - Mathf.Repeat(calm.Source.time * RipMusic.BeatsPerSecond, 1f), 3f);
        }
    }
}
