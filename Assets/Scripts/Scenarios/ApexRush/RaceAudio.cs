using Racing.Procedural;
using Racing.Sim;
using UnityEngine;

namespace Racing
{
    /// <summary>
    /// The sound of the race: engines with gears, tyres, wind, power-ups, the crowd and the music. Each machine
    /// makes its own from the race state. Distance and direction are worked out here.
    /// </summary>
    public sealed class RaceAudio
    {
        const float MusicLoud = 0.50f;
        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly GameObject host;
        readonly Engine[] engines = new Engine[Race.CarCount];
        readonly Loop[] others = new Loop[Race.CarCount], othersTyres = new Loop[Race.CarCount];
        readonly Cockpit[] cockpits = new Cockpit[Race.Players];
        readonly float[,] gaps = new float[Race.Players, Race.CarCount];
        readonly bool[] shifted = new bool[Race.CarCount];
        readonly Loop wind, crowd, rocket, music, building;
        readonly AudioLowPassFilter muffle; // the music in slow motion
        readonly AudioSource[] shots = new AudioSource[14];
        int nextShot;
        float duck, cheer, rush, musicUp;
        bool lastLap, tuned;

        static float Master => Time.timeScale > 0 ? Sfx.Volume : 0;

        public RaceAudio(GameObject host)
        {
            this.host = host;
            SoundBank.Prepare();
            wind = new Loop(host, Noise.Wind);
            crowd = new Loop(host, Noise.Crowd);
            rocket = new Loop(host, Noise.Rocket);
            building = new Loop(host, Noise.Building);
            var stage = new GameObject("Music"); // of its own, as a filter is for everything that is played there
            stage.transform.SetParent(host.transform, false);
            music = new Loop(stage, Noise.Music);
            muffle = stage.AddComponent<AudioLowPassFilter>();
            muffle.enabled = false;
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
            for (int i = 0; i < engines.Length; i++)
            {
                engines[i] = new Engine();
                // A different phase and note for each, or a grid of them sounds like one big one.
                others[i] = new Loop(host, Noise.Pull3, 0.94f + 0.12f * (i * 5 % 8) / 7f);
                othersTyres[i] = new Loop(host, Noise.Squeal, 0.92f + 0.03f * i);
            }
            Reset();
        }

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0;
            return s;
        }

        /// <summary>A sound that goes on for as long as it is wanted. Silent ones are stopped, so they cost nothing.</summary>
        sealed class Loop
        {
            readonly AudioSource source;
            readonly Noise noise;
            readonly float tune;

            public Loop(GameObject host, Noise noise, float tune = 1)
            {
                this.noise = noise;
                this.tune = tune;
                source = Source(host, true);
            }

            public void Set(float volume, float pitch = 1, float pan = 0)
            {
                if (source.clip == null) source.clip = SoundBank.Get(noise);
                bool heard = volume > 0.002f && source.clip != null;
                if (heard)
                {
                    source.volume = volume;
                    source.pitch = Mathf.Clamp(pitch * tune, 0.05f, 3f);
                    source.panStereo = pan;
                }
                if (heard == source.isPlaying) return;
                if (heard) source.Play();
                else source.Pause();
            }

            public void Rewind(float to = 0)
            {
                if (source.clip != null) source.time = to;
            }

            /// <summary>Stays with a clock, for a recording that goes with a picture.</summary>
            public void Keep(float with)
            {
                if (source.clip != null && source.isPlaying && Mathf.Abs(source.time - with) > 0.12f) source.time = Mathf.Clamp(with, 0, source.clip.length - 0.05f);
            }
        }

        /// <summary>The gears and revs of one car. The simulation knows nothing of them; they are only there to be heard.</summary>
        sealed class Engine
        {
            /// <summary>Top speed in each gear, in metres per second.</summary>
            static readonly float[] Gears = { 19f, 35f, 53f, 75f, 101f, 140f };
            const float ShiftTime = 0.11f;

            public float Revs = EngineSound.Idle;
            /// <summary>How hard it is pulling, and how fast the turbo spins, 0 to 1.</summary>
            public float Load, Spool;
            public bool LiftedOff { get; private set; }
            int gear;
            float shifting;

