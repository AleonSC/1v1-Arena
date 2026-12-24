using Hockey.Sim;
using UnityEngine;

namespace Hockey
{
    /// <summary>The sound of the arcade. Each machine makes its own from what its Runner says happened.</summary>
    public sealed class HockeyAudio
    {
        sealed class Loop
        {
            public readonly AudioSource Source;
            readonly HockeyNoise noise;

            public Loop(GameObject host, HockeyNoise noise) { this.noise = noise; Source = Add(host, true); }
            public bool Ready => Source.clip != null || (Source.clip = HockeySounds.Get(noise)) != null;

            public void Set(float volume, float pitch = 1f, float pan = 0f)
            {
                bool heard = volume > 0.003f && Ready;
                if (heard) { Source.volume = Mathf.Clamp01(volume); Source.pitch = Mathf.Clamp(pitch, 0.05f, 3f); Source.panStereo = pan; }
                if (heard == Source.isPlaying) return;
                if (heard) Source.Play(); else Source.Pause();
            }
        }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop cool, hot, gold, air, glide, burn, swirl;
        readonly AudioSource[] shots = new AudioSource[18];
        readonly int viewer;
        int nextShot, vary, lastSecond = 99;
        bool musicOn;
        float heat, shine, duck;

        /// <summary>0..1: 1 as a beat falls, and gone before the next. For the lights.</summary>
        public float Beat { get; private set; }

        static AudioSource Add(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public HockeyAudio(GameObject host, int viewer)
        {
            this.viewer = viewer;
            HockeySounds.Prepare();
            cool = new Loop(host, HockeyNoise.Cool); hot = new Loop(host, HockeyNoise.Hot); gold = new Loop(host, HockeyNoise.Gold);
            air = new Loop(host, HockeyNoise.Air); glide = new Loop(host, HockeyNoise.Glide); burn = new Loop(host, HockeyNoise.Burn); swirl = new Loop(host, HockeyNoise.Swirl);
            for (int i = 0; i < shots.Length; i++) shots[i] = Add(host, false);
        }

        /// <summary>Which ear a spot on the table is nearer to.</summary>
        float Pan(Vector2 at) => viewer < 0 ? at.y / Rules.HalfLength * 0.6f : at.x / Rules.HalfWidth * (viewer == 0 ? 0.5f : -0.5f);
        /// <summary>What happens at the far end is a little quieter.</summary>
        float Near(Vector2 at) => viewer < 0 ? 1f : 1f - 0.3f * Mathf.InverseLerp(-Rules.HalfLength, Rules.HalfLength, viewer == 0 ? at.y : -at.y);

        void Shot(HockeyNoise n, float volume, float pan = 0f, float pitch = 1f, float spread = 0.03f)
        {
            var clip = HockeySounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-spread, spread));
            s.panStereo = pan;
            s.Play();
        }

        void At(HockeyNoise n, Vector2 at, float volume, float pitch = 1f, float spread = 0.03f) => Shot(n, volume * Near(at), Pan(at), pitch, spread);

