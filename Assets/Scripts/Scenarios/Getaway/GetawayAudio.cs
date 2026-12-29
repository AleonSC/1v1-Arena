using Pursuit.Sim;
using Racing;
using Racing.Procedural;
using UnityEngine;
using City = Pursuit.Sim.City; // Apex Rush has a City of its own

namespace Pursuit
{
    /// <summary>
    /// The sound of the chase. Each machine makes its own from the state: engines, tyres and nitro are those of Apex Rush, the
    /// rest is CitySynth's. Split screen has two pairs of ears and one pair of speakers, so how far away and from which side a
    /// thing is heard is worked out here.
    /// </summary>
    public sealed class GetawayAudio
    {
        const int Cop = Rules.Cop, Robber = Rules.Robber;
        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        /// <summary>A sound that goes on for as long as it's wanted. Silent ones are stopped, so they cost nothing.</summary>
        sealed class Loop
        {
            readonly AudioSource source;
            readonly System.Func<AudioClip> clip;

            public Loop(GameObject host, CityNoise noise) { source = Source(host, true); clip = () => GetawaySounds.Get(noise); }
            public Loop(GameObject host, Noise noise) { source = Source(host, true); clip = () => SoundBank.Get(noise); }
            public bool Ready => source.clip != null || (source.clip = clip()) != null;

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

        /// <summary>An engine and its gears. The simulation knows nothing of them; they are only there to be heard.</summary>
        sealed class Motor
        {
            static readonly float[] gears = { 11f, 19f, 28f, 38f, 60f }; // top speed in each, metres per second
            readonly Loop[] pull = new Loop[EngineSound.Revs.Length], coast = new Loop[EngineSound.Coasting.Length];
            readonly Loop squeal, burner;
            readonly float low;
            float revs = EngineSound.Idle, load, slide, burn, shifting;
            int gear;
            public bool Shifted { get; private set; }

            public Motor(GameObject host, float low)
            {
                this.low = low;
                for (int i = 0; i < pull.Length; i++) pull[i] = new Loop(host, Noise.Pull0 + i);
                for (int i = 0; i < coast.Length; i++) coast[i] = new Loop(host, Noise.Coast0 + i);
                squeal = new Loop(host, Noise.Squeal); burner = new Loop(host, Noise.Afterburner);
            }

            /// <summary>Plays the two recordings on either side of the revs, sped up or down to meet at them.</summary>
            static void Blend(Loop[] loops, float[] made, float revs, float tune, float volume, float pan)
            {
                int k = 0;
                while (k < made.Length - 2 && revs > made[k + 1]) k++;
                float t = Mathf.Clamp01(Mathf.InverseLerp(Mathf.Log(made[k]), Mathf.Log(made[k + 1]), Mathf.Log(revs))) * Mathf.PI * 0.5f;
                for (int i = 0; i < loops.Length; i++) loops[i].Set(volume * (i == k ? Mathf.Cos(t) : i == k + 1 ? Mathf.Sin(t) : 0f), revs / made[i] * tune, pan);
            }