            /// <summary>Returns true at the moment it changes up under power.</summary>
            public bool Update(in CarState car, bool waiting, float time, int index, float dt)
            {
                float speed = Mathf.Abs(car.Forward), throttle = car.boosting ? 1 : car.throttle;
                if (waiting) throttle = Mathf.Clamp01(Mathf.Sin(time * (2.1f + index * 0.17f) + index * 1.9f) * 3f - 1.6f); // blipping it on the grid
                if (car.stall > 0) throttle = 0;
                shifting -= dt;
                bool up = false;
                if (shifting <= 0 && gear < Gears.Length - 1 && speed > Gears[gear] * 0.98f)
                {
                    gear++;
                    shifting = ShiftTime;
                    up = throttle > 0.3f && !car.airborne;
                }
                else if (shifting <= 0 && gear > 0 && speed < Gears[gear - 1] * 0.84f)
                {
                    gear--;
                    shifting = ShiftTime;
                }

                float target = EngineSound.Limit * speed / Gears[gear];
                // The clutch slips to get it off the line, and wheels with nothing to hold on to spin up.
                if (gear == 0) target = Mathf.Max(target, Mathf.Lerp(EngineSound.Idle, waiting ? 6200f : 5200f, throttle));
                target *= 0.994f + 0.012f * Mathf.PerlinNoise(time * 2.3f, index * 7.7f); // never quite steady
                target *= 1 + throttle * ((car.airborne ? 0.10f : 0) + 0.12f * car.rearSlide);
                if (car.stall > 0) target = Mathf.Min(target, 700f + 500f * Mathf.PerlinNoise(time * 9f, index));
                target = Mathf.Clamp(target, 500f, EngineSound.Limit * 1.05f);
                Revs = Mathf.Lerp(Revs, target, 1 - Mathf.Exp(-(target > Revs ? 13f : 17f) * dt));

                float pull = shifting > 0 ? 0.1f : throttle;
                Load = CarView.Damp(Load, pull, 22f, dt);
                float before = Spool;
                Spool = CarView.Damp(Spool, throttle * Mathf.Clamp01(Revs / 7000f), throttle > 0.5f ? 1.8f : 7f, dt);
                LiftedOff = before > 0.62f && throttle < 0.2f && !lifted;
                lifted = throttle < 0.2f;
                return up;
            }
            bool lifted;

            public void Reset()
            {
                Revs = EngineSound.Idle;
                Load = Spool = shifting = 0;
                gear = 0;
                lifted = true;
            }
        }

        /// <summary>What a player hears of their own car.</summary>
        sealed class Cockpit
        {
            readonly Loop[] pull = new Loop[EngineSound.Revs.Length], coast = new Loop[EngineSound.Coasting.Length], tunnel = new Loop[EngineSound.Coasting.Length];
            readonly Loop squeal, scrape, kerb, turbo, burner, warp;
            float slide, grind, bumpy, burn, closed, deep;
            // For the item slots.
            public readonly float[] roulette = new float[Items.Slots];
            public float chosen, uses, beep, shield;

            public Cockpit(GameObject host)
            {
                for (int i = 0; i < pull.Length; i++) pull[i] = new Loop(host, Noise.Pull0 + i);
                for (int i = 0; i < coast.Length; i++)
                {
                    coast[i] = new Loop(host, Noise.Coast0 + i);
                    tunnel[i] = new Loop(host, Noise.Tunnel0 + i);
                }
                squeal = new Loop(host, Noise.Squeal);
                scrape = new Loop(host, Noise.Scrape);
                kerb = new Loop(host, Noise.Kerb);
                turbo = new Loop(host, Noise.Turbo);
                burner = new Loop(host, Noise.Afterburner);
                warp = new Loop(host, Noise.Warp);
            }

            public void Reset()
            {
                slide = grind = bumpy = burn = closed = deep = chosen = uses = beep = shield = 0;
                System.Array.Clear(roulette, 0, roulette.Length);
            }

