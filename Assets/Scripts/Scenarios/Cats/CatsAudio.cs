using Cats.Sim;
using UnityEngine;

namespace Cats
{
    /// <summary>
    /// The sound of the garden. Each machine makes its own from the state. Split screen has two pairs of ears and one pair of
    /// speakers, so how far away and from which side a thing is heard is worked out here.
    /// </summary>
    public sealed class CatsAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly CatNoise noise;

            public Loop(GameObject host, CatNoise noise) { this.noise = noise; source = Source(host, true); }
            public bool Ready => source.clip != null || (source.clip = CatsSounds.Get(noise)) != null;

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

        struct Ear { public int Cat; public Vector3 At; public float Yaw, Side; }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop stroll, hunt, birds, water, wings, scrub;
        readonly Loop[] purrs = new Loop[2];
        readonly AudioSource[] shots = new AudioSource[18];
        readonly Ear[] ears = new Ear[2];
        readonly float[] bell = new float[2], purring = new float[2];
        int earCount, nextShot, foot;
        bool musicOn;
        float hot, duck, lastTick = 99f, talk;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public CatsAudio(GameObject host)
        {
            CatsSounds.Prepare();
            stroll = new Loop(host, CatNoise.Stroll); hunt = new Loop(host, CatNoise.Hunt); birds = new Loop(host, CatNoise.Birds);
            water = new Loop(host, CatNoise.Water); wings = new Loop(host, CatNoise.Wings); scrub = new Loop(host, CatNoise.Scrub);
            for (int i = 0; i < 2; i++) purrs[i] = new Loop(host, CatNoise.Purr);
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
                var flat = new Vector2(to.x, to.z);
                float side = flat.magnitude < 0.2f ? 0f : Mathf.Sin(Mathf.DeltaAngle(ears[i].Yaw, Garden.Bearing(flat)) * Mathf.Deg2Rad) * 0.7f * Mathf.Clamp01(flat.magnitude / 2f);
                pan = Mathf.Clamp(side + ears[i].Side, -1f, 1f);
            }
            return best;
        }

        void Shot(CatNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = CatsSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        void At(CatNoise n, Moment m, float volume, float reach = 4f, float pitch = 1f) => Shot(n, volume * Hear(new Vector3(m.At.x, m.High + 0.2f, m.At.y), reach, out float pan), pan, pitch);

        /// <summary>Something only one of them hears: straight to their own ears.</summary>
        void Own(int cat, CatNoise n, float volume, float pitch = 1f)
        {
            for (int i = 0; i < earCount; i++) if (ears[i].Cat == cat) Shot(n, volume, ears[i].Side, pitch, 0f);
        }

        // ---------------------------------------------------------------- things that happen

        /// <summary>The grey one has the deeper voice.</summary>
        static float Voice(int cat) => cat == 1 ? 0.86f : 1.05f;

        void Cry(Moment m, Kind kind, float loud)
        {
            switch (kind)
            {
                case Kind.Mouse: At(CatNoise.Squeak1 + foot++ % 2, m, 0.7f * loud); break;
                case Kind.Sparrow: At(CatNoise.Chirp1 + foot++ % 2, m, 0.6f * loud, 6f); break;
                case Kind.Rat: At(CatNoise.RatSqueal, m, 0.8f * loud, 5f); break;
                case Kind.Butterfly: At(CatNoise.Flutter, m, 0.4f * loud, 3f); break;
                case Kind.Fish: At(CatNoise.Plop, m, 0.6f * loud); break;
            }
        }

        public void React(CatsState s, Moment m)
        {
            var kind = (Kind)Mathf.Clamp(Mathf.RoundToInt(m.What), 0, (int)Kind.Count - 1);
            switch (m.Kind)
            {
                case Happening.Step:
                    bool grass = Garden.Long(m.At) > 0.3f, wood = m.High > 0.1f;
                    if (grass) At(CatNoise.Rustle1 + foot++ % 2, m, 0.20f + 0.35f * m.What, 3.2f);
                    else At(wood ? CatNoise.Wood1 + foot++ % 2 : CatNoise.Paw1 + foot++ % 3, m, wood ? 0.10f + 0.30f * m.What : 0.10f + 0.35f * m.What, 2.6f);
                    break;
                case Happening.Jump: At(CatNoise.Jump, m, 0.45f); break;
                case Happening.Land: At(CatNoise.Land, m, 0.25f + 0.55f * m.What); break;
                case Happening.Pounce: At(CatNoise.Leap, m, 0.55f + 0.35f * m.What); break;
                case Happening.Miss: At(CatNoise.Miss, m, 0.8f); break;
                case Happening.Caught: At(CatNoise.Grab, m, 1f, 5f); Cry(m, kind, 0.8f); Own(m.Who, CatNoise.Point, 0.45f); duck = 0.3f; break;
                case Happening.Snatched: At(CatNoise.Grab, m, 1f, 5f); Own(m.Who, CatNoise.Point, 0.6f); At(CatNoise.Yowl, m, 0.5f, 5f, Voice(1 - m.Who)); duck = 0.4f; break;
                case Happening.Dropped: At(CatNoise.Drop, m, 0.6f); break;
                case Happening.Swat: At(CatNoise.Swish, m, 0.5f); break;
                case Happening.SwatHit: At(CatNoise.Slap, m, 0.95f, 5f); At(CatNoise.Hiss, m, 0.5f, 5f, Voice(1 - m.Who)); duck = 0.4f; break;
                case Happening.Tackle: At(CatNoise.Tackle, m, 1f, 6f); At(CatNoise.Yowl, m, 0.8f, 6f, Voice(1 - m.Who)); duck = 0.6f; break;
                case Happening.Bitten: At(CatNoise.RatBite, m, 1f, 5f); At(CatNoise.Yowl, m, 0.8f, 6f, Voice(m.Who) * 1.12f); duck = 0.5f; break;
                case Happening.Splash: At(CatNoise.Splash1 + foot++ % 2, m, 0.25f + 0.6f * m.What, 5f, 1.25f - 0.35f * m.What); break;
                case Happening.Dive: At(CatNoise.Plop, m, 0.5f, 4f); break;
                case Happening.Shake: At(CatNoise.Shake, m, 0.8f); break;
                case Happening.Meow: At(CatNoise.Meow1 + foot++ % 3, m, 0.85f, 10f, Voice(m.Who) * (m.What > 0.5f ? 0.88f : 1f)); break; // it isn't easy with your mouth full
                case Happening.Called: if (talk <= 0f) { At(CatNoise.Hm, m, 0.7f, 8f); talk = 1.5f; } break;
                case Happening.Given:
                    At(CatNoise.Given, m, 0.8f, 12f);
                    At(kind == Kind.Rat ? CatNoise.Eek : CatNoise.Aww, m, 0.65f, 9f); talk = 2f;
                    if (m.Who >= 0 && m.Who < 2) purring[m.Who] = 4f;
                    duck = 0.7f;
                    break;
                case Happening.Alarm: Cry(m, kind, 0.4f); break;
                case Happening.Flee: Cry(m, kind, 0.8f); if (kind == Kind.Mouse || kind == Kind.Rat) At(CatNoise.Scurry, m, 0.6f); break;
                case Happening.TakeOff: At(CatNoise.Flap, m, 0.8f, 6f); Cry(m, Kind.Sparrow, 0.7f); break;
                case Happening.Hid: At(CatNoise.Scurry, m, 0.5f, 3f, 1.15f); break;
                case Happening.Peep: At(CatNoise.Squeak1 + foot++ % 2, m, 0.22f, 3.5f, 1.2f); break;
                case Happening.Recovered: Cry(m, kind, 0.6f); break;
                case Happening.Rush: case Happening.Overtime: Shot(CatNoise.Rush, 0.8f, 0f, m.Kind == Happening.Overtime ? 1.12f : 1f, 0f); duck = 0.6f; break;
                case Happening.Over: Shot(s.Winner < 0 || GameManager.LocalPlayer >= 0 && GameManager.LocalPlayer != s.Winner ? CatNoise.Over : CatNoise.Win, 0.95f, 0f, 1f, 0f); duck = 1f; break;
            }
        }

        // ---------------------------------------------------------------- what goes on all the time

        public void Update(CatsState s, Camera[] cams, CatsOwner owner, float over, float dt)
        {
            CatsSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;

            earCount = 0;
            bool shared = GameManager.ViewportFor(0).HasValue && GameManager.ViewportFor(1).HasValue;
            for (int p = 0; p < 2; p++)
            {
                if (!GameManager.ViewportFor(p).HasValue) continue;
                var c = s.Cats[p];
                // From the cat's own ears, more or less, but turned the way the camera looks.
                ears[earCount++] = new Ear { Cat = p, At = Vector3.Lerp(new Vector3(c.At.x, c.High + 0.3f, c.At.y), cams[p].transform.position, 0.3f), Yaw = cams[p].transform.eulerAngles.y, Side = shared ? (p == 0 ? -0.45f : 0.45f) : 0f };
            }

            bool still = s.Pace <= 0f;
            float master = still ? 0f : Master, go = dt * Mathf.Min(1f, s.Pace), pan;
            talk -= go;

            if (s.Clock < 10f && !still && !s.Over && Mathf.CeilToInt(s.Clock) != Mathf.CeilToInt(lastTick)) Shot(CatNoise.Tick, 0.6f, 0f, s.Clock < 5f ? 1.25f : 1f, 0f);
            lastTick = s.Clock;

            birds.Set(0.32f * (s.Over ? 0.6f : 1f) * master);
            var o = s.Owner;
            var by = new Vector3(o.At.x, 1f, o.At.y);
            water.Set(owner.Pours ? 0.5f * Hear(by, 4f, out pan) * master : 0f);
            bool digs = o.Mood == Mood.Chore && o.Going.sqrMagnitude < 0.05f && o.Chore >= 0 && o.Chore < Garden.Chores.Length && (Garden.Chores[o.Chore].What == Garden.Chore.Weed || Garden.Chores[o.Chore].What == Garden.Chore.Wash);
            float heard = Hear(by, 3f, out pan);
            scrub.Set(digs ? 0.30f * heard * master : 0f, 1f, pan);

            // Whoever flies nearest.
            float best = 0f, side = 0f;
            foreach (var p in s.Prey)
            {
                if (p.Kind != Kind.Sparrow || p.State != Life.Fly) continue;
                heard = Hear(new Vector3(p.At.x, p.High, p.At.y), 2.5f, out pan);
                if (heard > best) { best = heard; side = pan; }
            }
            wings.Set(0.5f * best * master, 1f, side);

            for (int i = 0; i < 2; i++)
            {
                var c = s.Cats[i];
                // The bell on the collar: it gives a cat away as soon as it hurries. Each has its own note.
                float speed = c.Going.magnitude;
                bell[i] -= go * speed;
                if (speed > 3.2f && bell[i] <= 0f && !c.Sneaking && !s.Over)
                {
                    bell[i] = 2.1f;
                    Shot(CatNoise.Bell, 0.28f * Hear(new Vector3(c.At.x, c.High, c.At.y), 5f, out pan), pan, i == 0 ? 1.1f : 0.9f);
                }
                purring[i] = Mathf.Max(0f, purring[i] - go);
                bool glad = purring[i] > 0f || s.Over && s.Winner != 1 - i;
                heard = Hear(new Vector3(c.At.x, c.High + 0.2f, c.At.y), 2f, out pan);
                purrs[i].Set(glad ? 0.55f * heard * Mathf.Clamp01(s.Over ? over : purring[i]) * master : 0f, i == 0 ? 1.06f : 0.92f, pan);
            }

            // How near anyone is to a catch, or to losing one.
            float hunting = 0f;
            for (int i = 0; i < 2; i++)
            {
                var c = s.Cats[i];
                float want = c.Carry >= 0 ? 0.8f : c.Doing == Doing.Wind || c.Doing == Doing.Leap ? 0.7f : c.Zoom > 0f ? 0.6f : c.Sneaking ? 0.25f : 0f;
                if (GameManager.ViewportFor(i).HasValue) hunting = Mathf.Max(hunting, want);
            }
            Music(s, dt, s.Rush || s.Overtime ? 1f : hunting);
        }

        /// <summary>Both layers run together; how much is going on decides how much of the second is heard.</summary>
        void Music(CatsState s, float dt, float busy)
        {
            if (!musicOn && stroll.Ready && hunt.Ready)
            {
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                stroll.StartAt(when); hunt.StartAt(when);
            }
            if (!musicOn) return;
            float want = s.Over || s.Pace <= 0f && s.Time > 0f ? 0f : busy;
            hot = Mathf.MoveTowards(hot, want, dt * (want > hot ? 1.6f : 0.3f));
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.5f);
            float v = 0.36f * (1f - 0.75f * duck) * (s.Over ? 0.5f : 1f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            stroll.Volume(v * Mathf.Lerp(0.95f, 0.75f, hot));
            hunt.Volume(v * 0.9f * hot);
        }
    }
}
