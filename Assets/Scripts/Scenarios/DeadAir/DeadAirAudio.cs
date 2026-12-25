using Derelict.Sim;
using UnityEngine;

namespace Derelict
{
    /// <summary>
    /// The sound of the ship. Each machine makes its own from the state. Split screen has two pairs of ears and one pair of
    /// speakers, so how far away and from which side a thing is heard is worked out here. Where the air is thin, so is the sound.
    /// </summary>
    public sealed class DeadAirAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly ShipNoise noise;

            public Loop(GameObject host, ShipNoise noise) { this.noise = noise; source = Source(host, true); }
            public bool Ready => source.clip != null || (source.clip = DeadAirSounds.Get(noise)) != null;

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

        struct Ear { public bool Intruder; public Vector2 At; public float Yaw, Side, Air; }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop drift, hunt, hum, tube, klaxon, wind, steam, breath, noise;
        readonly AudioSource[] shots = new AudioSource[16];
        readonly Ear[] ears = new Ear[2];
        int earCount, nextShot, foot;
        bool musicOn;
        float hot, duck, heart, lastTick = 99f, blip;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public DeadAirAudio(GameObject host)
        {
            DeadAirSounds.Prepare();
            drift = new Loop(host, ShipNoise.Drift); hunt = new Loop(host, ShipNoise.Hunt);
            hum = new Loop(host, ShipNoise.Hum); tube = new Loop(host, ShipNoise.Tube); klaxon = new Loop(host, ShipNoise.Klaxon); wind = new Loop(host, ShipNoise.Wind);
            steam = new Loop(host, ShipNoise.Steam); breath = new Loop(host, ShipNoise.Breath); noise = new Loop(host, ShipNoise.Static);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        // ---------------------------------------------------------------- hearing

        /// <summary>How loud something is, and from which side, for whoever hears it best. Walls take most of it.</summary>
        float Hear(Vector2 at, float reach, out float pan)
        {
            float best = 0f;
            pan = 0f;
            int room = Ship.RoomAt(at);
            for (int i = 0; i < earCount; i++)
            {
                var to = at - ears[i].At;
                float d = to.magnitude, v = 1f / (1f + d * d / (reach * reach)) * (d > 1.5f && (!ears[i].Intruder || room != Ship.RoomAt(ears[i].At)) ? 0.45f : 1f) * ears[i].Air;
                if (v <= best) continue;
                best = v;
                float side = d < 0.4f ? 0f : Mathf.Sin(Mathf.DeltaAngle(ears[i].Yaw, ShipSim.Bearing(to)) * Mathf.Deg2Rad) * 0.7f * Mathf.Clamp01(d / 3f);
                pan = Mathf.Clamp(side + ears[i].Side, -1f, 1f);
            }
            return best;
        }

        void Shot(ShipNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.04f)
        {
            var clip = DeadAirSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        void At(ShipNoise n, Vector2 at, float volume, float reach = 7f, float pitch = 1f) => Shot(n, volume * Hear(at, reach, out float pan), pan, pitch);

        /// <summary>Something only one of them hears: straight to their own ears.</summary>
        void Own(bool intruder, ShipNoise n, float volume, float pitch = 1f)
        {
            for (int i = 0; i < earCount; i++) if (ears[i].Intruder == intruder) Shot(n, volume, ears[i].Side, pitch, 0f);
        }

        // ---------------------------------------------------------------- things that happen

        public void React(DeadAirState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What);
            switch (m.Kind)
            {
                case Happening.Footstep:
                    if (n == 2) At(ShipNoise.Boot1 + foot++ % 2, m.At, 0.75f, 5f);
                    else if (n == 1) At(ShipNoise.Crawl, m.At, 0.3f, 2.5f);
                    else At(ShipNoise.Step1 + foot++ % 3, m.At, 0.5f, 4.5f);
                    break;
                case Happening.DoorShut: if (s.Blackout <= 0f) Own(false, ShipNoise.Key, 0.6f); At(ShipNoise.DoorSlide, m.At, 0.6f, 6f); At(ShipNoise.DoorSlam, m.At, 0.8f, 7f); break;
                case Happening.DoorOpen: if (s.Blackout <= 0f) Own(false, ShipNoise.Key, 0.6f, 1.12f); At(ShipNoise.DoorSlide, m.At, 0.7f, 6f, 1.15f); break;
                case Happening.Crushed: At(ShipNoise.Crushed, m.At, 1f, 8f); duck = 0.5f; break;
                case Happening.Prying: At(ShipNoise.Pry, m.At, 0.7f, 6f, Random.Range(0.9f, 1.15f)); break;
                case Happening.Forced: At(ShipNoise.Forced, m.At, 0.9f, 9f); break;
                case Happening.Steam: Own(false, ShipNoise.Key, 0.6f, 0.9f); At(ShipNoise.LightsOff, m.At, 0.5f, 6f, 1.3f); break;
                case Happening.Klaxon: Own(false, ShipNoise.Key, 0.7f, 0.8f); break;
                case Happening.Blown: At(ShipNoise.Blown, m.At, 1f, 14f); duck = 0.7f; break;
                case Happening.Sealed: At(ShipNoise.Sealed, m.At, 0.9f, 10f); break;
                case Happening.Sweep: Own(false, ShipNoise.Ping, 0.42f, 1f - 0.12f * (1f - s.Near)); break;
                case Happening.Denied: Own(false, ShipNoise.No, 0.4f); break;
                case Happening.LightsOut: Own(false, ShipNoise.Key, 0.6f); At(ShipNoise.LightsOff, m.At, 0.9f, 8f); break;
                case Happening.LightsOn: At(ShipNoise.LightsOn, m.At, 0.5f, 6f); break;
                case Happening.Blackout: Shot(ShipNoise.PowerDown, 0.95f); duck = 1f; break;
                case Happening.PowerBack: Shot(ShipNoise.PowerUp, 0.6f); break;
                case Happening.Cranking:
                    At(ShipNoise.Crank, m.At, 0.8f, 6f, 0.92f + 0.2f * s.Progress);
                    if (n == s.Lair) Own(false, ShipNoise.Crank, 0.95f, 0.8f);
                    break;
                case Happening.WrongRoom: At(ShipNoise.HatchOpen, m.At, 0.9f, 9f); break;
                case Happening.Found: Shot(ShipNoise.HatchOpen, 1f); Shot(ShipNoise.Found, 0.9f); duck = 1f; break;
                case Happening.Patched: Own(true, ShipNoise.Patch, 0.7f); break;
                case Happening.Decoy: Own(true, ShipNoise.Beacon, 0.6f); break;
                case Happening.Scalded: Own(true, ShipNoise.Cough, 0.35f, 1.1f); break;
                case Happening.Choking: Own(true, ShipNoise.Cough, 0.25f + 0.4f * m.What, 0.9f); break;
                case Happening.Spaced: Shot(ShipNoise.Spaced, 1f); duck = 1f; break;
                case Happening.Killed: Shot(ShipNoise.Thud, 1f); duck = 1f; break;
                case Happening.TimeUp: Shot(ShipNoise.Sealed, 0.8f); Shot(ShipNoise.Won, 0.6f); duck = 1f; break;
            }
        }

        // ---------------------------------------------------------------- what goes on all the time

        public void Update(DeadAirState s, float dt)
        {
            DeadAirSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;

            earCount = 0;
            var lair = Ship.AllBooths[s.Lair];
            float air = s.Air[s.Room];
            bool shared = GameManager.ViewportFor(0).HasValue && GameManager.ViewportFor(1).HasValue;
            for (int p = 0; p < 2; p++)
            {
                if (!GameManager.ViewportFor(p).HasValue) continue;
                bool intruder = p == s.Intruder;
                ears[earCount++] = new Ear { Intruder = intruder, At = intruder ? s.At : lair.Middle, Yaw = intruder ? s.Yaw : lair.Way > 0 ? 0f : 180f, Side = shared ? (p == 0 ? -0.45f : 0.45f) : 0f, Air = intruder ? Mathf.Lerp(0.2f, 1f, air * 1.4f) : 1f };
            }

            bool still = s.Pace <= 0f || s.Outcome != 0;
            float master = still ? 0f : Master;
            float worn = Mathf.Max(s.Choking, Mathf.InverseLerp(60f, 15f, s.Health) * 0.8f), danger = Mathf.Max(worn, s.Klaxon[s.Room] > 0f || s.Outer[s.Room] > 0f ? 1f : 0f);

            // Both hearts: theirs for the ship, and the operator's for what is at the door.
            float fear = Mathf.Max(danger, s.Clock < 15f ? 0.6f : 0f), dread = Mathf.Max(s.Near, s.Cranked[s.Lair] > 0f ? 1f : 0f);
            heart -= dt * s.Pace;
            if (Mathf.Max(fear, dread) > 0.05f && heart <= 0f && !still)
            {
                heart = Mathf.Lerp(0.95f, 0.42f, Mathf.Max(fear, dread));
                if (fear > 0.05f) Own(true, ShipNoise.Heart, 0.25f + 0.6f * fear, 0.95f + 0.12f * fear);
                if (dread > 0.05f) Own(false, ShipNoise.Heart, 0.2f + 0.7f * dread, 0.92f + 0.15f * dread);
            }
            if (s.Clock < 10f && !still && Mathf.CeilToInt(s.Clock) != Mathf.CeilToInt(lastTick)) Shot(ShipNoise.Tick, 0.7f, 0f, s.Clock < 5f ? 1.25f : 1f, 0f);
            lastTick = s.Clock;
            blip -= dt * s.Pace;
            if (s.Decoy > 0f && blip <= 0f && !still) { blip = 0.66f; At(ShipNoise.Beacon, s.DecoyAt, 0.45f, 4f); }

            hum.Set((s.Blackout > 0f ? 0.03f : 0.16f) * master, s.Blackout > 0f ? 0.6f : 1f);
            Loudest(klaxon, s.Klaxon, 0.75f, 9f, 1f, master, s, true);
            Loudest(wind, s.Outer, 0.95f, 9f, 1f, master, s, false);
            Loudest(steam, s.Steam, 0.55f, 5f, 1f, master, s, false);
            float inside = 0f, side = 0f, screen = 0f, screenSide = 0f;
            for (int i = 0; i < earCount; i++)
            {
                if (ears[i].Intruder) { inside = 0.10f + 0.34f * danger + 0.05f * Mathf.Clamp01(s.Going.magnitude / 4f); side = ears[i].Side; }
                else { screen = s.Blackout > 0f ? 0f : 0.2f; screenSide = ears[i].Side; }
            }
            breath.Set(inside * master, 0.9f + 0.45f * danger, side);
            tube.Set(screen * master, 1f, screenSide);
            noise.Set(screen > 0f ? s.Near * 0.4f * master : 0f, 1f, screenSide);

            Music(s, dt, Mathf.Max(danger * 0.8f, dread));
        }

        /// <summary>One loop for a thing that several rooms can be doing: it's heard from whichever is loudest.</summary>
        void Loudest(Loop loop, float[] on, float volume, float reach, float pitch, float master, DeadAirState s, bool seconds)
        {
            float best = 0f, pan = 0f;
            for (int i = 0; i < on.Length; i++)
            {
                if (on[i] <= 0f) continue;
                float v = Hear(Ship.AllRooms[i].Trap, reach, out float p) * (seconds ? 1f : Mathf.Clamp01(on[i]));
                if (v > best) { best = v; pan = p; }
            }
            loop.Set(best * volume * master, pitch, pan);
        }

        /// <summary>Both layers run together; how bad things are decides how much of the second is heard.</summary>
        void Music(DeadAirState s, float dt, float bad)
        {
            if (!musicOn && drift.Ready && hunt.Ready)
            {
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                drift.StartAt(when); hunt.StartAt(when);
            }
            if (!musicOn) return;
            float want = s.Outcome != 0 || s.Pace <= 0f && s.Time > 0f ? 0f : s.Clock < 30f ? Mathf.Max(0.7f, bad) : bad;
            hot = Mathf.MoveTowards(hot, want, dt * (want > hot ? 1.6f : 0.25f));
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.45f);
            float v = 0.42f * (1f - 0.8f * duck) * (s.Outcome != 0 ? 0.35f : 1f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            drift.Volume(v * Mathf.Lerp(0.95f, 0.5f, hot));
            hunt.Volume(v * hot);
        }
    }
}
