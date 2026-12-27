using Tiny.Sim;
using UnityEngine;

namespace Tiny
{
    /// <summary>
    /// The sound of the town. Split screen has two pairs of ears and one pair of speakers, so how far away and from which side a thing is
    /// heard is worked out here. To the tiny one everything the giant does is enormous; to the giant all they do is next to nothing.
    /// </summary>
    public sealed class TownAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly Noise noise;

            public Loop(GameObject host, Noise noise) { this.noise = noise; source = Source(host, true); }
            public bool Ready => source.clip != null || (source.clip = TownSounds.Get(noise)) != null;

            public void Set(float volume, float pitch = 1f, float pan = 0f)
            {
                bool heard = volume > 0.003f && Ready;
                if (heard) { source.volume = Mathf.Clamp01(volume); source.pitch = Mathf.Clamp(pitch, 0.05f, 3f); source.panStereo = pan; }
                if (heard == source.isPlaying) return;
                if (heard) source.Play(); else source.Pause();
            }

            /// <summary>For the music: plays on unheard, to stay in step with the other.</summary>
            public void Volume(float v) => source.volume = v;
            public void StartAt(double when) => source.PlayScheduled(when);
        }

        struct Ear { public bool Giant; public Vector3 At; public float Yaw, Side; }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop sneak, chase, room, train, ticking, pull, hum, sizzle;
        readonly AudioSource[] shots = new AudioSource[18];
        readonly Ear[] ears = new Ear[2];
        int earCount, nextShot, foot, tread;
        bool musicOn;
        float hot, duck, heart, rolling, fry, lastTick = 99f;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public TownAudio(GameObject host)
        {
            TownSounds.Prepare();
            sneak = new Loop(host, Noise.Sneak); chase = new Loop(host, Noise.Chase); room = new Loop(host, Noise.Room);
            train = new Loop(host, Noise.Train); ticking = new Loop(host, Noise.Ticking); pull = new Loop(host, Noise.Pull);
            hum = new Loop(host, Noise.Hum); sizzle = new Loop(host, Noise.Sizzle);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        // ---------------------------------------------------------------- hearing

        /// <summary>How loud something is, and from which side, for whoever hears it best. up: how much of it the giant hears, wherever it is.</summary>
        float Hear(Vector2 at, float reach, float up, out float pan)
        {
            float best = 0f;
            pan = 0f;
            for (int i = 0; i < earCount; i++)
            {
                var to = at - new Vector2(ears[i].At.x, ears[i].At.z);
                float d = to.magnitude, v = ears[i].Giant ? up : 1f / (1f + d * d / (reach * reach));
                if (v <= best) continue;
                best = v;
                float side = d < 0.4f ? 0f : Mathf.Sin(Mathf.DeltaAngle(ears[i].Yaw, TownSim.Bearing(to)) * Mathf.Deg2Rad) * (ears[i].Giant ? 0.35f : 0.7f) * Mathf.Clamp01(d / 3f);
                pan = Mathf.Clamp(side + ears[i].Side, -1f, 1f);
            }
            return best;
        }

        void Shot(Noise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.04f)
        {
            var clip = TownSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        void At(Noise n, Vector2 at, float volume, float reach, float up, float pitch = 1f) => Shot(n, volume * Hear(at, reach, up, out float pan), pan, pitch);

        /// <summary>Something only one of them hears: straight to their own ears.</summary>
        void Own(bool giant, Noise n, float volume, float pitch = 1f)
        {
            for (int i = 0; i < earCount; i++) if (ears[i].Giant == giant) Shot(n, volume, ears[i].Side, pitch, 0f);
        }

        // ---------------------------------------------------------------- things that happen

        public void React(TownState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What);
            switch (m.Kind)
            {
                // Their own feet are for them alone: the giant would only be told where they are.
                case Happening.Step: Own(false, Noise.Step1 + foot++ % 3, 0.10f + 0.38f * m.What, 0.94f + 0.03f * (foot % 5)); break;
                case Happening.Drop: Own(false, Noise.Drop, 0.6f); break;
                case Happening.Climb: Own(false, Noise.Climb, 0.55f); break;
                case Happening.Dive: Own(false, Noise.Dive, 0.7f); break;
                case Happening.Gem: Own(false, Noise.Gem, 0.85f, 1f + 0.018f * n); Own(true, Noise.Gem, 0.45f, 0.75f); duck = Mathf.Max(duck, 0.3f); break;
                case Happening.Spotted: Own(false, Noise.Seen, 0.75f); Own(true, Noise.Seen, 0.4f, 1.3f); break;
                case Happening.Knocked: Own(false, Noise.Bonk, 0.9f); break;
                case Happening.Bumped: Own(false, Noise.Bonk, 0.8f, 1.2f); break;
                case Happening.Aboard: Own(false, Noise.Aboard, 0.6f); break;
                case Happening.Off: Own(false, Noise.Off, 0.6f); break;
                case Happening.Windup: Own(false, Noise.Wind, 0.7f); break;
                case Happening.Singed: Own(false, Noise.Hiss, 0.9f); Own(true, Noise.Hiss, 0.35f, 1.3f); break;

                case Happening.Beam: At(Noise.Zap, m.At, 0.6f, 14f, 0.45f); break;
                case Happening.Spent: At(Noise.Dry, m.At, 0.7f, 20f, 0.7f); break;
                case Happening.Ready: Own(true, Noise.Ready, 0.5f); break;
                case Happening.GlassUp: Own(true, Noise.Glass, 0.7f); Own(false, Noise.Glass, 0.25f, 0.7f); break;
                case Happening.GlassDown: Own(true, Noise.Glass, 0.5f, 0.8f); break;
                case Happening.Walked: At(Noise.Floor1 + tread++ % 2, m.At, 0.75f, 45f, 0.3f); break;
                case Happening.Broke:
                    var k = n >= 0 && n < Town.Things.Length ? Town.Things[n].What : Kind.Crate;
                    bool tin = k == Kind.Car || k == Kind.Van || k == Kind.Engine || k == Kind.Lamp || k == Kind.Bin;
                    At(Noise.Fwoosh, m.At, 0.9f, 12f, 0.6f);
                    At(tin ? Noise.Clang : Noise.Crunch, m.At, tin ? 0.7f : 0.8f, 11f, 0.6f, k == Kind.Lamp || k == Kind.Bin ? 1.5f : k == Kind.Engine ? 0.8f : 1f);
                    break;
                case Happening.RoofUp: if (n >= 0) At(Noise.Lift, Town.Houses[n].Mid, 0.9f, 9f, 0.6f); break;
                case Happening.RoofDown: if (n >= 0) At(Noise.Close, Town.Houses[n].Mid, 0.9f, 9f, 0.6f); break;

                case Happening.Whistle: At(Noise.Whistle, m.At, 0.6f, 12f, 0.25f); break;
                case Happening.Derailed: At(Noise.Crash, m.At, 1f, 20f, 0.7f); duck = 0.5f; break;
                case Happening.Rerailed: At(Noise.Aboard, m.At, 0.7f, 12f, 0.4f, 0.8f); break;

                case Happening.Fried: Shot(Noise.Fried, 1f, 0f, 1f, 0f); duck = 1f; break;
                case Happening.Enough: Shot(Noise.Rich, 0.95f, 0f, 1f, 0f); duck = 1f; break;
                case Happening.TimeUp: Shot(Noise.Bell, 0.85f, 0f, 1f, 0f); duck = 1f; break;
            }
        }

        // ---------------------------------------------------------------- what goes on all the time

        public void Update(TownState s, TownEye[] eyes, float over, float dt)
        {
            TownSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;

            earCount = 0;
            bool shared = GameManager.ViewportFor(0).HasValue && GameManager.ViewportFor(1).HasValue;
            for (int p = 0; p < 2; p++)
            {
                if (!GameManager.ViewportFor(p).HasValue) continue;
                ears[earCount++] = new Ear { Giant = p == s.Big && s.Outcome == 0, At = eyes[p].At, Yaw = eyes[p].Turn.eulerAngles.y, Side = shared ? (p == 0 ? -0.45f : 0.45f) : 0f };
            }

            bool still = s.Pace <= 0f || s.Outcome != 0;
            float master = still ? 0f : Master, go = dt * Mathf.Min(1f, s.Pace);
            var r = s.Runner;
            var g = s.Giant;

            // How much reason they have to be afraid: a laser on its way, eyes on them, or a roof that's gone.
            float near = g.Firing ? Mathf.Clamp01(1.5f - (r.At - g.Spot).magnitude / 9f) : 0f;
            float fear = Mathf.Max(near, r.Shown > 0f ? 0.8f : 0.6f * r.Seen, r.Heat);
            if (r.Sunk > 0.5f) fear *= 0.45f;
            heart -= go;
            if (fear > 0.12f && heart <= 0f && !still)
            {
                heart = Mathf.Lerp(0.80f, 0.34f, fear);
                Own(false, Noise.Heart, 0.15f + 0.6f * fear, 1f + 0.14f * fear);
            }
            if (s.Clock < 10f && !still && Mathf.CeilToInt(s.Clock) != Mathf.CeilToInt(lastTick)) Shot(Noise.Tick, 0.6f, 0f, s.Clock < 5f ? 1.25f : 1f, 0f);
            lastTick = s.Clock;

            room.Set(0.32f * (s.Pace <= 0f ? 0f : Master));
            rolling = Mathf.MoveTowards(rolling, Mathf.Clamp01(s.Train.Speed / Rules.TrainSpeed), dt * 2.5f);
            s.Train.Wagon(1, out var at, out _);
            float loud = Hear(at, 6f, 0.10f, out float pan);
            train.Set(0.55f * rolling * loud * master, 0.4f + 0.6f * rolling, pan);
            loud = s.Decoy.Left > 0f ? Hear(s.Decoy.At, 5f, 0.16f, out pan) : 0f;
            ticking.Set(0.5f * loud * master, Mathf.Lerp(0.6f, 1.1f, Mathf.Clamp01(s.Decoy.Left / 2f)), pan);
            pan = 0f;
            for (int i = 0; i < earCount; i++) if (!ears[i].Giant) pan = ears[i].Side;
            pull.Set(r.Digging >= 0 ? 0.40f * master : 0f, 0.8f + 0.8f * r.Dug, pan);

            // The laser, where it lands.
            loud = Hear(g.Spot, 7f, 0.30f, out pan);
            hum.Set(g.Firing ? 0.45f * loud * master * (0.4f + 0.6f * g.Warm) : 0f, (g.Glass ? 1.22f : 1f) * (0.75f + 0.25f * g.Warm) * (g.Charge < 0.25f ? 1f + 0.05f * Mathf.Sin(s.Time * 40f) : 1f), pan);
            fry = Mathf.MoveTowards(fry, g.Firing && g.Warm >= 1f ? g.Burning >= 0 || r.Heat > 0f || s.Train.Heat > 0f ? 1f : 0.35f : 0f, dt * 6f);
            sizzle.Set(0.6f * fry * loud * master, 0.9f + 0.3f * g.Burnt, pan);

            Music(s, dt, s.Outcome != 0 ? 0f : r.Shown > 0f ? 1f : Mathf.Max(near, r.Gems >= Rules.Needed - 2 ? 0.7f : 0f));
        }

        /// <summary>Both layers run together; how bad things are decides how much of the second is heard.</summary>
        void Music(TownState s, float dt, float bad)
        {
            if (!musicOn && sneak.Ready && chase.Ready)
            {
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                sneak.StartAt(when); chase.StartAt(when);
            }
            if (!musicOn) return;
            float want = s.Outcome != 0 || s.Pace <= 0f && s.Time > 0f ? 0f : s.Clock < 25f ? Mathf.Max(0.75f, bad) : bad;
            hot = Mathf.MoveTowards(hot, want, dt * (want > hot ? 2.2f : 0.22f));
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.6f);
            float v = 0.40f * (1f - 0.75f * duck) * (s.Outcome != 0 ? 0.25f : 1f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            sneak.Volume(v * Mathf.Lerp(1f, 0.35f, hot));
            chase.Volume(v * hot);
        }
    }
}