            public void Silence()
            {
                foreach (var all in new[] { pull, coast, tunnel }) foreach (var loop in all) loop.Set(0);
                squeal.Set(0); scrape.Set(0); kerb.Set(0); turbo.Set(0); burner.Set(0); warp.Set(0);
            }

            /// <summary>Plays the two recordings on either side of the revs, sped up or down to meet at them.</summary>
            static void Blend(Loop[] loops, float[] made, float revs, float volume)
            {
                int k = 0;
                while (k < made.Length - 2 && revs > made[k + 1]) k++;
                float t = Mathf.Clamp01(Mathf.InverseLerp(Mathf.Log(made[k]), Mathf.Log(made[k + 1]), Mathf.Log(revs))) * Mathf.PI * 0.5f;
                for (int i = 0; i < loops.Length; i++)
                {
                    float share = i == k ? Mathf.Cos(t) : i == k + 1 ? Mathf.Sin(t) : 0;
                    loops[i].Set(volume * share, revs / made[i]);
                }
            }

            public void Update(Track track, in CarState car, Engine engine, float loud, float dt)
            {
                float speed = car.Speed, cover = car.Inside ? 1 : TrackMesh.Cover(track, car.pose.lane, track.Wrap(car.pose.progress));
                closed = CarView.Damp(closed, cover, 9f, dt);
                float dead = car.stall > 0 ? 0.55f : 1;
                float volume = loud * dead * (0.26f + 0.10f * Mathf.Clamp01(engine.Revs / EngineSound.Limit));
                Blend(pull, EngineSound.Revs, engine.Revs, volume * Mathf.Sqrt(engine.Load) * (1 - 0.25f * closed));
                Blend(coast, EngineSound.Coasting, engine.Revs, volume * Mathf.Sqrt(1 - engine.Load) * 0.62f);
                Blend(tunnel, EngineSound.Coasting, engine.Revs, volume * closed * (0.35f + 0.65f * engine.Load) * 1.1f);
                turbo.Set(loud * 0.060f * engine.Spool * engine.Spool, 0.45f + 0.75f * engine.Spool);

                burn = CarView.Damp(burn, car.boosting ? 1 : 0, car.boosting ? 14f : 5f, dt);
                burner.Set(loud * burn * (car.turbo ? 0.42f : 0.30f), (car.turbo ? 0.86f : 1.05f) + 0.2f * burn);

                // A wormhole winds up as it goes, and is gone at once at the end of it.
                deep = car.Inside ? CarView.Damp(deep, 1, 6f, dt) : CarView.Damp(deep, 0, 16f, dt);
                warp.Set(loud * deep * 0.55f, 0.8f + 0.5f * Mathf.Clamp01(1 - car.wormhole / Wormholes.InsideTime) * deep);

                // Louder and lower the further the tyres are past their limit.
                slide = CarView.Damp(slide, Mathf.Clamp01(car.Slide * 1.15f - 0.08f) * Mathf.Clamp01(speed / 25f), 14f, dt);
                squeal.Set(loud * slide * 0.30f, 1.12f - 0.24f * slide + 0.16f * Mathf.Clamp01(speed / Car.TopSpeed));
                grind = CarView.Damp(grind, car.scraping ? Mathf.Clamp01(speed / 40f) : 0, 18f, dt);
                scrape.Set(loud * grind * 0.42f, 0.75f + 0.4f * Mathf.Clamp01(speed / Car.TopSpeed));
                track.Walls(car.pose.lane, car.pose.progress, car.pose.x, out float left, out float right, out _, out _);
                bool on = !car.airborne && !car.Inside && Mathf.Min(car.pose.x - left, right - car.pose.x) < Car.HalfWidth + 0.5f;
                bumpy = CarView.Damp(bumpy, on ? Mathf.Clamp01(speed / 20f) : 0, 25f, dt);
                kerb.Set(loud * bumpy * 0.34f, Mathf.Clamp(speed / Synth.KerbSpeed, 0.3f, 2.4f));
            }
        }

        // ---- One-shots ------------------------------------------------------------------------------------