            public void Update(in GetawayState.Ride r, bool waiting, float clock, float volume, float pan, float dt)
            {
                float speed = Mathf.Abs(r.Forward), gas = r.Dead > 0f || r.Wet > 0f ? 0f : r.Boosting ? 1f : r.Throttle;
                if (waiting) gas = Mathf.Clamp01(Mathf.Sin(clock * 2.3f / low + low * 9f) * 3f - 1.5f); // blipping it before the start
                shifting -= dt;
                Shifted = false;
                if (shifting <= 0f && gear < gears.Length - 1 && speed > gears[gear] * 0.97f) { gear++; shifting = 0.12f; Shifted = gas > 0.3f; }
                else if (shifting <= 0f && gear > 0 && speed < gears[gear - 1] * 0.80f) { gear--; shifting = 0.12f; }
                float want = EngineSound.Limit * 0.86f * speed / gears[gear];
                if (gear == 0) want = Mathf.Max(want, Mathf.Lerp(EngineSound.Idle, waiting ? 5200f : 4300f, gas));
                if (r.Flying || r.Slide > 0.3f) want *= 1f + 0.10f * gas;
                if (r.Dead > 0f) want = 500f + 500f * Mathf.PerlinNoise(clock * 8f, 2f);
                revs = Mathf.Lerp(revs, Mathf.Clamp(want, 500f, EngineSound.Limit), 1f - Mathf.Exp(-(want > revs ? 11f : 15f) * dt));
                load = Mathf.Lerp(load, shifting > 0f ? 0.1f : gas, 1f - Mathf.Exp(-18f * dt));
                slide = Mathf.Lerp(slide, r.Flying || r.Wet > 0f ? 0f : Mathf.Max(r.Slide, r.Slip > 0f ? 0.9f : 0f) * Mathf.Clamp01(r.Speed / 10f), 1f - Mathf.Exp(-14f * dt));
                burn = Mathf.MoveTowards(burn, r.Boosting ? 1f : 0f, dt * 6f);
                float dead = r.Wet > 0f ? 0f : r.Dead > 0f ? 0.4f : 1f;
                Blend(pull, EngineSound.Revs, revs, low, volume * dead * (0.22f + 0.42f * load), pan);
                Blend(coast, EngineSound.Coasting, revs, low, volume * dead * 0.20f * (1f - load), pan);
                squeal.Set(volume * 0.55f * slide, 0.86f + 0.16f * Mathf.Clamp01(r.Speed / 30f), pan);
                burner.Set(volume * 0.65f * burn, 1f, pan);
            }
        }

        struct Ear { public int Car; public Vector3 At; public float Yaw, Side; }

        readonly Loop cruise, chase, siren, yelp, chopper, rain, alarm, wind;
        readonly Motor[] motors;
        readonly AudioSource[] shots = new AudioSource[20];
        readonly Ear[] ears = new Ear[2];
        readonly bool[,] ready = new bool[2, 3];
        int earCount, nextShot;
        bool musicOn;
        float hot, duck, lastTick = 99f, ringing, wail, beep, clock;
        Vector2 bell;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public GetawayAudio(GameObject host)
        {
            SoundBank.Prepare();
            GetawaySounds.Prepare();
            cruise = new Loop(host, CityNoise.Cruise); chase = new Loop(host, CityNoise.Chase);
            siren = new Loop(host, CityNoise.Siren); yelp = new Loop(host, CityNoise.Yelp); chopper = new Loop(host, CityNoise.Chopper); rain = new Loop(host, CityNoise.Rain); alarm = new Loop(host, CityNoise.Alarm);
            wind = new Loop(host, Noise.Wind);
            motors = new[] { new Motor(host, 0.80f), new Motor(host, 1.02f) }; // a big V8, and something that has been worked on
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
                float v = 1f / (1f + to.sqrMagnitude / (reach * reach));
                if (v <= best) continue;
                best = v;
                var flat = new Vector2(to.x, to.z);
                float side = flat.magnitude < 0.4f ? 0f : Mathf.Sin(Mathf.Atan2(flat.x, flat.y) - ears[i].Yaw) * 0.7f * Mathf.Clamp01(flat.magnitude / 12f);
                pan = Mathf.Clamp(side + ears[i].Side, -1f, 1f);
            }
            return best;
        }

