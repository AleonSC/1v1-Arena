using Gap.Sim;
using UnityEngine;

namespace Gap
{
    /// <summary>
    /// The sound of the canyon. Each machine makes its own from the state. Split screen has two pairs of ears and one pair of
    /// speakers, so how far away and from which side a thing is heard is worked out here.
    /// </summary>
    public sealed class GapAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly GapNoise noise;

            public Loop(GameObject host, GapNoise noise) { this.noise = noise; source = Source(host, true); }
            public bool Ready => source.clip != null || (source.clip = GapSounds.Get(noise)) != null;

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

        struct Ear { public int Who; public Vector3 At; public float Yaw, Side; }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop amble, hurry, wind, engine;
        readonly AudioSource[] shots = new AudioSource[24];
        readonly Ear[] ears = new Ear[2];
        readonly float[] stride = new float[2];
        int earCount, nextShot, turn;
        bool musicOn;
        float hot, duck, lastTick = 99f, caw = 5f, landed, flush = -1f;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public GapAudio(GameObject host)
        {
            GapSounds.Prepare();
            amble = new Loop(host, GapNoise.Amble); hurry = new Loop(host, GapNoise.Hurry);
            wind = new Loop(host, GapNoise.Wind); engine = new Loop(host, GapNoise.Engine);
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
                float d = to.magnitude, v = 1f / (1f + d * d / (reach * reach));
                if (v <= best) continue;
                best = v;
                float side = d < 0.4f ? 0f : Mathf.Sin(Mathf.DeltaAngle(ears[i].Yaw, Geo.YawOf(to)) * Mathf.Deg2Rad) * 0.75f * Mathf.Clamp01(d / 2f);
                pan = Mathf.Clamp(side + ears[i].Side, -1f, 1f);
            }
            return best;
        }

        void Shot(GapNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = GapSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        void At(GapNoise n, Vector3 at, float volume, float reach = 6f, float pitch = 1f) => Shot(n, volume * Hear(at, reach, out float pan), pan, pitch);

        /// <summary>One of several that are the same thing.</summary>
        GapNoise Any(GapNoise first, int count) => first + turn++ % count;

        /// <summary>Something only one of them hears: straight to their own ears.</summary>
        void Own(int who, GapNoise n, float volume, float pitch = 1f)
        {
            for (int i = 0; i < earCount; i++) if (ears[i].Who == who) Shot(n, volume, ears[i].Side, pitch, 0.02f);
        }

        void Listen(GapState s)
        {
            earCount = 0;
            bool shared = GameManager.ViewportFor(0).HasValue && GameManager.ViewportFor(1).HasValue;
            for (int p = 0; p < 2; p++)
                if (GameManager.ViewportFor(p).HasValue)
                    ears[earCount++] = new Ear { Who = p, At = s.Men[p].Eye, Yaw = s.Men[p].Yaw, Side = shared ? (p == 0 ? -0.45f : 0.45f) : 0f };
        }

        // ---------------------------------------------------------------- things that happen

        /// <summary>What a thing sounds like when it lands.</summary>
        static GapNoise Knock(Kind k, out float pitch)
        {
            pitch = 1f;
            switch (k)
            {
                case Kind.Plank: return GapNoise.Wood1;
                case Kind.HalfPlank: pitch = 1.3f; return GapNoise.Wood1;
                case Kind.Ladder: pitch = 1.2f; return GapNoise.Wood1;
                case Kind.HalfLadder: pitch = 1.45f; return GapNoise.Wood1;
                case Kind.Log: pitch = 0.75f; return GapNoise.Wood2;
                case Kind.Pole: pitch = 0.82f; return GapNoise.Wood2;
                case Kind.Door: case Kind.Bookshelf: return GapNoise.Wood2;
                case Kind.Boat: pitch = 0.7f; return GapNoise.Wood2;
                case Kind.Bench: case Kind.Crate: pitch = 1.1f; return GapNoise.Wood2;
                case Kind.Fence: pitch = 1.35f; return GapNoise.Wood2;
                case Kind.Lamp: pitch = 0.8f; return GapNoise.Clang;
                case Kind.Fridge: pitch = 0.6f; return GapNoise.Clang;
                case Kind.Vending: pitch = 0.45f; return GapNoise.Clang;
                case Kind.Barrel: return GapNoise.Clang;
                case Kind.Bathtub: pitch = 0.7f; return GapNoise.Metal;
                case Kind.Sign: pitch = 1.3f; return GapNoise.Metal;
                case Kind.Cart: return GapNoise.Metal;
                case Kind.Whiteboard: pitch = 0.8f; return GapNoise.Metal;
                case Kind.Toilet: pitch = 0.6f; return GapNoise.Glass;
                case Kind.Surfboard: pitch = 0.9f; return GapNoise.Rubber;
                case Kind.Tyre: pitch = 0.75f; return GapNoise.Rubber;
                case Kind.Cone: pitch = 1.4f; return GapNoise.Rubber;
                default: return GapNoise.Soft; // sofas and mattresses
            }
        }

        public void React(GapState s, Moment m)
        {
            Listen(s);
            int who = Mathf.Clamp(m.Who, 0, 1);
            float pitch, hard = m.Way.magnitude, voice = who == 0 ? 1f : 1.16f;
            switch (m.Kind)
            {
                case Happening.Grabbed: At(GapNoise.Grab, m.At, 0.55f, 5f); if ((Kind)m.What == Kind.Cart) At(GapNoise.Squeak, m.At, 0.3f, 5f); break;
                case Happening.SetDown: At(GapNoise.Grab, m.At, 0.3f, 4f, 0.8f); break;
                case Happening.Turned: At(GapNoise.Whiff, m.At, 0.35f, 4f, 0.8f); break;
                case Happening.Thrown: At(GapNoise.Throw, m.At, 0.6f, 6f, 1.2f - 0.006f * Mathf.Min(60f, Junk.Of(m.What).Mass)); At(GapNoise.Oof2, m.At, 0.3f, 5f, voice * 1.1f); break;
                case Happening.Landed:
                    // When a whole heap comes down, a few of them say it all.
                    if (landed > 0.4f) break;
                    landed += 0.08f;
                    float mass = Junk.Of(m.What).Mass;
                    At(Knock((Kind)m.What, out pitch), m.At, Mathf.Clamp01(hard * 0.10f + 0.05f), 7f, pitch * Random.Range(0.94f, 1.08f));
                    if (mass > 30f) At(GapNoise.Heavy, m.At, Mathf.Clamp01(hard * mass * 0.0016f), 9f, 1.3f - 0.004f * mass);
                    if ((Kind)m.What == Kind.Bookshelf || (Kind)m.What == Kind.Vending) At(GapNoise.Glass, m.At, Mathf.Clamp01(hard * 0.05f), 6f, 1.4f);
                    break;
                case Happening.Shoved: At(m.What < 0 ? GapNoise.Shove : GapNoise.Grab, m.At, 0.9f, 8f); break;
                case Happening.Whiffed: At(m.What == 1 ? GapNoise.Nope : GapNoise.Whiff, m.At, 0.4f, 4f); break;
                case Happening.Struck:
                    At(Any(GapNoise.Hit1, 2), m.At, Mathf.Clamp01(0.3f + 0.2f * hard), 10f);
                    At(Any(GapNoise.Oof1, 2), m.At, 0.8f, 9f, voice);
                    break;
                case Happening.Jumped: At(GapNoise.Hop, m.At, 0.45f, 4f); break;
                case Happening.Sprung: At(GapNoise.Boing, m.At, 0.9f, 10f); break;
                case Happening.FeetDown: if (hard > 0.8f) At(m.What < 0 ? Any(GapNoise.Sand1, 3) : Any(GapNoise.Board1, 3), m.At, Mathf.Clamp01(0.25f + hard * 0.13f), 6f, 0.85f); break;
                case Happening.Falling: At(GapNoise.Scream, m.At, 1f, 16f, voice); duck = Mathf.Max(duck, 0.6f); break;
                case Happening.Back: Own(who, GapNoise.Splat, 0.5f); break;
                case Happening.Creaked: At(m.Way.x > 0.6f ? GapNoise.Creak2 : GapNoise.Creak1, m.At, 0.5f + 0.5f * m.Way.x, 8f, 1.1f - 0.2f * m.Way.x); break;
                case Happening.Snapped: At(GapNoise.Snap, m.At, 1f, 16f); duck = Mathf.Max(duck, 0.5f); break;
                case Happening.Taped: At(GapNoise.Tape, m.At, 0.8f, 7f); break;
                case Happening.Ripped: At(GapNoise.Rip, m.At, 0.9f, 9f); break;
                case Happening.NoTape: case Happening.NothingToTape: Own(who, GapNoise.Nope, 0.5f); break;
                case Happening.Lost: At(GapNoise.Splash, m.At, 1f, 14f); break;
                case Happening.Dropped: At(GapNoise.Chute, m.At, 0.8f, 16f); Own(who, GapNoise.Bell, 0.22f, 1.5f); break;
                case Happening.Delivered: At(Knock((Kind)m.What, out pitch), m.At, 0.7f, 9f, pitch); break;
                case Happening.Reached: if (m.What >= 0) { Own(who, GapNoise.Reached, 0.5f, 1f + 0.122f * m.What); if (m.What >= Canyon.Pillars) Own(1 - who, GapNoise.Bell, 0.4f, 0.7f); } break;
                case Happening.Relieved:
                    At(GapNoise.Slam, m.At, 1f, 40f); At(GapNoise.Latch, m.At, 0.8f, 30f, 0.9f);
                    Own(who, GapNoise.Win, 0.6f); Own(1 - who, GapNoise.Lose, 0.55f);
                    duck = 1f; flush = 1.5f;
                    break;
                case Happening.LastMinute: Shot(GapNoise.Bell, 0.5f, 0f, 1f, 0f); break;
            }
        }

        // ---------------------------------------------------------------- what goes on all the time

        /// <summary>What somebody stands on: sand, or a piece of junk.</summary>
        static bool OnJunk(GapState s, GapAir air, GapState.Man m) => air.Canyon != null && !(GapLand.Under(air.Canyon, m.At, out float y) && Mathf.Abs(m.At.y - y) < 0.05f);

        public void Update(GapState s, GapAir air, float dt)
        {
            GapSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            Listen(s);
            landed = Mathf.Max(0f, landed - dt);
            // It blows harder over the drop.
            float over = 0f;
            for (int i = 0; i < earCount; i++) { var m = s.Men[ears[i].Who]; over = Mathf.Max(over, Mathf.Clamp01(m.At.z) * Mathf.Clamp01(air.Canyon == null ? 0f : air.Canyon.Width - m.At.z) + (m.At.y < -1f ? 1f : 0f)); }
            wind.Set((0.14f + 0.16f * over) * Master, 1f + 0.12f * over);
            float near = Mathf.Abs(air.PlaneAt) < 5f ? Hear(air.Plane, 11f, out float pan) : Hear(Vector3.up * 999f, 1f, out pan);
            engine.Set(near * 0.8f * Master, 1f - 0.05f * Mathf.Clamp(air.PlaneAt, -3f, 3f), pan);

            for (int i = 0; i < 2; i++)
            {
                var m = s.Men[i];
                int foot = Mathf.FloorToInt(stride[i] / GapPose.Step);
                stride[i] += m.Grounded && m.Free ? m.Pace * dt : 0f;
                if (Mathf.FloorToInt(stride[i] / GapPose.Step) == foot || dt <= 0f) continue;
                bool junk = OnJunk(s, air, m);
                At(junk ? Any(GapNoise.Board1, 3) : Any(GapNoise.Sand1, 3), m.At, junk ? 0.5f : 0.34f, 5f);
            }
            if ((caw -= dt) <= 0f) { caw = Random.Range(7f, 18f); At(Any(GapNoise.Caw1, 2), air.Vulture, 0.6f, 14f, Random.Range(0.92f, 1.08f)); }
            if (flush > 0f && (flush -= dt) <= 0f && air.Canyon != null) At(GapNoise.Flush, air.Canyon.House, 0.9f, 30f);
            if (s.Clock < 10f && s.Going && Mathf.CeilToInt(s.Clock) != Mathf.CeilToInt(lastTick)) Shot(GapNoise.Tick, 0.6f, 0f, s.Clock < 4f ? 1.25f : 1f, 0f);
            lastTick = s.Clock;
            Music(s, air, dt);
        }

        /// <summary>Both layers run together; the closer anybody gets to the other side, the more there is of the second one.</summary>
        void Music(GapState s, GapAir air, float dt)
        {
            if (!musicOn && amble.Ready && hurry.Ready)
            {
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                amble.StartAt(when); hurry.StartAt(when);
            }
            if (!musicOn) return;
            float far = 0f;
            foreach (var m in s.Men) far = Mathf.Max(far, air.Canyon == null || m.At.y < -1f ? 0f : m.At.z / air.Canyon.Width);
            float want = !s.Going ? 0f : Mathf.Max(Mathf.Clamp01((far - 0.3f) * 2f), s.Clock < 60f ? 0.8f : 0f);
            hot = Mathf.MoveTowards(hot, want, dt * (want > hot ? 0.7f : 0.3f));
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.6f);
            float v = 0.32f * (1f - 0.7f * duck) * (s.Going ? 1f : 0.4f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            amble.Volume(v);
            hurry.Volume(v * 0.9f * hot);
        }
    }
}
