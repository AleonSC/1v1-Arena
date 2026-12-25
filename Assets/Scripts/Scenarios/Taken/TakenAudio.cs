using Abduction.Sim;
using UnityEngine;

namespace Abduction
{
    /// <summary>
    /// The sound of the farm. Each machine makes its own from the state. Split screen has two pairs of ears and one pair of
    /// speakers, so how far away and from which side a thing is heard is worked out here.
    /// </summary>
    public sealed class TakenAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly FarmNoise noise;

            public Loop(GameObject host, FarmNoise noise) { this.noise = noise; source = Source(host, true); }
            public bool Ready => source.clip != null || (source.clip = TakenSounds.Get(noise)) != null;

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

        struct Ear { public bool Farmer, Deaf; public Vector3 At; public float Yaw, Side; }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop night, chase, crickets, engine, beam, breath;
        readonly Loop[] rackets;
        readonly AudioSource[] shots = new AudioSource[18];
        readonly Ear[] ears = new Ear[2];
        int earCount, nextShot, foot;
        bool musicOn;
        float hot, duck, heart, lastTick = 99f, pulls, hum;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public TakenAudio(GameObject host)
        {
            TakenSounds.Prepare();
            night = new Loop(host, FarmNoise.Night); chase = new Loop(host, FarmNoise.Chase); crickets = new Loop(host, FarmNoise.Crickets);
            engine = new Loop(host, FarmNoise.Engine); beam = new Loop(host, FarmNoise.Beam); breath = new Loop(host, FarmNoise.Breath);
            rackets = new[] { new Loop(host, FarmNoise.Radio), new Loop(host, FarmNoise.Tractor), new Loop(host, FarmNoise.Tv) }; // in the order of Racket
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        // ---------------------------------------------------------------- hearing

        /// <summary>How loud something is, and from which side, for whoever hears it best.</summary>
        float Hear(Vector3 at, float reach, out float pan)
        {
            float best = 0f;
            pan = 0f;
            for (int i = 0; i < earCount; i++)
            {
                var to = at - ears[i].At;
                float d = to.magnitude, v = 1f / (1f + d * d / (reach * reach)) * (ears[i].Deaf ? 0.6f : 1f);
                if (v <= best) continue;
                best = v;
                var flat = new Vector2(to.x, to.z);
                float side = flat.magnitude < 0.4f ? 0f : Mathf.Sin(Mathf.DeltaAngle(ears[i].Yaw, TakenSim.Bearing(flat)) * Mathf.Deg2Rad) * 0.7f * Mathf.Clamp01(flat.magnitude / 3f);
                pan = Mathf.Clamp(side + ears[i].Side, -1f, 1f);
            }
            return best;
        }

        void Shot(FarmNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.04f)
        {
            var clip = TakenSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        void At(FarmNoise n, Vector2 at, float volume, float reach = 7f, float pitch = 1f) => Shot(n, volume * Hear(new Vector3(at.x, 1f, at.y), reach, out float pan), pan, pitch);

        /// <summary>Something only one of them hears: straight to their own ears.</summary>
        void Own(bool farmer, FarmNoise n, float volume, float pitch = 1f)
        {
            for (int i = 0; i < earCount; i++) if (ears[i].Farmer == farmer) Shot(n, volume, ears[i].Side, pitch, 0f);
        }

        // ---------------------------------------------------------------- things that happen

        public void React(TakenState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What);
            switch (m.Kind)
            {
                case Happening.Ripped: At(FarmNoise.Rip, m.At, 1f, 16f); At(FarmNoise.Gulp, m.At, 0.7f, 14f, 0.8f); duck = 0.5f; break;
                case Happening.Taken:
                    At(FarmNoise.Gulp, m.At, 0.95f, 14f);
                    if (n >= Farm.Roofs.Length + Farm.Hideouts.Length) { At(FarmNoise.Bawl, m.At, 0.8f, 16f, Random.Range(0.92f, 1.1f)); Own(false, FarmNoise.Tag, 0.4f, 0.8f); }
                    break;
                case Happening.Cow: At(FarmNoise.Moo1 + n % 2, m.At, 0.5f, 9f, 0.92f + 0.05f * (n % 4)); break;
                case Happening.Tagged: Own(true, FarmNoise.Tag, 0.9f); Own(false, FarmNoise.Tag, 0.7f); break;
                case Happening.Spilled: At(FarmNoise.Tumble, m.At, 1f, 9f); Own(false, FarmNoise.Tag, 0.7f); break;
                case Happening.NoRoom: Own(false, FarmNoise.No, 0.5f); break;
                case Happening.LowPower: Own(false, FarmNoise.Weak, 0.6f); break;
                case Happening.Landing: At(FarmNoise.Descend, m.At, 1f, 26f); duck = 0.4f; break;
                case Happening.Landed: At(FarmNoise.Landed, m.At, 1f, 22f); duck = 0.8f; break;

                case Happening.Step: At(FarmNoise.Step1 + foot++ % 3, m.At, n == 1 ? 0.12f : n == 2 ? 0.7f : 0.42f, 4.5f); break;
                case Happening.Rustle: At(FarmNoise.Rustle1 + foot++ % 2, m.At, n == 1 ? 0.18f : 0.6f, 5.5f); break;
                case Happening.HideIn: At(FarmNoise.Hide, m.At, 0.6f, 5f); break;
                case Happening.HideOut: At(FarmNoise.Hide, m.At, 0.6f, 5f, 1.25f); break;
                case Happening.GotGun: At(FarmNoise.Pump, m.At, 0.8f, 6f); break;
                case Happening.Shot: At(FarmNoise.Shot, m.At, 1f, 40f); duck = 0.9f; break;
                case Happening.Click: Own(true, FarmNoise.Click, 0.6f); break;
                case Happening.NoiseSet: At(FarmNoise.Knob, m.At, 0.6f, 4f); break;
                case Happening.NoiseOff: At(FarmNoise.Knob, m.At, 0.5f, 7f, 0.8f); break;
                case Happening.Wiring: At(FarmNoise.Zap, m.At, 0.9f, 18f, Random.Range(0.85f, 1.2f)); break;
                case Happening.Struggle: At(FarmNoise.Tug, m.At, 0.7f, 6f, 0.9f + 0.35f * m.What); break;
                case Happening.Free: At(FarmNoise.Free, m.At, 1f, 9f); At(FarmNoise.Shriek, m.At, 0.6f, 9f, 1.2f); break;
                case Happening.Tumble: At(FarmNoise.Tumble, m.At, 0.8f, 6f); break;

                case Happening.AlienStep: if (n == 1) At(FarmNoise.Rustle1 + foot++ % 2, m.At, 0.6f, 6f, 0.8f); else At(FarmNoise.Claw1 + foot++ % 2, m.At, 0.55f, 5.5f); break;
                case Happening.Leap: At(FarmNoise.Leap, m.At, 0.9f, 9f); break;
                case Happening.Stumble: At(FarmNoise.Tumble, m.At, 0.7f, 7f, 0.85f); break;
                case Happening.Ray: At(FarmNoise.Ray, m.At, 0.85f, 10f); break;
                case Happening.RayHit: At(FarmNoise.RayHit, m.At, 1f, 9f); duck = 0.4f; break;
                case Happening.RayMiss: At(FarmNoise.Fizz, m.At, 0.6f, 7f); break;
                case Happening.Pulse: At(FarmNoise.Pulse, m.At, 0.85f, 14f); break;
                case Happening.Searching: At(FarmNoise.Search, m.At, 0.8f, 7f); break;
                case Happening.Empty: At(FarmNoise.Empty, m.At, 0.7f, 6f); break;
                case Happening.Found: case Happening.Grabbed: Shot(FarmNoise.Grab, 1f); duck = 1f; break;
                case Happening.Dazzled: At(FarmNoise.Shriek, m.At, 0.9f, 11f); break;
                case Happening.Downed: At(FarmNoise.Fall, m.At, 1f, 14f); break;
                case Happening.Startled: if (n < 0) At(FarmNoise.Shriek, m.At, 0.8f, 9f, 1.15f); else At(FarmNoise.Bawl, m.At, 0.8f, 14f, 0.85f); break;
                case Happening.Tracker: At(FarmNoise.Call, m.At, 0.5f, 7f); Own(false, FarmNoise.Call, 0.45f); break;
                case Happening.Heard: Own(false, FarmNoise.Ear, 0.25f + 0.4f * m.What); break;
                case Happening.NotYet: Own(false, FarmNoise.No, 0.35f); break;

                case Happening.Abducted: Shot(FarmNoise.Aboard, 1f); duck = 1f; break;
                case Happening.Stolen: Shot(FarmNoise.Away, 1f); duck = 1f; break;
                case Happening.Dawn: Shot(FarmNoise.Rooster, 0.95f); duck = 1f; break;
            }
        }

        // ---------------------------------------------------------------- what goes on all the time

        public void Update(TakenState s, TakenEye[] eyes, Vector3 ship, float over, float dt)
        {
            TakenSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;

            earCount = 0;
            bool shared = GameManager.ViewportFor(0).HasValue && GameManager.ViewportFor(1).HasValue;
            for (int p = 0; p < 2; p++)
            {
                if (!GameManager.ViewportFor(p).HasValue) continue;
                bool farmer = p != s.Pilot, up = !farmer && s.Flying && s.Outcome == 0;
                ears[earCount++] = new Ear
                {
                    Farmer = farmer, Deaf = farmer && s.Farmer.Hidden >= 0,
                    // The pilot listens from the ship, more or less, and not from behind it.
                    At = up ? Vector3.Lerp(new Vector3(s.Ship.At.x, 6f, s.Ship.At.y), eyes[p].At, 0.2f) : eyes[p].At,
                    Yaw = eyes[p].Turn.eulerAngles.y, Side = shared ? (p == 0 ? -0.45f : 0.45f) : 0f,
                };
            }

            bool still = s.Pace <= 0f || s.Outcome != 0;
            float master = still ? 0f : Master, go = dt * Mathf.Min(1f, s.Pace);

            // How frightened the farmer has reason to be: of what's overhead, or of what's behind them.
            var f = s.Farmer;
            float near = s.Alien.Out && s.Alien.Down <= 0f ? Mathf.Clamp01(1.15f - (s.Alien.At - f.At).magnitude / 13f) : s.Flying ? 0.75f * Mathf.Clamp01(1.1f - (s.Ship.At - f.At).magnitude / 13f) : 0f;
            float fear = f.Held ? 1f : Mathf.Max(near, f.Safe > 0f || f.Stun > 0f ? 0.8f : 0f);
            float hunt = s.Alien.Carrying ? 1f : f.Shown > 0f || f.Safe > 0f || f.Stun > 0f ? 0.8f : near * (f.Hidden >= 0 ? 0.35f : 0.7f);
            heart -= go;
            if (fear > 0.12f && heart <= 0f && !still)
            {
                heart = Mathf.Lerp(0.95f, 0.40f, fear);
                Own(true, FarmNoise.Heart, 0.15f + 0.7f * fear * (f.Hidden >= 0 ? 1.15f : 0.9f), 0.92f + 0.14f * fear);
            }
            if (s.Clock < 10f && !still && Mathf.CeilToInt(s.Clock) != Mathf.CeilToInt(lastTick)) Shot(FarmNoise.Tick, 0.6f, 0f, s.Clock < 5f ? 1.25f : 1f, 0f);
            lastTick = s.Clock;

            float quiet = s.Flying ? 0.35f + 0.65f * Mathf.Clamp01(((s.Ship.At - f.At).magnitude - 6f) / 16f) : 1f; // they know when to keep still
            crickets.Set(0.34f * quiet * (still ? s.Outcome == 3 ? 0.3f * Master : 0f : master));
            bool air = s.Flying || s.Outcome != 0;
            hum = Mathf.MoveTowards(hum, air ? 1f : 0.13f, dt * 0.7f);
            pulls = Mathf.MoveTowards(pulls, s.Ship.Beam && s.Ship.State == ShipPhase.Flying || s.Outcome == 1 && over < 2.1f ? 1f : 0f, dt * 6f);
            float sounds = s.Pace <= 0f ? 0f : Master, heard = Hear(ship + Vector3.up * 2f, 13f, out float pan);
            engine.Set(0.75f * hum * heard * sounds, (0.72f + 0.28f * hum) * (1f + 0.012f * s.Ship.Going.magnitude) * (s.Outcome == 2 ? 1f + 0.16f * Mathf.Sin(over * 5f) : 1f), pan);
            heard = Hear(new Vector3(ship.x, 2f, ship.z), 9f, out pan);
            beam.Set(0.7f * pulls * heard * sounds, 0.94f + 0.18f * s.Ship.Lift, pan);
            for (int i = 0; i < rackets.Length; i++)
            {
                heard = s.Loud(i) ? Hear(new Vector3(Farm.Rackets[i].x, 1f, Farm.Rackets[i].y), i == 1 ? 14f : 10f, out pan) : 0f;
                rackets[i].Set(0.8f * heard * master, 1f, pan);
            }
            float blown = 0f, side = 0f;
            for (int i = 0; i < earCount; i++) if (ears[i].Farmer) { blown = Mathf.Max(0.42f * Mathf.InverseLerp(0.75f, 0.1f, f.Breath), f.Held ? 0.4f : f.Hidden >= 0 ? 0.10f * near : 0f); side = ears[i].Side; }
            breath.Set(blown * master, 0.85f + 0.3f * (1f - f.Breath), side);

            Music(s, dt, hunt);
        }

        /// <summary>Both layers run together; how bad things are decides how much of the second is heard.</summary>
        void Music(TakenState s, float dt, float bad)
        {
            if (!musicOn && night.Ready && chase.Ready)
            {
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                night.StartAt(when); chase.StartAt(when);
            }
            if (!musicOn) return;
            float want = s.Outcome != 0 || s.Pace <= 0f && s.Time > 0f ? 0f : s.Clock < 25f ? Mathf.Max(0.75f, bad) : bad;
            hot = Mathf.MoveTowards(hot, want, dt * (want > hot ? 1.8f : 0.25f));
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.45f);
            float v = 0.40f * (1f - 0.8f * duck) * (s.Outcome != 0 ? 0.3f : 1f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            night.Volume(v * Mathf.Lerp(0.95f, 0.5f, hot));
            chase.Volume(v * hot);
        }
    }
}