        void Shot(Noise noise, float volume, float pan = 0, float vary = 0, float pitch = 1)
        {
            var clip = SoundBank.Get(noise);
            if (clip == null || volume < 0.01f) return;
            var source = shots[nextShot++ % shots.Length];
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            source.pitch = pitch * (1 + Random.Range(-vary, vary));
            source.panStereo = Mathf.Clamp(pan, -1, 1);
            source.Play();
        }

        /// <summary>Did this car just change up under power? Its exhaust spits when it does.</summary>
        public bool Shifted(int car) => shifted[car];

        public void Crash(int player, float strength)
        {
            Shot(Noise.Crash, 0.30f + 0.6f * Mathf.Clamp01(strength), 0, 0.08f);
            duck = Mathf.Max(duck, 0.4f * Mathf.Clamp01(strength));
        }
        public void Bump(int player, float strength) => Shot(Noise.Bump, 0.25f + 0.55f * Mathf.Clamp01(strength), 0, 0.12f);
        public void Land(int player, float strength) => Shot(Noise.Land, 0.30f + 0.6f * Mathf.Clamp01(strength), 0, 0.06f);
        public void Boost(int player) => Shot(Noise.Boost, 0.5f, 0, 0.04f);
        /// <summary>A drift has saved up a slingshot of this size: a note higher each time.</summary>
        public void Charged(int player, int level) => Shot(Noise.Charge, 0.34f + 0.05f * level, 0, 0, level == 1 ? 1 : level == 2 ? 1.26f : 1.5f);
        /// <summary>A slingshot let go.</summary>
        public void Sling(int player, int size)
        {
            if (size < Car.ChargeLevels) Shot(Noise.Boost, 0.30f + 0.14f * size, 0, 0.03f, 1.25f - 0.13f * size);
            else Shot(Noise.BigBoost, 0.6f, 0, 0.03f, 1.12f);
        }

        /// <summary>A player used what they held. All but the turbo are heard by everyone near, through Happened.</summary>
        public void Used(int player, Item item)
        {
            if (item == Item.Turbo) Shot(Noise.BigBoost, 0.7f);
        }

        /// <summary>
        /// A player has gone into a wormhole, or come out. They hear the way in like everyone near it does, but by the time
        /// they are out their ears are still in there.
        /// </summary>
        public void Warp(int player, bool into)
        {
            if (!into) Shot(Noise.WarpOut, 0.85f);
            duck = Mathf.Max(duck, 0.7f);
        }

        /// <param name="volume">How near it was, 0 to 1.</param>
        public void Happened(Happening what, float volume, float pan)
        {
            volume *= volume;
            switch (what)
            {
                case Happening.Box: Shot(Noise.Box, 0.55f * volume, pan, 0.03f); break;
                case Happening.Launch: Shot(Noise.Launch, 0.85f * volume, pan, 0.04f); break;
                case Happening.Drop: Shot(Noise.Mine, 0.7f * volume, pan); break;
                case Happening.Pulse: Shot(Noise.Pulse, 0.95f * volume, pan * 0.5f); break;
                case Happening.Bang: Shot(Noise.Bang, volume, pan * 0.6f, 0.07f); break;
                case Happening.Block: Shot(Noise.Block, 0.85f * volume, pan); break;
                case Happening.PhaseOut: Shot(Noise.PhaseOut, 0.6f * volume, pan); break;
                case Happening.PhaseIn: Shot(Noise.PhaseIn, 0.4f * volume, pan); break;
                case Happening.Portal: Shot(Noise.Portal, 0.6f * volume, pan); break;
                case Happening.WarpIn: Shot(Noise.WarpIn, 0.75f * volume, pan * 0.5f); break;
                case Happening.WarpOut: Shot(Noise.WarpOut, 0.8f * volume, pan * 0.6f); break;
            }
            if (what == Happening.Bang || what == Happening.Pulse) duck = Mathf.Max(duck, volume);
        }

        /// <summary>A player crossed the line.</summary>
        public void Lap(int player, bool finished, bool final, bool won)
        {
            cheer = finished ? 1f : Mathf.Max(cheer, 0.6f);
            Shot(finished ? won ? Noise.Won : Noise.Lost : final ? Noise.FinalLap : Noise.Lap, finished ? 0.8f : 0.6f, 0);
            if (finished || final) duck = 1;
            lastLap |= final;
        }

