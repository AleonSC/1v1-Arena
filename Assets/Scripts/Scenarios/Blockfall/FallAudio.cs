using Fall.Sim;
using UnityEngine;

namespace Fall
{
    /// <summary>
    /// The sound of the pit. Each machine makes its own from the state. Split screen has two pairs of ears and one pair of
    /// speakers, so how far away and from which side a thing is heard is worked out here.
    /// </summary>
    public sealed class FallAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly FallNoise noise;

            public Loop(GameObject host, FallNoise noise) { this.noise = noise; source = Source(host, true); }
            public bool Ready => source.clip != null || (source.clip = FallSounds.Get(noise)) != null;

            public void Set(float volume, float pitch = 1f, float pan = 0f)
            {
                bool heard = volume > 0.003f && Ready;
                if (heard) { source.volume = Mathf.Clamp01(volume); source.pitch = Mathf.Clamp(pitch, 0.05f, 3f); source.panStereo = pan; }
                if (heard == source.isPlaying) return;
                if (heard) source.Play(); else source.Pause();
            }

            /// <summary>For the music: plays on unheard, to stay in step with the other.</summary>
            public void Volume(float v, float pitch) { source.volume = v; source.pitch = pitch; }
            public void StartAt(double when) => source.PlayScheduled(when);
        }

        struct Ear { public int Who; public Vector3 At; public float Yaw, Side; }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop drive, panic, shaft, rumble;
        readonly Loop[] groan = new Loop[2];
        readonly AudioSource[] shots = new AudioSource[24];
        readonly Ear[] ears = new Ear[2];
        readonly float[] step = new float[2], wallStep = new float[2], dashWait = new float[2];
        int earCount, nextShot, turn, warned;
        bool musicOn;
        float hot, duck, beat, landed, speed = 1f;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public FallAudio(GameObject host)
        {
            FallSounds.Prepare();
            drive = new Loop(host, FallNoise.Drive); panic = new Loop(host, FallNoise.Panic);
            shaft = new Loop(host, FallNoise.Shaft); rumble = new Loop(host, FallNoise.Rumble);
            for (int i = 0; i < 2; i++) groan[i] = new Loop(host, FallNoise.Groan);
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

        void Shot(FallNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = FallSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        void At(FallNoise n, Vector3 at, float volume, float reach = 5f, float pitch = 1f) => Shot(n, volume * Hear(at, reach, out float pan), pan, pitch);

        /// <summary>One of several that are the same thing.</summary>
        FallNoise Any(FallNoise first, int count) => first + turn++ % count;

        /// <summary>Something only one of them hears: straight to their own ears.</summary>
        void Own(int who, FallNoise n, float volume, float pitch = 1f)
        {
            for (int i = 0; i < earCount; i++) if (ears[i].Who == who) Shot(n, volume, ears[i].Side, pitch, 0.02f);
        }

        void Listen(FallState s)
        {
            earCount = 0;
            bool shared = GameManager.ViewportFor(0).HasValue && GameManager.ViewportFor(1).HasValue;
            for (int p = 0; p < 2; p++)
                if (GameManager.ViewportFor(p).HasValue)
                    ears[earCount++] = new Ear { Who = p, At = s.Runners[p].Eye, Yaw = s.Runners[p].Yaw, Side = shared ? (p == 0 ? -0.45f : 0.45f) : 0f };
        }

        // ---------------------------------------------------------------- things that happen

        public void React(FallState s, Moment m)
        {
            Listen(s);
            int who = Mathf.Min(m.Who, 1);
            float voice = who == 0 ? 1f : 1.16f;
            switch (m.Kind)
            {
                case Happening.Landed:
                    float hard = Mathf.Clamp01(-m.Way.y / 24f);
                    At(Any(FallNoise.Thud1, 3), m.At, 0.55f + 0.45f * hard, 9f, 0.92f + 0.12f * hard);
                    if (m.Who < 2) duck = Mathf.Max(duck, 0.4f);
                    break;
                case Happening.Dropped:
                    // When a whole layer comes down, a few of them say it all.
                    if (landed > 0.3f) break;
                    landed += 0.08f;
                    At(FallNoise.Clack, m.At, 0.5f, 7f, Random.Range(0.9f, 1.15f));
                    break;
                case Happening.Filled: Shot(FallNoise.Filled, 0.35f, 0f, 1f + 0.08f * (m.What - 1), 0f); break;
                case Happening.Cleared: At(FallNoise.Burst, m.At, 1f, 14f, 1.05f - 0.05f * m.What); duck = Mathf.Max(duck, 0.6f); break;
                case Happening.Level: Shot(FallNoise.Level, 0.42f, 0f, 1f + 0.03f * Mathf.Min(m.What, 10), 0f); duck = Mathf.Max(duck, 0.5f); break;
                case Happening.Jumped: At(FallNoise.Jump, m.At, 0.4f, 4f); break;
                case Happening.Touched: At(FallNoise.Land, m.At, Mathf.Clamp01(-m.Way.y / 16f) * 0.8f, 5f, 1.1f - 0.012f * -m.Way.y); if (m.Way.y < -17f) At(FallNoise.Oof1, m.At, 0.4f, 5f, voice); break;
                case Happening.Kicked: At(FallNoise.Kick, m.At, 0.6f, 5f); break;
                case Happening.Climbed: At(FallNoise.Climb, m.At, 0.55f, 4f); break;
                case Happening.Dashed: At(FallNoise.Dash, m.At, 0.65f, 5f); break;
                case Happening.Shoved: At(FallNoise.Shove, m.At, 1f, 9f); At(Any(FallNoise.Oof1, 2), m.At, 0.8f, 8f, voice); break;
                case Happening.Whiffed: At(FallNoise.Whiff, m.At, 0.45f, 4f); break;
                case Happening.Cracked: At(Any(FallNoise.Crack1, 2), m.At, 0.9f, 7f, 1f + 0.06f * m.What); break;
                case Happening.Broke: At(FallNoise.Break, m.At, 1f, 10f); break;
                case Happening.Roof: At(FallNoise.Cave, m.At, 1f, 9f); break;
                case Happening.Gold: At(FallNoise.Chime, m.At, 0.8f, 16f); break;
                case Happening.Taken: Own(who, FallNoise.Take, 0.7f); Own(1 - who, FallNoise.Squash, 0.35f, 0.8f); break;
                case Happening.Squashed: At(FallNoise.Squash, m.At, 0.6f, 12f); break;
                case Happening.Called: Shot(FallNoise.Siren, 0.35f, 0f, 1f, 0f); At(FallNoise.Whoosh, m.At, 1f, 14f); duck = Mathf.Max(duck, 0.6f); break;
                case Happening.Close: At(FallNoise.Close, m.At, 0.9f, 5f); At(FallNoise.Oof2, m.At, 0.5f, 5f, voice * 1.1f); break;
                case Happening.Crushed: Shot(FallNoise.Crush, 0.95f, 0f, 1f, 0f); duck = 1f; if (s.Outcome == 1 || s.Outcome == 2) Own(s.Outcome - 1, FallNoise.Win, 0.55f); break;
            }
        }

        // ---------------------------------------------------------------- what goes on all the time

        public void Update(FallState s, FallDanger danger, float dt)
        {
            FallSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            Listen(s);
            landed = Mathf.Max(0f, landed - dt);
            float long_ = Rules.Beat(s.Level), fast = Mathf.Clamp01((0.62f - long_) / 0.5f);
            shaft.Set(0.20f * Master);
            rumble.Set((s.Going ? 0.42f : 0.15f) * fast * Master, 0.8f + 0.5f * fast);

            // Everything goes down one, with a clunk, from the nearest thing up there.
            if (s.Beat < beat - 0.5f && s.Going && fast < 1f && dt > 0f && earCount > 0)
            {
                float best = 0f; var from = Vector3.zero;
                foreach (var m in s.Bodies)
                    if (!m.Loose && !m.Slam && m.Wait <= 0f)
                    {
                        var at = new Vector3(Pit.Middle(m.X), m.Y * Rules.Cell, Pit.Middle(m.Z));
                        float v = Hear(at, 9f, out _);
                        if (v > best) { best = v; from = at; }
                    }
                if (best > 0f) At(FallNoise.Clunk, from, 0.55f * (1f - fast), 9f, 0.95f + 0.1f * (turn++ % 2));
            }
            beat = s.Beat;

            for (int i = 0; i < 2; i++)
            {
                var r = s.Runners[i];
                float heard = Hear(r.At, 5f, out float pan);
                int feet = Mathf.FloorToInt(r.Stride / FallPose.Step);
                if (feet != Mathf.FloorToInt(step[i] / FallPose.Step) && r.Grounded && s.Going && dt > 0f) At(Any(FallNoise.Step1, 3), r.At, 0.42f, 4f);
                step[i] = r.Stride;
                // Along a wall the rules don't count steps.
                wallStep[i] += r.Wall > 0 && s.Going ? dt * Rules.WallSpeed / FallPose.Step : 0f;
                if (wallStep[i] > 1f) { wallStep[i] -= 1f; At(Any(FallNoise.Step1, 3), r.At, 0.5f, 4f, 1.15f); }
                float shaking = r.Dead || !s.Going ? 0f : Mathf.Clamp01((r.Roof - Rules.Hide + Rules.Warn) / Rules.Warn);
                groan[i].Set(shaking * heard * 0.8f * Master, 0.8f + 0.5f * shaking, pan);
                if (dashWait[i] > 0f && r.DashWait <= 0f && s.Going) Own(i, FallNoise.Ready, 0.14f);
                dashWait[i] = r.DashWait;

                // Something is right over them: quick high ticks, to their ears alone.
                if (!s.Going || r.Dead) continue;
                float left = danger.Above(r.At, s.Pit, long_, s.Beat, out var what);
                if (what != null && left < 1.7f && Time.frameCount > warned) { warned = Time.frameCount + Mathf.Max(4, (int)(0.13f / Mathf.Max(Time.deltaTime, 0.004f))); Own(i, FallNoise.Ready, 0.22f + 0.2f * (1f - left / 1.7f), 1.5f); }
            }
            Music(s, dt);
        }

        /// <summary>Both layers run together. The higher the level, the more of the second, and the quicker both.</summary>
        void Music(FallState s, float dt)
        {
            if (!musicOn && drive.Ready && panic.Ready)
            {
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                drive.StartAt(when); panic.StartAt(when);
            }
            if (!musicOn) return;
            hot = Mathf.MoveTowards(hot, s.Going ? Mathf.Clamp01((s.Level - 1.5f) / 3f) : 0f, dt * 0.4f);
            speed = Mathf.MoveTowards(speed, s.Going ? 1f + 0.032f * Mathf.Min(s.Level - 1, 11) : 0.86f, dt * (s.Going ? 0.05f : 0.35f));
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.8f);
            float v = 0.30f * (1f - 0.6f * duck) * (s.Going ? 1f : 0.5f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            drive.Volume(v, speed);
            panic.Volume(v * 0.85f * hot, speed);
        }
    }
}