        void Shot(AudioClip clip, float volume, float pan, float pitch, float vary)
        {
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        void At(CityNoise n, Vector2 at, float volume, float reach = 24f, float pitch = 1f) => Shot(GetawaySounds.Get(n), volume * Hear(new Vector3(at.x, 1f, at.y), reach, out float pan), pan, pitch, 0.05f);
        void At(Noise n, Vector2 at, float volume, float reach = 24f, float pitch = 1f) => Shot(SoundBank.Get(n), volume * Hear(new Vector3(at.x, 1f, at.y), reach, out float pan), pan, pitch, 0.05f);

        /// <summary>Something only one of them hears: straight to their own ears.</summary>
        void Own(int car, CityNoise n, float volume, float pitch = 1f)
        {
            for (int i = 0; i < earCount; i++) if (ears[i].Car == car) Shot(GetawaySounds.Get(n), volume, ears[i].Side, pitch, 0f);
        }

        // ---------------------------------------------------------------- things that happen

        public void React(GetawayState s, Moment m)
        {
            float hard = Mathf.Clamp01(m.What / 16f);
            bool player = m.Who >= 0 && m.Who < 2;
            switch (m.Kind)
            {
                case Happening.Crash: if (m.What > 8f) At(Noise.Crash, m.At, 0.35f + 0.6f * hard, player ? 26f : 14f); else At(Noise.Bump, m.At, 0.25f + 0.5f * hard, player ? 20f : 10f); break;
                case Happening.Ram: At(CityNoise.Ram, m.At, 0.45f + 0.55f * hard, 40f, 1.1f - 0.2f * hard); if (m.What > 9f) At(CityNoise.Glass, m.At, 0.5f, 30f); break;
                case Happening.Smash:
                {
                    int i = Mathf.RoundToInt(m.What);
                    var what = i >= 0 && i < City.Props.Length ? City.Props[i].What : Thing.Cone;
                    float v = player ? 0.75f : 0.4f;
                    switch (what)
                    {
                        case Thing.Lamp: case Thing.Signal: At(CityNoise.Clang, m.At, v); At(CityNoise.Glass, m.At, v * 0.6f); break;
                        case Thing.Hydrant: At(CityNoise.Clang, m.At, v, 24f, 1.4f); At(CityNoise.Gas, m.At, v * 0.7f, 20f, 1.3f); break;
                        case Thing.BusStop: case Thing.Phone: case Thing.Kiosk: At(CityNoise.Glass, m.At, v * 1.1f); At(Noise.Bump, m.At, v); break;
                        case Thing.Bench: case Thing.Table: case Thing.Crates: case Thing.Fruit: case Thing.Barrier: At(CityNoise.Wood, m.At, v); break;
                        case Thing.Cone: At(Noise.Bump, m.At, v * 0.4f, 14f, 1.8f); break;
                        default: At(CityNoise.Clang, m.At, v * 0.7f, 20f, 1.7f); break;
                    }
                    break;
                }
                case Happening.Land: At(Noise.Land, m.At, Mathf.Clamp01(m.What * 0.09f)); break;
                case Happening.Splash: At(CityNoise.Splash, m.At, 1f, 34f); break;
                case Happening.NearMiss: if (player) At(Noise.PassBy, m.At, 0.55f, 16f); At(CityNoise.Horn1 + (m.Who & 1), m.At, 0.4f, 18f); break;
                case Happening.Honk: At(CityNoise.Horn1 + Mathf.RoundToInt(m.What) % 2, m.At, 0.55f, 18f, 0.9f + 0.05f * (m.Who % 5)); break;
                case Happening.Nitro: At(Noise.Boost, m.At, 0.75f, 26f); break;
                case Happening.Dead: At(Noise.Crash, m.At, 0.9f, 30f, 0.8f); At(CityNoise.Gas, m.At, 0.8f, 20f, 0.8f); break;
                case Happening.Alive: Own(m.Who, CityNoise.Ready, 0.8f); break;

                case Happening.SpikesOut: At(CityNoise.Poof, m.At, 0.6f, 30f, 1.4f); break;
                case Happening.SpikesDown: At(CityNoise.Rattle, m.At, 0.9f, 28f); break;
                case Happening.Popped: At(CityNoise.Pop, m.At, 1f, 34f); break;
                case Happening.BlockSet: Own(Cop, CityNoise.Radio, 0.8f); At(Noise.Squeal, m.At, 0.4f, 30f); break;
                case Happening.BlockHit: At(CityNoise.Wood, m.At, 1f, 34f, 0.8f); At(CityNoise.Ram, m.At, 0.8f, 34f); break;
                case Happening.HeliOut: Own(Cop, CityNoise.Radio, 0.8f, 1.12f); break;
                case Happening.OilOut: At(CityNoise.Squirt, m.At, 0.9f, 22f); break;
                case Happening.SmokeOut: At(CityNoise.Gas, m.At, 0.9f, 26f); break;
                case Happening.Disguised: At(CityNoise.Poof, m.At, 0.9f, 22f); break;
                case Happening.Unmasked: At(CityNoise.Poof, m.At, 0.6f, 22f, 0.75f); break;

                case Happening.Grabbed: At(CityNoise.Cash, m.At, 0.95f, 36f); Own(Cop, CityNoise.Radio, 0.8f, 0.92f); bell = m.At; ringing = 12f; duck = 0.3f; break;
                case Happening.ExitsOpen: Shot(GetawaySounds.Get(CityNoise.Open), 0.85f, 0f, 1f, 0f); duck = 0.5f; break;
                case Happening.Spotted: Own(Cop, CityNoise.Radio, 0.55f, 1.2f); break;
                case Happening.TipOff: Own(Cop, CityNoise.Radio, 0.8f); break;
                case Happening.NotReady: if (player) Own(m.Who, CityNoise.Denied, 0.6f); break;

                case Happening.Wrecked: At(CityNoise.Boom, m.At, 1f, 80f); duck = 1f; break;
                case Happening.Busted: Shot(GetawaySounds.Get(CityNoise.Cuffs), 0.9f, 0f, 1f, 0f); duck = 1f; break;
                case Happening.Escaped: At(Noise.BigBoost, m.At, 0.8f, 60f); duck = 1f; break;
                case Happening.Sealed: duck = 1f; break;
            }
            if (m.Kind >= Happening.Escaped) Shot(GetawaySounds.Get(CityNoise.Over), 0.8f, 0f, 1f, 0f);
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>eyes: by player.</summary>
        public void Update(GetawayState s, GetawayEye[] eyes, float over, bool starting, float dt)
        {
            SoundBank.Collect();
            GetawaySounds.Collect();
            clock += dt;
            earCount = 0;
            bool shared = GameManager.ViewportFor(0).HasValue && GameManager.ViewportFor(1).HasValue;
            for (int p = 0; p < 2; p++)
            {
                if (!GameManager.ViewportFor(p).HasValue) continue;
                int car = s.CarOf(p);
                var r = s.Rides[car];
                // They listen from their seats, more or less.
                ears[earCount++] = new Ear { Car = car, At = s.Outcome == Ending.None ? Vector3.Lerp(eyes[p].At, new Vector3(r.At.x, 1f, r.At.y), 0.7f) : eyes[p].At, Yaw = eyes[p].Yaw, Side = shared ? (p == 0 ? -0.4f : 0.4f) : 0f };
            }

            bool still = s.Pace <= 0f && !starting, ended = s.Outcome != Ending.None;
            float master = still ? 0f : Master, quiet = ended ? Mathf.Lerp(1f, 0.25f, Mathf.Clamp01(over)) : 1f;
            Ride(s, starting, master * quiet, dt);

            // The siren: long wails from afar, and it yelps when it's right behind.
            float gap = (s.Rides[Cop].At - s.Rides[Robber].At).magnitude;
            wail = Mathf.MoveTowards(wail, gap < 34f && s.Seen ? 1f : 0f, dt * 2f);
            float heard = Hear(new Vector3(s.Rides[Cop].At.x, 1.6f, s.Rides[Cop].At.y), 46f, out float pan), on = s.Rides[Cop].Dead > 0f || s.Rides[Cop].Wet > 0f ? 0f : 0.34f;
            siren.Set(on * heard * (1f - wail) * master * quiet, 1f, pan);
            yelp.Set(on * heard * wail * master * quiet, 1f, pan);

            heard = s.HeliLeft > 0f ? Hear(new Vector3(s.Heli.x, 26f, s.Heli.y), 40f, out pan) : 0f;
            chopper.Set(0.95f * heard * master * Mathf.Clamp01(s.HeliLeft), 1f, pan);
            rain.Set(0.20f * Master * (s.Pace <= 0f && !starting ? 0.5f : 1f));
            ringing -= dt;
            heard = ringing > 0f ? Hear(new Vector3(bell.x, 4f, bell.y), 30f, out pan) : 0f;
            alarm.Set(0.35f * heard * Mathf.Clamp01(ringing * 0.5f) * master * quiet, 1f, pan);
            float fast = 0f;
            for (int i = 0; i < earCount; i++) fast = Mathf.Max(fast, s.Rides[ears[i].Car].Speed);
            wind.Set(0.45f * Mathf.Clamp01((fast - 14f) / 34f) * master * quiet, 0.8f + fast * 0.008f);

            if (!ended && s.Time > 0f)
            {
                for (int c = 0; c < 2; c++)
                    for (int g = 0; g < 3; g++) { bool can = s.Rest[c, g] <= 0f; if (can && !ready[c, g] && !still) Own(c, CityNoise.Ready, 0.45f, 1f + 0.12f * g); ready[c, g] = can; }
                if (s.Bust > 0.02f && !still && (beep -= dt) <= 0f) { beep = Mathf.Lerp(0.42f, 0.14f, s.Bust); Shot(GetawaySounds.Get(CityNoise.Arrest), 0.35f + 0.25f * s.Bust, 0f, 0.9f + 0.3f * s.Bust, 0f); }
                if (s.Clock < 10f && !still && Mathf.CeilToInt(s.Clock) != Mathf.CeilToInt(lastTick)) Shot(GetawaySounds.Get(CityNoise.Tick), 0.7f, 0f, s.Clock < 5f ? 1.25f : 1f, 0f);
                lastTick = s.Clock;
            }
            Music(s, gap, starting, dt);
        }

        void Ride(GetawayState s, bool starting, float master, float dt)
        {
            for (int c = 0; c < 2; c++)
            {
                var r = s.Rides[c];
                var at = new Vector3(r.At.x, 0.8f, r.At.y);
                float heard = 0f, pan = 0f;
                for (int i = 0; i < earCount; i++) if (ears[i].Car == c) { heard = 0.62f; pan = ears[i].Side; }
                if (heard <= 0f) heard = 0.85f * Hear(at, 13f, out pan);
                motors[c].Update(r, starting && s.Pace <= 0f, clock, heard * master, pan, dt);
                if (motors[c].Shifted && heard > 0.3f && master > 0f) Shot(SoundBank.Get(Noise.Shift), 0.22f * heard, pan, 0.9f, 0.05f);
            }
        }

        /// <summary>Both layers run together; how hot it is decides how much of the second is heard.</summary>
        void Music(GetawayState s, float gap, bool starting, float dt)
        {
            if (!musicOn && cruise.Ready && chase.Ready)
            {
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                cruise.StartAt(when); chase.StartAt(when);
            }
            if (!musicOn) return;
            bool ended = s.Outcome != Ending.None;
            float want = ended || s.Time <= 0f ? 0f : s.Open || s.Clock < 30f ? 1f : s.Seen && s.Disguise <= 0f ? Mathf.Clamp01(1.3f - gap / 90f) : 0f;
            hot = Mathf.MoveTowards(hot, want, dt * (want > hot ? 0.9f : 0.3f));
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.45f);
            float v = 0.42f * (1f - 0.75f * duck) * (ended ? 0.35f : 1f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            cruise.Volume(v * 0.9f);
            chase.Volume(v * 0.95f * hot);
        }
    }
}