        /// <summary>Back to the grid.</summary>
        public void Reset()
        {
            foreach (var e in engines) e.Reset();
            foreach (var c in cockpits) c?.Reset();
            for (int p = 0; p < Race.Players; p++)
                for (int i = 0; i < Race.CarCount; i++) gaps[p, i] = 0;
            duck = cheer = musicUp = 0;
            lastLap = false;
            music.Rewind();
        }

        // ---- The intro ------------------------------------------------------------------------------------

        /// <summary>What there is to hear before the countdown, from wherever the camera is: the circuit being built, quiet, and then everything.</summary>
        /// <param name="dt">In slow motion, less than has really passed.</param>
        public void Opening(Intro intro, RaceState state, CarView[] cars, Transform ear, float dt)
        {
            if (SoundBank.Collect() && dt > 0) dt = Mathf.Min(dt, 0.05f);
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            float master = Master, t = intro.Time, pace = Intro.Pace(t);
            foreach (var c in cockpits) c?.Silence();
            foreach (var e in intro.Heard)
            {
                bool player = e.car >= 0 && e.car < Race.Players;
                switch (e.what)
                {
                    case Intro.Cue.Wider: Shot(Noise.Pulse, 0.26f); Shot(Noise.PhaseIn, 0.22f, 0, 0, 0.6f); break;
                    case Intro.Cue.Gate: Shot(Noise.Portal, player ? 0.48f : 0.20f, e.pan); break;
                    case Intro.Cue.Burst: Shot(Noise.WarpOut, player ? 0.66f : 0.38f, e.pan, 0, player ? 0.7f : 1.1f); break;
                    case Intro.Cue.Land: Shot(Noise.Land, 0.85f * e.loud, e.pan, 0, 0.8f + 0.2f * pace); Shot(Noise.Land, 0.45f * e.loud, -e.pan, 0, 0.55f); break;
                    case Intro.Cue.Music:
                        Shot(Noise.Pulse, 0.45f);
                        Shot(Noise.Launch, 0.32f, 0, 0, 0.7f);
                        break;
                }
            }

            building.Set(t < Intro.Low + 0.5f ? 0.85f * master : 0);
            building.Keep(t);
            // Some wind, and people a long way off. They wake up when the music does.
            float quiet = Intro.Part(t, Intro.Low - 0.05f, Intro.Low + 0.15f), awake = Intro.Part(t, Intro.Music, Intro.Music + 0.5f);
            wind.Set((0.09f - 0.04f * awake) * quiet * master, 0.75f);
            crowd.Set((0.035f + 0.14f * awake) * quiet * master);
            rocket.Set(0);
            rush = duck = 0;
            cheer = 0.5f;

            for (int i = 0; i < engines.Length; i++)
            {
                Intro.Arrival a = intro.Cars[i];
                shifted[i] = false;
                if (dt > 0 && a.there) engines[i].Update(state.cars[i], false, t, i, dt);
                Vector3 to = cars[i].Middle - ear.position;
                float far = to.magnitude, pan = 0.7f * Vector3.Dot(to, ear.right) / Mathf.Max(far, 3f), near = a.there ? master / (1 + Mathf.Pow(far / 13f, 1.6f)) : 0;
                others[i].Set(near * (0.05f + 0.28f * Mathf.Clamp01(a.speed / 40f)) * (i == intro.Me ? 1.4f : 1), engines[i].Revs / EngineSound.Revs[3] * (0.45f + 0.55f * pace), pan);
                othersTyres[i].Set(near * 0.20f * state.cars[i].Slide, 0.8f + 0.3f * pace, pan);
            }

            float clear = t < Intro.Music + 2 ? 1 : Mathf.Clamp01((pace - 0.15f) / 0.8f);
            muffle.enabled = clear < 0.99f;
            muffle.cutoffFrequency = 500f + 17000f * clear * clear;
            music.Set(t < Intro.Music ? 0 : MusicLoud * (0.72f + 0.28f * clear) * Sfx.MusicVolume * (Time.timeScale > 0 ? 1 : MusicPaused));
            if (t < Intro.Music) tuned = false;
            else if (!tuned && SoundBank.Get(Noise.Music) != null)
            {
                // Three and a half bars in, so that its tune begins with the first of the players.
                music.Rewind(5.6f + t - Intro.Music);
                tuned = true;
                musicUp = 1;
            }
        }

