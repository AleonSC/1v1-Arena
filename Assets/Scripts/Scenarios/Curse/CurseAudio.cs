using Cursed.Sim;
using UnityEngine;

namespace Cursed
{
    /// <summary>
    /// The sound of the house. Each machine makes its own from the state. How far away and from which side a thing is heard is worked out here.
    /// </summary>
    public sealed class CurseAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly CurseNoise noise;

            public Loop(GameObject host, CurseNoise noise) { this.noise = noise; source = Source(host, true); }

            /// <summary>through: keeps going unheard, for music.</summary>
            public void Set(float volume, float pitch = 1f, float pan = 0f, bool through = false)
            {
                bool heard = (volume > 0.003f || through) && (source.clip != null || (source.clip = CurseSounds.Get(noise)) != null);
                if (heard) { source.volume = Mathf.Clamp01(volume); source.pitch = Mathf.Clamp(pitch, 0.05f, 3f); source.panStereo = pan; }
                if (heard == source.isPlaying) return;
                if (heard) source.Play(); else source.Pause();
            }
        }

        struct Ear { public int Who; public Vector2 At; public float Yaw; }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop dread, chase, rain, croak, tube, clock, box;
        readonly AudioSource[] shots = new AudioSource[16];
        readonly Ear[] ears = new Ear[2];
        readonly Vector2 clockAt = new Vector2(House.Clock.x, House.Clock.z), boxAt = House.Rooms[(int)Place.Nursery].Middle;
        int earCount, nextShot, foot;
        float hot, duck, heart, creak = 8f;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public CurseAudio(GameObject host)
        {
            CurseSounds.Prepare();
            dread = new Loop(host, CurseNoise.Dread); chase = new Loop(host, CurseNoise.Chase); rain = new Loop(host, CurseNoise.Rain);
            croak = new Loop(host, CurseNoise.Croak); tube = new Loop(host, CurseNoise.Television); clock = new Loop(host, CurseNoise.Clock); box = new Loop(host, CurseNoise.MusicBox);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        // ---------------------------------------------------------------- hearing

        /// <summary>How loud something is, and from which side, for whoever hears it best (or for one of them only). Walls take half of it.</summary>
        float Hear(Vector2 at, float reach, out float pan, int only = -1)
        {
            float best = 0f;
            pan = 0f;
            int room = House.RoomAt(at);
            for (int i = 0; i < earCount; i++)
            {
                if (only >= 0 && ears[i].Who != only) continue;
                var to = at - ears[i].At;
                float d = to.magnitude, v = 1f / (1f + d * d / (reach * reach)) * (d > 1.5f && room != House.RoomAt(ears[i].At) ? 0.5f : 1f);
                if (v <= best) continue;
                best = v;
                float side = d < 0.4f ? 0f : Mathf.Sin(Mathf.DeltaAngle(ears[i].Yaw, CurseSim.Bearing(to)) * Mathf.Deg2Rad) * 0.75f * Mathf.Clamp01(d / 3f);
                pan = side;
            }
            return best;
        }

        void Shot(CurseNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.04f, float wait = 0f)
        {
            var clip = CurseSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            if (wait > 0f) s.PlayDelayed(wait); else s.Play();
        }

        void At(CurseNoise n, Vector2 at, float volume, float reach = 7f, float pitch = 1f, int only = -1) => Shot(n, volume * Hear(at, reach, out float pan, only), pan, pitch);

        /// <summary>Something only one of them hears: straight to their own ears.</summary>
        void Own(int who, CurseNoise n, float volume, float pitch = 1f)
        {
            for (int i = 0; i < earCount; i++) if (ears[i].Who == who) Shot(n, volume, 0f, pitch, 0f);
        }

        // ---------------------------------------------------------------- things that happen

        static bool Tiled(Vector2 at) => (Place)House.RoomAt(at) == Place.Kitchen;

        public void React(CurseState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What);
            switch (m.Kind)
            {
                case Happening.Footstep: At(Tiled(m.At) ? CurseNoise.Tile1 + foot++ % 2 : CurseNoise.Step1 + foot++ % 3, m.At, 0.42f, 5f); break;
                case Happening.ItStep:
                    At(CurseNoise.Foot1 + foot++ % 3, m.At, 0.9f, 8f, 1f, s.Holder);
                    // The other one only hears the boards give.
                    if (foot % 4 == 0) At(CurseNoise.Boards, m.At, 0.35f, 3.5f, Random.Range(0.8f, 1.2f), 1 - s.Holder);
                    break;
                case Happening.Lunge: At(CurseNoise.Lunge, m.At, 0.6f); break;
                case Happening.Missed: At(CurseNoise.Step2, m.At, 0.8f, 6f, 0.7f); break;
                case Happening.Passed: Own(n, CurseNoise.Passed, 1f); Own(1 - n, CurseNoise.Relief, 0.7f); duck = 1f; break;
                // The rival hears where it came from, wherever they are.
                case Happening.Pulse: Own(n, CurseNoise.Pulse, 0.8f); At(CurseNoise.Pulse, m.At, 0.9f, 16f, 0.94f, 1 - n); break;
                case Happening.Freeze: Own(n, CurseNoise.Freeze, 0.9f); At(CurseNoise.Freeze, m.At, 0.5f, 6f, 1f, 1 - n); break;
                case Happening.Sprint: At(CurseNoise.Lunge, m.At, 0.5f, 6f, 1.25f); break;
                case Happening.Slam: At(CurseNoise.Slam, m.At, 1f, 11f); break;
                case Happening.Rattle: At(CurseNoise.Rattle, m.At, 0.7f, 6f); break;
                case Happening.Burst: At(CurseNoise.Burst, m.At, 0.95f, 9f); break;
                case Happening.Creak: At(CurseNoise.Creak, m.At, 0.9f, 8f); break;
                case Happening.Swing: At(CurseNoise.Creak, m.At, 0.4f, 6f, 1.25f); break;
                case Happening.Lightning: Shot(m.What > 0.5f ? CurseNoise.Thunder1 : CurseNoise.Thunder2, 0.55f + 0.35f * m.What, 0f, 1f, 0.08f, 0.15f + (1f - m.What) * 1.6f); break;
                case Happening.Chime: Shot(CurseNoise.Bell, n > 5 ? 0.6f : 0.85f, 0f, n > 5 ? 1f : 0.94f, 0f); break;
                case Happening.Caught: End(n); break;
                case Happening.Midnight: Shot(CurseNoise.Bell, 1f, 0f, 0.8f, 0f); End(n); break;
            }
        }

        void End(int victim)
        {
            duck = 1f;
            Own(victim, CurseNoise.Scream, 1f);
            bool theirs = false;
            for (int i = 0; i < earCount; i++) theirs |= ears[i].Who == victim;
            if (!theirs) Shot(CurseNoise.Scream, 0.6f, 0f, 0.92f, 0f);
        }

        // ---------------------------------------------------------------- what goes on all the time

        public void Update(CurseState s, CurseView view, float dt)
        {
            CurseSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;

            earCount = 0;
            float fear = 0f, gap = (s.Bodies[0].At - s.Bodies[1].At).magnitude;
            for (int p = 0; p < 2; p++)
            {
                if (!GameManager.ViewportFor(p).HasValue) continue;
                ears[earCount++] = new Ear { Who = p, At = s.Bodies[p].At, Yaw = s.Bodies[p].Yaw };
                fear = Mathf.Max(fear, s.Holder == p ? view.People[p].Dread : 0.75f * Mathf.InverseLerp(9f, 3f, gap));
            }
            if (s.Clock < 12f) fear = Mathf.Max(fear, 0.7f);

            bool still = s.Pace <= 0f || s.Outcome != 0;
            float master = still ? 0f : Master;

            // Its victim's heart.
            float own = view.People[s.Holder].Dread;
            heart -= dt * s.Pace;
            if (own > 0.05f && heart <= 0f && !still)
            {
                heart = Mathf.Lerp(0.95f, 0.36f, own);
                Own(s.Holder, CurseNoise.Heart, 0.4f + 0.6f * own, 0.95f + 0.12f * own);
            }

            // An old house.
            if (!still && (creak -= dt) <= 0f)
            {
                creak = Random.Range(7f, 17f);
                var from = earCount > 0 ? ears[Random.Range(0, earCount)].At : Vector2.zero;
                Shot(Random.value < 0.4f ? CurseNoise.Moan : CurseNoise.Boards, Random.Range(0.12f, 0.3f), Random.Range(-0.8f, 0.8f), Random.Range(0.75f, 1.15f));
            }

            rain.Set((s.Pace > 0f || s.Outcome != 0 ? 0.20f : 0.10f) * Master);
            Around(croak, s.It, s.Frozen > 0f ? 0f : s.Pause > 0f ? 0.5f : 0.8f, 6f, 1f, master, s.Holder);
            Around(clock, clockAt, 0.35f, 3f, 1f, master);
            // The music box runs down when it is in the room with it.
            Around(box, boxAt, 0.42f, 3f, Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(2.5f, 7f, (s.It - boxAt).magnitude)), master);
            var set = Vector2.zero;
            float near = float.MaxValue;
            foreach (var l in House.Lamps)
            {
                if (l.Kind != LampKind.Television) continue;
                var at = new Vector2(l.At.x, l.At.z);
                for (int i = 0; i < earCount; i++) if ((ears[i].At - at).magnitude < near) { near = (ears[i].At - at).magnitude; set = at; }
            }
            Around(tube, set, 0.5f, 2.8f, 1f, near < 99f ? master : 0f);

            hot = Mathf.MoveTowards(hot, still ? 0f : Mathf.Clamp01(fear * 1.15f - 0.1f), dt * (fear > hot ? 1.5f : 0.35f));
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.5f);
            float v = 0.5f * (1f - 0.85f * duck) * (s.Outcome != 0 ? 0.25f : 1f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            dread.Set(v * Mathf.Lerp(0.9f, 0.6f, hot), 1f, 0f, true);
            chase.Set(v * hot, 1f, 0f, true);
        }

        void Around(Loop loop, Vector2 at, float volume, float reach, float pitch, float master, int only = -1)
        {
            float v = volume * Hear(at, reach, out float pan, only);
            loop.Set((v < 0.02f ? 0f : v) * master, pitch, pan);
        }
    }
}
