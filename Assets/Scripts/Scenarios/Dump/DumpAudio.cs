using Dump.Sim;
using UnityEngine;

namespace Dump
{
    /// <summary>
    /// The sound of the pit. Each machine makes its own from the state. Split screen has two pairs of ears and one pair of
    /// speakers, so how far away and from which side a thing is heard is worked out here.
    /// </summary>
    public sealed class DumpAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly DumpNoise noise;

            public Loop(GameObject host, DumpNoise noise) { this.noise = noise; source = Source(host, true); }
            public bool Ready => source.clip != null || (source.clip = DumpSounds.Get(noise)) != null;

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

        readonly Loop stroll, scramble, town, fire, flies;
        readonly Loop[] rustle = new Loop[2];
        readonly AudioSource[] shots = new AudioSource[24];
        readonly Ear[] ears = new Ear[2];
        readonly float[] step = new float[2], wading = new float[2];
        int earCount, nextShot, turn;
        bool musicOn;
        float hot, duck, lastTick = 99f, gull = 2f, landed, buzz, buzzPan;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public DumpAudio(GameObject host)
        {
            DumpSounds.Prepare();
            stroll = new Loop(host, DumpNoise.Stroll); scramble = new Loop(host, DumpNoise.Scramble);
            town = new Loop(host, DumpNoise.Town); fire = new Loop(host, DumpNoise.Fire); flies = new Loop(host, DumpNoise.Flies);
            for (int i = 0; i < 2; i++) rustle[i] = new Loop(host, DumpNoise.Rustle);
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

        void Shot(DumpNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = DumpSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        void At(DumpNoise n, Vector3 at, float volume, float reach = 5f, float pitch = 1f) => Shot(n, volume * Hear(at, reach, out float pan), pan, pitch);

        /// <summary>One of several that are the same thing.</summary>
        DumpNoise Any(DumpNoise first, int count) => first + turn++ % count;

        /// <summary>Something only one of them hears: straight to their own ears.</summary>
        void Own(int who, DumpNoise n, float volume, float pitch = 1f)
        {
            for (int i = 0; i < earCount; i++) if (ears[i].Who == who) Shot(n, volume, ears[i].Side, pitch, 0.02f);
        }

        void Listen(DumpState s)
        {
            earCount = 0;
            bool shared = GameManager.ViewportFor(0).HasValue && GameManager.ViewportFor(1).HasValue;
            for (int p = 0; p < 2; p++)
                if (GameManager.ViewportFor(p).HasValue)
                    ears[earCount++] = new Ear { Who = p, At = s.Divers[p].Eye, Yaw = s.Divers[p].Yaw, Side = shared ? (p == 0 ? -0.45f : 0.45f) : 0f };
        }

        // ---------------------------------------------------------------- things that happen

        /// <summary>What a thing sounds like when it lands or hits somebody.</summary>
        static DumpNoise Knock(Kind k, out float pitch)
        {
            pitch = 1f;
            switch (k)
            {
                case Kind.Can: return DumpNoise.Tin1;
                case Kind.Pan: return DumpNoise.Clang;
                case Kind.Toaster: pitch = 1.4f; return DumpNoise.Clang;
                case Kind.Tv: pitch = 0.7f; return DumpNoise.Clang;
                case Kind.Bottle: return DumpNoise.Glass;
                case Kind.Toilet: pitch = 0.55f; return DumpNoise.Glass;
                case Kind.Box: case Kind.Pizza: case Kind.Milk: return DumpNoise.Card;
                case Kind.Paper: case Kind.Cup: pitch = 1.5f; return DumpNoise.Card;
                case Kind.Crate: return DumpNoise.Wood;
                case Kind.Keyboard: pitch = 1.6f; return DumpNoise.Wood;
                case Kind.Fish: pitch = 2f; return DumpNoise.Wood;
                case Kind.Tyre: pitch = 0.7f; return DumpNoise.Bounce;
                case Kind.Ball: return DumpNoise.Bounce;
                case Kind.Cone: case Kind.Boot: pitch = 1.3f; return DumpNoise.Bounce;
                case Kind.Duck: return DumpNoise.Squeak;
                case Kind.Bucket: case Kind.Jug: pitch = 1.25f; return DumpNoise.Card;
                default: return DumpNoise.Soft;
            }
        }

        public void React(DumpState s, Moment m)
        {
            Listen(s);
            int who = Mathf.Min(m.Who, 1);
            float pitch;
            switch (m.Kind)
            {
                case Happening.Grabbed: At(Any(DumpNoise.Grab1, 2), m.At, 0.6f, 5f); if ((Kind)m.What == Kind.Duck) At(DumpNoise.Squeak, m.At, 0.5f, 5f); break;
                case Happening.LetGo: At(DumpNoise.Crackle, m.At, 0.25f, 4f); break;
                case Happening.Thrown: At(DumpNoise.Throw, m.At, 0.6f, 6f, 1.15f - 0.03f * Junk.Of((Kind)m.What).Mass); break;
                case Happening.Landed:
                    // When a whole heap comes down, a few of them say it all.
                    if (landed > 0.35f) break;
                    landed += 0.07f;
                    At(Knock((Kind)m.What, out pitch), m.At, Mathf.Clamp01(m.Way.magnitude * 0.07f), 6f, pitch * Random.Range(0.9f, 1.12f));
                    break;
                case Happening.Struck:
                    At(Any(DumpNoise.Hit1, 2), m.At, 1f, 12f);
                    At(Knock((Kind)(m.What >> 3), out pitch), m.At, 1f, 12f, pitch);
                    At(Any(DumpNoise.Oof1, 2), m.At, 0.8f, 9f, who == 0 ? 1f : 1.16f);
                    duck = Mathf.Max(duck, 0.5f);
                    break;
                case Happening.Punched: At(Any(DumpNoise.Punch1, 2), m.At, 0.95f, 9f); if (turn % 3 == 0) At(DumpNoise.Oof1, m.At, 0.5f, 7f, who == 0 ? 1.1f : 1.25f); break;
                case Happening.Whiffed: At(DumpNoise.Whiff, m.At, 0.4f, 4f); break;
                case Happening.Swatted: At(DumpNoise.Whiff, m.At, 0.4f, 4f); At(Knock((Kind)m.What, out pitch), m.At, 0.7f, 6f, pitch); break;
                case Happening.Held: At(DumpNoise.Hold, m.At, 0.9f, 7f); break;
                case Happening.Freed: At(m.What == 1 ? DumpNoise.Loose : DumpNoise.Crackle, m.At, m.What == 1 ? 0.8f : 0.3f, 7f); break;
                case Happening.Slipped: At(DumpNoise.Slip, m.At, 0.9f, 14f); break;
                case Happening.Floored: At(DumpNoise.Crash, m.At, 0.9f, 10f); At(DumpNoise.Oof2, m.At, 0.7f, 8f, who == 0 ? 1f : 1.16f); break;
                case Happening.Splashed: At(m.What == 1 ? DumpNoise.Splash : DumpNoise.Crash, m.At, m.What == 1 ? 1f : 0.5f, 10f, m.What == 1 ? 1f : 1.3f); break;
                case Happening.Jumped: At(DumpNoise.Crackle, m.At, 0.4f, 4f, 1.2f); break;
                case Happening.KnockedLoose: At(DumpNoise.Crackle, m.At, 0.6f, 6f); break;
                case Happening.Pressed: At(DumpNoise.Button, m.At, 0.9f, 9f); At(DumpNoise.Whoosh, m.At, 1f, 14f); duck = Mathf.Max(duck, 0.5f); break;
                case Happening.NothingIn: At(DumpNoise.Button, m.At, 0.7f, 6f); At(DumpNoise.Buzzer, m.At, 0.6f, 8f); break;
                case Happening.Burnt: At(DumpNoise.Crackle, m.At, 0.8f, 9f, 0.8f); break;
                case Happening.Scored: Own(m.Who, m.What >= Rules.ToWin ? DumpNoise.Win : DumpNoise.Score, 0.7f); Own(1 - who, DumpNoise.Bell, 0.35f, 0.75f); duck = Mathf.Max(duck, 0.7f); break;
                case Happening.Found: Own(who, DumpNoise.Found, 0.6f); Own(1 - who, DumpNoise.Bell, 0.25f); break;
                case Happening.LastMinute: Shot(DumpNoise.Bell, 0.5f, 0f, 1f, 0f); for (int i = 0; i < 2; i++) Shot(DumpNoise.Horn, 0.2f, 0.5f - i, 1f, 0f); break;
            }
        }

        // ---------------------------------------------------------------- what goes on all the time

        public void Update(DumpState s, float dt)
        {
            DumpSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            Listen(s);
            landed = Mathf.Max(0f, landed - dt);
            town.Set(0.16f * Master);
            float near = Hear(Pit.Mouth, 6f, out float pan);
            fire.Set(near * Master * (s.Fire > 0f ? 0.8f : 0.24f), s.Fire > 0f ? 1.15f : 0.85f, pan);

            // The nearest flies: the way to find a banana with eyes shut.
            float loud = 0f, side = 0f;
            if (s.Going) for (int i = 0; i < Rules.Bananas; i++) if (DumpFx.Buzzing(s, i)) { float v = Hear(s.At[i], 2.6f, out pan); if (v > loud) { loud = v; side = pan; } }
            buzz = Mathf.Lerp(buzz, loud, 1f - Mathf.Exp(-6f * dt)); buzzPan = Mathf.Lerp(buzzPan, side, 1f - Mathf.Exp(-8f * dt));
            flies.Set(Mathf.Clamp01(buzz * 1.2f - 0.05f) * 0.55f * Master, 0.95f + 0.1f * buzz, buzzPan);

            for (int i = 0; i < 2; i++)
            {
                var d = s.Divers[i];
                float speed = d.Grounded ? Geo.Flat(d.Going).magnitude : 0f, heard = Hear(d.At, 5f, out pan);
                wading[i] = Mathf.Lerp(wading[i], Mathf.Clamp01(d.Load * 0.10f) * Mathf.Clamp01(speed / 2.2f), 1f - Mathf.Exp(-10f * dt));
                rustle[i].Set(wading[i] * heard * 0.75f * Master, 0.85f + 0.08f * speed, pan);
                int feet = Mathf.FloorToInt(d.Stride / 0.80f);
                if (feet != Mathf.FloorToInt(step[i] / 0.80f) && s.Going && dt > 0f) At(Any(DumpNoise.Step1, 3), d.At, 0.42f * (1f - 0.5f * wading[i]), 4f);
                step[i] = d.Stride;
            }
            if ((gull -= dt) <= 0f) { gull = Random.Range(3f, 9f); Shot(Any(DumpNoise.Gull1, 2), Random.Range(0.06f, 0.16f), Random.Range(-0.8f, 0.8f), Random.Range(0.9f, 1.1f)); }
            if (s.Clock < 10f && s.Going && Mathf.CeilToInt(s.Clock) != Mathf.CeilToInt(lastTick)) Shot(DumpNoise.Tick, 0.6f, 0f, s.Clock < 4f ? 1.25f : 1f, 0f);
            lastTick = s.Clock;
            Music(s, dt);
        }

        /// <summary>Both layers run together; a banana on its way to the fire, or a fight, brings the second one in.</summary>
        void Music(DumpState s, float dt)
        {
            if (!musicOn && stroll.Ready && scramble.Ready)
            {
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                stroll.StartAt(when); scramble.StartAt(when);
            }
            if (!musicOn) return;
            Diver a = s.Divers[0], b = s.Divers[1];
            bool fight = a.Holding || b.Holding || (a.At - b.At).magnitude < 3f && !a.Tossed && !b.Tossed;
            float want = !s.Going ? 0f : s.HasBanana(0) || s.HasBanana(1) ? 1f : fight ? 0.85f : s.Clock < Rules.Hints ? 0.5f : 0f;
            hot = Mathf.MoveTowards(hot, want, dt * (want > hot ? 1.6f : 0.35f));
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.8f);
            float v = 0.32f * (1f - 0.6f * duck) * (s.Going ? 1f : 0.45f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            stroll.Volume(v);
            scramble.Volume(v * 0.9f * hot);
        }
    }
}