        // ---- Every frame ----------------------------------------------------------------------------------

        /// <param name="shown">The players whose views are on this machine.</param>
        /// <param name="tune">Not before the intro: there the music comes in with a bang.</param>
        public void Update(Track track, RaceState state, bool[] shown, float dt, bool tune = true)
        {
            building.Set(0);
            muffle.enabled = false;
            if (SoundBank.Collect() && dt > 0) dt = Mathf.Min(dt, 0.05f); // one a frame, as each takes a moment
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            float master = Master, time = Time.unscaledTime, fastest = 0, near = 0;
            bool waiting = state.time <= 0.001f;

            for (int i = 0; i < engines.Length; i++) shifted[i] = dt > 0 && engines[i].Update(state.cars[i], waiting, time, i, dt);
            for (int p = 0; p < shown.Length; p++)
            {
                if (!shown[p]) continue;
                if (cockpits[p] == null) cockpits[p] = new Cockpit(host);
                CarState me = state.cars[p];
                cockpits[p].Update(track, me, engines[p], master, dt);
                if (shifted[p]) Shot(Noise.Shift, 0.34f, 0, 0.06f);
                if (engines[p].LiftedOff) Shot(Noise.BlowOff, 0.34f, 0, 0.08f);
                Slots(state, p, me, dt);
                Overtakes(track, state, p);
                fastest = Mathf.Max(fastest, me.Speed);
                if (me.Inside) continue; // too far away for the crowd
                float s = track.Wrap(me.pose.progress);
                if (s > track.Length * 0.5f) s -= track.Length;
                near = Mathf.Max(near, 1 - Mathf.Clamp01(Mathf.Max(TrackMesh.StandsFrom - s, s - TrackMesh.StandsTo) / 170f));
            }
            for (int i = 0; i < others.Length; i++) Other(track, state, shown, i, master, dt);
            Rockets(track, state, shown, master);

            rush = CarView.Damp(rush, Mathf.Clamp01(fastest / Car.BoostSpeed), 6f, dt);
            wind.Set(rush * rush * 0.40f * master, 0.75f + 0.65f * rush);
            cheer = Mathf.MoveTowards(cheer, waiting ? 0.5f : 0, dt * 0.16f);
            crowd.Set(near * near * (0.16f + 0.34f * cheer) * master, 1 + 0.05f * cheer);

            // The music steps back for the big moments, and picks up the pace on the last lap.
            duck = Mathf.MoveTowards(duck, 0, dt * 0.9f);
            if (SoundBank.Get(Noise.Music) != null) musicUp = tune ? Mathf.MoveTowards(musicUp, 1, dt * 0.7f) : 0;
            music.Set(MusicLoud * musicUp * (1 - 0.6f * Mathf.Clamp01(duck)) * Sfx.MusicVolume * (Time.timeScale > 0 ? 1 : MusicPaused), lastLap ? 1.06f : 1f);
        }

        /// <summary>How loud something at a place on the track is to whoever is listening, and from which side.</summary>
        float Hear(Track track, RaceState state, bool[] shown, int lane, float s, float x, float reach, out float pan, out int who, out float gap)
        {
            float loudest = 0;
            pan = gap = 0;
            who = -1;
            for (int p = 0; p < shown.Length; p++)
            {
                if (!shown[p] || state.cars[p].Inside) continue;
                CarPose me = state.cars[p].pose;
                float along = track.Gap(me.progress, s), across = x - me.x + (lane != me.lane ? 18f : 0);
                float away = Mathf.Sqrt(along * along + across * across), loud = 1 - Mathf.Clamp01((away - 3.5f) / reach);
                if (loud <= loudest) continue;
                loudest = loud;
                who = p;
                gap = along;
                pan = Mathf.Clamp(0.8f * (x - me.x) / Mathf.Max(away, 3.5f), -1, 1);
            }
            return loudest * loudest;
        }

