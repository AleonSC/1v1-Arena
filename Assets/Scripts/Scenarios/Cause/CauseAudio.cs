using TrafficStop.Sim;
using UnityEngine;

namespace TrafficStop
{
    /// <summary>
    /// The sound of a night on a bridge. Each machine makes its own from the state. Split screen has two pairs of ears and one
    /// pair of speakers, so how far away and from which side a thing is heard is worked out here.
    /// </summary>
    public sealed class CauseAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly StopNoise noise;

            public Loop(GameObject host, StopNoise noise) { this.noise = noise; source = Source(host, true); }
            public bool Ready => source.clip != null || (source.clip = CauseSounds.Get(noise)) != null;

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

        struct Ear { public bool Driver; public Vector3 At; public float Yaw, Side; }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop cool, sweat, crickets, river, idle, siren, chatter, passing, rummage, truck;
        readonly AudioSource[] shots = new AudioSource[18];
        readonly Ear[] ears = new Ear[2];
        int earCount, nextShot, foot, talk;
        bool musicOn, wound, both;
        float hot, duck, lastTick = 99f, rev;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public CauseAudio(GameObject host)
        {
            CauseSounds.Prepare();
            cool = new Loop(host, StopNoise.Cool); sweat = new Loop(host, StopNoise.Sweat); crickets = new Loop(host, StopNoise.Crickets); river = new Loop(host, StopNoise.River); idle = new Loop(host, StopNoise.Idle);
            siren = new Loop(host, StopNoise.Siren); chatter = new Loop(host, StopNoise.Chatter); passing = new Loop(host, StopNoise.Passing); rummage = new Loop(host, StopNoise.Rummage); truck = new Loop(host, StopNoise.Truck);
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
                float side = flat.magnitude < 0.3f ? 0f : Mathf.Sin(Mathf.DeltaAngle(ears[i].Yaw, StopSim.Bearing(flat)) * Mathf.Deg2Rad) * 0.7f * Mathf.Clamp01(flat.magnitude / 2f);
                pan = Mathf.Clamp(side + ears[i].Side, -1f, 1f);
            }
            return best;
        }

        void Shot(StopNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.04f)
        {
            var clip = CauseSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        void At(StopNoise n, Vector3 at, float volume, float reach = 5f, float pitch = 1f) => Shot(n, volume * Hear(at, reach, out float pan), pan, pitch);

        /// <summary>Something only one of them hears: straight to their own ears.</summary>
        void Own(bool driver, StopNoise n, float volume, float pitch = 1f)
        {
            for (int i = 0; i < earCount; i++) if (ears[i].Driver == driver) Shot(n, volume, ears[i].Side, pitch, 0f);
        }

        // ---------------------------------------------------------------- things that happen

        /// <summary>What it sounds like to open that one: a latch, cloth, or something with a lid.</summary>
        static StopNoise Lid(int spot)
        {
            switch (spot)
            {
                case Car.UnderMine: case Car.UnderTheirs: case Car.Headrest: case Car.Bear: return StopNoise.Cloth;
                case Car.Burger: case Car.Soda: case Car.CoolBox: case Car.Visor: return StopNoise.Lid;
                default: return StopNoise.Latch;
            }
        }

        public void React(CauseState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What);
            var cop = s.Officer.Eye;
            switch (m.Kind)
            {
                case Happening.Ready: Own(n == 0, StopNoise.Chosen, 0.6f, 1.2f); break;
                case Happening.PulledOver: Shot(StopNoise.Whoop, 0.85f); duck = 0.8f; break;

                // Nobody but the driver may hear where their hands are.
                case Happening.Took: Own(true, StopNoise.Paper, 0.7f); if (n < StopSim.LooseAim) Own(true, StopNoise.Thud, 0.5f, 1.1f); break;
                case Happening.Fumbled: Own(true, StopNoise.Paper, 0.9f, 1.3f); break;
                case Happening.Opened: Own(true, Lid(n), 0.8f); break;
                case Happening.Stashed: Own(true, StopNoise.Thud, 0.8f); Own(true, StopNoise.Chosen, 0.3f, 1.5f); break;
                case Happening.Thrown: Own(true, StopNoise.Toss, 0.8f); break;
                // The officer hears it if it counts; the driver would like to know in any case.
                case Happening.Splash: if (n == 1) Shot(StopNoise.Splash, 0.55f, 0.3f); else Own(true, StopNoise.Splash, 0.4f); Own(true, StopNoise.Chosen, 0.3f, 1.3f); break;
                case Happening.Noise: At(StopNoise.Creak, m.At, 0.9f, 3.5f); break;
                case Happening.Honk: At(StopNoise.Honk, m.At, 1f, 12f); duck = 0.6f; break;

                case Happening.Asked: At(StopNoise.Cop1 + talk++ % 2, m.At, 0.75f, 5f); break;
                case Happening.Stalled: At(StopNoise.Er, m.At, 0.7f, 4f); break;
                case Happening.Right: At(StopNoise.Me1 + talk++ % 2, m.At, 0.7f, 4f); break;
                case Happening.Wrong: At(StopNoise.Me1 + talk++ % 2, m.At, 0.7f, 4f, 1.12f); Own(true, StopNoise.No, 0.4f); Own(false, StopNoise.Hm, 0.6f); break;
                case Happening.Silent: Own(true, StopNoise.No, 0.4f); Own(false, StopNoise.Hm, 0.6f, 0.92f); break;
                case Happening.WroteDown: At(StopNoise.Pen, m.At, 0.6f, 3f); break;
                case Happening.LookThere: At(StopNoise.Gasp, m.At, 0.85f, 5f, 1.1f); break;
                case Happening.Slap: At(StopNoise.Slap, m.At, 1f, 7f); duck = 0.7f; break;
                case Happening.Pressed: At(StopNoise.Cop1 + talk++ % 2, m.At, 0.95f, 5f, 0.88f); duck = 0.4f; break;
                case Happening.PapersDone: At(StopNoise.Beep, m.At, 0.6f, 4f); break;

                // A moment of warning, for whoever is listening. Lights far off don't make a sound.
                case Happening.Warning:
                    switch ((Nuisance)n)
                    {
                        case Nuisance.Radio: At(StopNoise.Static, cop, 0.9f, 7f); break;
                        case Nuisance.Hat: At(StopNoise.Gust, cop, 0.55f, 10f, 0.75f); break;
                        case Nuisance.Siren: At(StopNoise.Beep, m.At, 0.6f, 14f, 0.8f); break;
                    }
                    break;
                case Happening.Trouble:
                    switch ((Nuisance)n)
                    {
                        case Nuisance.Radio: At(StopNoise.Squelch, cop, 0.9f, 6f); break;
                        case Nuisance.Truck: Shot(StopNoise.Horn, 0.75f); break;
                        case Nuisance.Hat: At(StopNoise.Gust, cop, 0.9f, 8f); break;
                        case Nuisance.Siren: At(StopNoise.Zap, m.At, 0.8f, 14f); break;
                    }
                    break;
                case Happening.TroubleOver: if ((Nuisance)n == Nuisance.Radio) At(StopNoise.Squelch, cop, 0.6f, 5f, 1.3f); else if ((Nuisance)n == Nuisance.Hat) At(StopNoise.Cloth, cop, 0.6f, 4f); else if ((Nuisance)n == Nuisance.Siren) At(StopNoise.Latch, cop, 0.7f, 4f); break;
                case Happening.CodeRight: Own(false, StopNoise.Chosen, 0.5f, 0.9f + 0.07f * n); break;
                case Happening.CodeWrong: Own(false, StopNoise.No, 0.6f); break;
                case Happening.HatHop: At(StopNoise.Gust, m.At, 0.6f, 6f, 1.3f); break;
                case Happening.CarPasses: if ((Nuisance)n == Nuisance.Truck) { Shot(StopNoise.Whoosh, 1f); duck = 0.9f; } else At(StopNoise.Gust, m.At, 0.7f, 9f, 1.5f); break;
                case Happening.Spotted: Shot(StopNoise.Sting, 0.6f); break;

                case Happening.LookBegins: Shot(StopNoise.Windows, 0.7f); Shot(StopNoise.Sting, 0.55f, 0f, 0.8f); At(StopNoise.Cop1, cop, 0.7f, 5f, 0.95f); break;
                case Happening.Searching: At(Lid(n), m.At, 0.7f, 3f, 0.9f); break;
                case Happening.Empty: At(StopNoise.Thud, m.At, 0.7f, 4f, 0.8f); Own(false, StopNoise.Hm, 0.5f, 0.9f); break;
                case Happening.Found: Shot(StopNoise.Found, 1f); duck = 1f; break;
                case Happening.LookOver: At(StopNoise.Hm, m.At, 0.6f, 4f, 0.95f); Own(true, StopNoise.Chosen, 0.5f, 0.8f); break;
                case Happening.Sniff: At(StopNoise.Bark, m.At, 1f, 14f); break;
                case Happening.Beat: Own(true, StopNoise.Heart, 0.45f + 0.45f * s.Warm, 0.94f + 0.14f * s.Warm); break;
                case Happening.Missed: Own(true, StopNoise.No, 0.35f, 0.8f); break;
                case Happening.Flinch: At(StopNoise.Gasp, m.At, 1f, 5f); break;
                case Happening.Step: At(StopNoise.Step1 + foot++ % 3, m.At, 0.55f, 3.5f); break;
                case Happening.Over: Shot(n == 1 ? StopNoise.Busted : StopNoise.Away, 0.9f); duck = 1f; break;
            }
        }

        // ---------------------------------------------------------------- what goes on all the time

        public void Update(CauseState s, CauseEye[] eyes, CauseRoad road, float over, float dt)
        {
            CauseSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;

            earCount = 0;
            bool shared = GameManager.ViewportFor(0).HasValue && GameManager.ViewportFor(1).HasValue;
            for (int p = 0; p < 2; p++)
            {
                if (!GameManager.ViewportFor(p).HasValue) continue;
                ears[earCount++] = new Ear { Driver = p != s.Cop, At = eyes[p].At, Yaw = eyes[p].Turn.eulerAngles.y, Side = shared ? (p == 0 ? -0.45f : 0.45f) : 0f };
            }

            bool still = s.Pace <= 0f || s.Outcome != 0;
            float master = still ? 0f : Master, sounds = s.Pace <= 0f ? 0f : Master;

            if (s.Clock < 10f && !still && Mathf.CeilToInt(s.Clock) != Mathf.CeilToInt(lastTick)) Shot(StopNoise.Tick, 0.6f, 0f, s.Clock < 5f ? 1.25f : 1f, 0f);
            lastTick = s.Clock;
            // The driver's window goes down before the talk begins.
            bool winds = s.Phase == Phase.Stop && s.Since > 1.2f;
            if (winds && !wound) At(StopNoise.Windows, Car.Window, 0.4f, 3f, 1.15f);
            wound = winds;
            // The far one with the first question.
            if (s.WindowsDown && !both) At(StopNoise.Windows, Car.FarWindow, 0.45f, 3f);
            both = s.WindowsDown;

            crickets.Set((Drowned(s) ? 0.03f : 0.12f) * sounds);
            river.Set((Drowned(s) ? 0.10f : 0.34f) * sounds, 1f, 0.2f);
            // It idles, more or less, and in the end it goes.
            bool leaves = s.Outcome == 2 && over > 0.7f;
            rev = Mathf.MoveTowards(rev, leaves ? 1f : 0f, dt * 0.7f);
            float heard = Hear(leaves ? new Vector3(0f, 0.6f, 1.2f + 6f * Mathf.Max(0f, over - 0.9f)) : new Vector3(0f, 0.6f, 1.6f), 5f + 14f * rev, out float pan);
            idle.Set((0.20f + 0.6f * rev) * heard * sounds, 0.85f + 0.75f * rev * (1f - 0.25f * Mathf.Repeat(over * 0.6f, 1f)), pan);

            heard = Hear(new Vector3(Car.Cruiser.x, 1.6f, Car.Cruiser.y), 9f, out pan);
            siren.Set(s.Trouble == Nuisance.Siren ? 0.75f * heard * master : 0f, 1f, pan);
            heard = Hear(s.Officer.Eye, 3f, out pan);
            chatter.Set(s.Trouble == Nuisance.Radio ? 0.75f * heard * master : 0f, 1f, pan);
            heard = road.BySize > 0f && road.BySize < 2f ? Hear(road.By, 9f, out pan) : 0f;
            passing.Set(0.65f * heard * sounds, 1f + 0.07f * Mathf.Clamp(-road.By.z * road.ByWay * 0.08f, -1f, 1f), pan);
            heard = road.TruckComes ? Hear(road.TruckAt + Vector3.up, 16f, out pan) : 0f;
            truck.Set(heard * sounds, 1f + 0.08f * Mathf.Clamp(-road.TruckAt.z * 0.06f, -1f, 1f), pan);
            bool digs = s.Phase == Phase.Look && s.Officer.Aim >= 0 && s.Officer.Aim < Car.Spots.Length && s.Officer.Progress > 0f, puts = s.Driver.Doing != Job.None && s.Driver.Which < StopSim.LooseAim;
            if (digs) heard = Hear(Car.Spots[s.Officer.Aim].At, 2.5f, out pan);
            else { heard = 0f; for (int i = 0; i < earCount; i++) if (puts && ears[i].Driver) { heard = 0.7f; pan = ears[i].Side; } }
            rummage.Set(0.6f * heard * master, digs ? 1f : 1.2f, pan);

            Music(s, dt);
        }

        /// <summary>Whether there's something so loud that the rest is lost.</summary>
        static bool Drowned(CauseState s) => s.Outcome == 0 && (s.Trouble == Nuisance.Siren || s.Trouble == Nuisance.Truck);

        /// <summary>Both layers run together; how bad things are decides how much of the second is heard.</summary>
        void Music(CauseState s, float dt)
        {
            if (!musicOn && cool.Ready && sweat.Ready)
            {
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                cool.StartAt(when); sweat.StartAt(when);
            }
            if (!musicOn) return;
            float bad = s.Phase == Phase.Look ? 0.55f + 0.45f * s.Warm : s.Phase == Phase.Stop ? Mathf.Clamp01(Mathf.Max(s.Sure * 2f, s.Interrupted && s.Left > 0 ? 0.85f : s.Driver.Holding ? 0.55f : 0.55f * s.Suspicion)) : 0f;
            float want = s.Outcome != 0 || s.Pace <= 0f && s.Time > 0f ? 0f : s.Phase == Phase.Stop && s.Clock < 20f ? Mathf.Max(0.75f, bad) : bad;
            hot = Mathf.MoveTowards(hot, want, dt * (want > hot ? 2f : 0.4f));
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.5f);
            float v = 0.40f * (1f - 0.8f * duck) * (s.Outcome != 0 ? 0.3f : 1f) * (Drowned(s) ? 0.6f : 1f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            cool.Volume(v * Mathf.Lerp(0.95f, 0.55f, hot) * (s.Phase == Phase.Look ? 0.7f : 1f));
            sweat.Volume(v * hot);
        }
    }
}