        public void React(Runner run, Moment e)
        {
            int what = (int)e.What;
            switch (e.Kind)
            {
                case Happening.Strike: At(HockeyNoise.Hit1 + vary++ % 3, e.At, 0.22f + 0.78f * e.What, 0.92f + 0.2f * e.What); break;
                case Happening.Rail: At(HockeyNoise.Rail1 + vary++ % 2, e.At, 0.12f + 0.6f * e.What, 0.94f + 0.14f * e.What); break;
                case Happening.Post: At(HockeyNoise.Post, e.At, 0.3f + 0.5f * e.What); break;
                case Happening.Bumper: At(HockeyNoise.Bumper, e.At, 0.7f, 1f + 0.06f * (vary++ % 4)); break;
                case Happening.PortalIn: At(HockeyNoise.PortalIn, e.At, 0.6f); break;
                case Happening.PortalOut: At(HockeyNoise.PortalOut, e.At, 0.7f); break;
                case Happening.HoleIn: At(HockeyNoise.HoleIn, e.At, 0.9f); break;
                case Happening.HoleOut: At(HockeyNoise.HoleOut, e.At, 0.9f); break;
                case Happening.Mill: At(HockeyNoise.Mill, e.At, 0.3f + 0.5f * e.What); break;
                case Happening.Goal: At(HockeyNoise.Clunk, e.At, 0.9f); Shot(HockeyNoise.Goal, 0.85f, 0f, e.Who == 0 ? 1f : 0.944f, 0f); duck = 1f; break;
                case Happening.Won: Shot(viewer >= 0 && e.Who != viewer ? HockeyNoise.Lost : HockeyNoise.Won, 0.95f, 0f, 1f, 0f); duck = 1f; break;
                case Happening.Dropped: At(HockeyNoise.Drop, e.At, 0.7f); break;
                case Happening.TokenOut: At(HockeyNoise.TokenOut, e.At, 0.5f, 1f, 0f); break;
                case Happening.TokenGone: At(HockeyNoise.TokenGone, e.At, 0.35f, 1f, 0f); break;
                case Happening.Taken: Shot(HockeyNoise.Taken, viewer < 0 || e.Who == viewer ? 0.75f : 0.4f, Pan(e.At), viewer < 0 || e.Who == viewer ? 1f : 0.75f, 0f); break;
                case Happening.Used: Shot(HockeyNoise.UseFire + what - (int)Power.Fire, 0.9f, Pan(run.MalletAt(e.Who))); duck = Mathf.Max(duck, 0.4f); break;
                case Happening.Blocked: At(HockeyNoise.Blocked, e.At, 1f); duck = Mathf.Max(duck, 0.6f); break;
                case Happening.FireShot: At(HockeyNoise.FireShot, e.At, 1f); duck = Mathf.Max(duck, 0.6f); break;
                case Happening.FireStop: At(HockeyNoise.FireStop, e.At, 1f); duck = Mathf.Max(duck, 0.8f); break;
                case Happening.Thawed: At(HockeyNoise.Thawed, e.At, 0.7f); break;
                case Happening.Blown: At(HockeyNoise.Blow, e.At, 0.7f); break;
                case Happening.Warn: Shot(HockeyNoise.Warn, 0.55f, 0f, 1f, 0f); break;
                case Happening.TwistOn: Shot(HockeyNoise.TwistOn, 0.85f, 0f, 1f, 0f); break;
                case Happening.TwistOff: Shot(HockeyNoise.TwistOff, 0.5f, 0f, 1f, 0f); break;
                case Happening.Golden: Shot(HockeyNoise.Golden, 1f, 0f, 1f, 0f); duck = 1f; break;
            }
        }

        /// <summary>live: the round is about to begin or has.</summary>
        public void Update(Runner run, bool live, float dt)
        {
            HockeySounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;

            var rink = run.Rink;
            bool playing = rink.Phase == Phase.Play, over = rink.Phase == Phase.Over;
            float master = Time.timeScale > 0f ? Sfx.Volume : 0f, fastest = 0f, fire = 0f;
            Vector2 at = default, fireAt = default;
            for (int i = 0; i < Rink.Pucks; i++)
            {
                ref var p = ref rink.Puck[i];
                if (!p.On || p.Held > 0f || !playing) continue;
                float v = p.Vel.magnitude;
                if (v > fastest) { fastest = v; at = p.At; }
                if (p.Fire > 0f) { fire = 1f; fireAt = p.At; }
            }
            air.Set(0.16f * master);
            glide.Set(Mathf.Clamp01(fastest / 6f) * 0.22f * master, 0.7f + fastest * 0.11f, Pan(at));
            burn.Set(fire * 0.6f * master, 1.1f, Pan(fireAt));
            swirl.Set(rink.Now == Twist.Hole ? 0.4f * rink.Rise * master : 0f);

            int second = Mathf.CeilToInt(rink.Clock);
            if (playing && !rink.Golden && second != lastSecond && second <= 10 && second > 5) Shot(HockeyNoise.Tick, 0.45f, 0f, 1f, 0f); // GameManager beeps for the last five
            lastSecond = second;

            Music(rink, live, over, dt);
        }

        void Music(Rink rink, bool live, bool over, float dt)
        {
            if (!musicOn && cool.Ready && hot.Ready && gold.Ready)
            {
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                cool.Source.PlayScheduled(when); hot.Source.PlayScheduled(when); gold.Source.PlayScheduled(when);
            }
            Beat = 0f;
            if (!musicOn) return;
            bool begun = live && rink.Tick > 0;
            heat = Mathf.MoveTowards(heat, begun && !over ? 1f : 0f, dt * 1.4f);
            shine = Mathf.MoveTowards(shine, begun && !over && (rink.Golden || rink.Clock < 20f) ? 1f : 0f, dt * 0.8f);
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.8f);
            float v = 0.40f * (1f - 0.7f * duck) * (over ? 0.5f : 1f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            cool.Source.volume = v * Mathf.Lerp(0.55f, 0.8f, heat);
            hot.Source.volume = v * heat;
            gold.Source.volume = v * shine * 0.8f;
            if (!Sfx.MusicOff && heat > 0f) Beat = heat * Mathf.Pow(1f - Mathf.Repeat(cool.Source.time * HockeyMusic.BeatsPerSecond, 1f), 3f);
        }
    }
}