        /// <summary>A car that no one here is driving.</summary>
        void Other(Track track, RaceState state, bool[] shown, int i, float master, float dt)
        {
            CarState car = state.cars[i];
            float loud = 0, pan = 0, doppler = 1;
            if ((i >= shown.Length || !shown[i]) && !car.Inside)
            {
                loud = Hear(track, state, shown, car.pose.lane, car.pose.progress, car.pose.x, 95f, out pan, out int who, out float gap);
                if (who >= 0) doppler = 340f / (340f + 0.8f * (car.along - state.cars[who].along) * Mathf.Clamp(gap / 5f, -1, 1));
            }
            Engine engine = engines[i];
            others[i].Set(loud * 0.30f * (0.5f + 0.5f * engine.Load) * (car.stall > 0 ? 0.3f : 1) * master, engine.Revs / EngineSound.Revs[3] * doppler, pan);
            othersTyres[i].Set(loud * 0.20f * car.Slide * master, 1.08f * doppler, pan);
        }

        /// <summary>The whoosh of a car going by, or of being gone by.</summary>
        void Overtakes(Track track, RaceState state, int player)
        {
            CarState me = state.cars[player];
            for (int i = 0; i < Race.CarCount; i++)
            {
                if (i == player) continue;
                CarState car = state.cars[i];
                float gap = track.Gap(me.pose.progress, car.pose.progress), was = gaps[player, i], quick = Mathf.Abs(car.along - me.along);
                gaps[player, i] = gap;
                if (gap * was >= 0 || Mathf.Abs(gap) > 12f || Mathf.Abs(was) > 12f || quick < 7f || car.pose.lane != me.pose.lane || car.Inside || me.Inside) continue;
                Shot(Noise.PassBy, Mathf.Clamp01(quick / 45f) * 0.7f, Mathf.Sign(car.pose.x - me.pose.x) * 0.75f, 0.1f);
            }
        }

        void Rockets(Track track, RaceState state, bool[] shown, float master)
        {
            float loudest = 0, side = 0, pitch = 1;
            foreach (var r in state.seekers)
            {
                if (!r.live) continue;
                float loud = Hear(track, state, shown, r.lane, r.s, r.x, 150f, out float pan, out int who, out float gap);
                if (loud <= loudest) continue;
                loudest = loud;
                side = pan;
                pitch = 340f / (340f + (r.speed - state.cars[who].along) * Mathf.Clamp(gap / 8f, -1, 1));
            }
            rocket.Set(loudest * 0.6f * master, pitch, side);
        }

        /// <summary>The item slots: ticking while one draws, a bell when it stops, a click for scrolling, and beeps for a rocket on the way.</summary>
        void Slots(RaceState state, int player, in CarState car, float dt)
        {
            Cockpit c = cockpits[player];
            PlayerState now = state.players[player];
            for (int i = 0; i < Items.Slots; i++)
            {
                Slot slot = state.SlotOf(player, i);
                if (slot.roulette > 0 && Mathf.Floor(RaceHud.Spun(slot.roulette)) != Mathf.Floor(RaceHud.Spun(c.roulette[i]))) Shot(Noise.Tick, 0.30f);
                if (slot.Ready && c.roulette[i] > 0) Shot(Noise.Ready, 0.45f);
                c.roulette[i] = slot.roulette;
            }
            if (now.chosen != c.chosen && now.uses == c.uses) Shot(Noise.Tick, 0.45f, 0, 0, 1.3f); // using one moves on by itself, silently
            c.chosen = now.chosen;
            c.uses = now.uses;

            c.beep -= dt;
            if (now.threat > 0 && c.beep <= 0)
            {
                c.beep = Mathf.Lerp(0.40f, 0.085f, now.threat);
                Shot(Noise.Warning, 0.26f + 0.2f * now.threat);
            }

            if (car.shield > 0 && c.shield <= 0) Shot(Noise.ShieldUp, 0.55f);
            if (car.shield <= 0 && c.shield > 0 && c.shield < 0.3f) Shot(Noise.ShieldDown, 0.4f); // ran out, rather than took a hit
            c.shield = car.shield;
        }
    }
}
