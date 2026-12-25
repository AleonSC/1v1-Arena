using Ships.Sim;
using UnityEngine;

namespace Ships
{
    /// <summary>
    /// The sound of the fight. Each machine makes its own from the state. Split screen has two pairs of ears and one pair of
    /// speakers, so how far away and from which side a thing is heard is worked out here.
    /// </summary>
    public sealed class ShipAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly ShipNoise noise;

            public Loop(GameObject host, ShipNoise noise) { this.noise = noise; source = Source(host, true); }
            public bool Ready => source.clip != null || (source.clip = ShipSounds.Get(noise)) != null;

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

        struct Ear { public int Who; public Vector2 At; public float Yaw, Side; }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop shanty, battle, waves, wind, rain;
        readonly Loop[] pour = new Loop[2];
        readonly AudioSource[] shots = new AudioSource[20];
        readonly Ear[] ears = new Ear[2];
        readonly float[] creak = { 1.5f, 2.8f }, hauled = new float[2], step = new float[2], spoke = new float[2];
        readonly int[] passed = new int[ShipSim.MostBalls];
        int earCount, nextShot, turn;
        bool musicOn;
        float hot, duck, lastTick = 99f, thunder = -1f, gull = 3f;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public ShipAudio(GameObject host)
        {
            ShipSounds.Prepare();
            shanty = new Loop(host, ShipNoise.Shanty); battle = new Loop(host, ShipNoise.Battle);
            waves = new Loop(host, ShipNoise.Waves); wind = new Loop(host, ShipNoise.Wind); rain = new Loop(host, ShipNoise.Rain);
            for (int i = 0; i < 2; i++) pour[i] = new Loop(host, ShipNoise.Pour);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        // ---------------------------------------------------------------- hearing

        /// <summary>How loud something is, and from which side, for whoever hears it best.</summary>
        float Hear(Vector2 at, float reach, out float pan)
        {
            float best = 0f;
            pan = 0f;
            for (int i = 0; i < earCount; i++)
            {
                var to = at - ears[i].At;
                float d = to.magnitude, v = 1f / (1f + d * d / (reach * reach));
                if (v <= best) continue;
                best = v;
                float side = d < 0.4f ? 0f : Mathf.Sin(Mathf.DeltaAngle(ears[i].Yaw, Geo.YawOf(to)) * Mathf.Deg2Rad) * 0.7f * Mathf.Clamp01(d / 2f);
                pan = Mathf.Clamp(side + ears[i].Side, -1f, 1f);
            }
            return best;
        }

        void Shot(ShipNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = ShipSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        void At(ShipNoise n, Vector3 at, float volume, float reach = 5f, float pitch = 1f) => Shot(n, volume * Hear(Geo.Flat(at), reach, out float pan), pan, pitch);

        /// <summary>One of several that are the same thing.</summary>
        ShipNoise Any(ShipNoise first, int count) => first + turn++ % count;

        /// <summary>Something only one of them hears: straight to their own ears.</summary>
        void Own(int who, ShipNoise n, float volume, float pitch = 1f)
        {
            for (int i = 0; i < earCount; i++) if (ears[i].Who == who) Shot(n, volume, ears[i].Side, pitch, 0.04f);
        }

        void Listen(ShipState s)
        {
            earCount = 0;
            bool shared = GameManager.ViewportFor(0).HasValue && GameManager.ViewportFor(1).HasValue;
            for (int p = 0; p < 2; p++)
                if (GameManager.ViewportFor(p).HasValue)
                    ears[earCount++] = new Ear { Who = p, At = Geo.Flat(s.Lies[p].Out(s.Ships[p].Eye)), Yaw = s.Ships[p].Yaw + s.Ships[p].LookYaw, Side = shared ? (p == 0 ? -0.45f : 0.45f) : 0f };
        }

        // ---------------------------------------------------------------- things that happen

        public void React(ShipState s, Moment m)
        {
            Listen(s);
            switch (m.Kind)
            {
                case Happening.Shot: At(Any(ShipNoise.Cannon1, 2), m.At, 1f, 45f); duck = Mathf.Max(duck, 0.6f); break;
                case Happening.Holed: At(Any(ShipNoise.Hit1, 2), m.At, 1f, 34f); duck = Mathf.Max(duck, 0.7f); break;
                case Happening.Splash: At(ShipNoise.Splash, m.At, 0.9f, 17f); break;
                case Happening.OnRock: At(ShipNoise.Stone, m.At, 0.9f, 22f); break;
                case Happening.Ripped: At(ShipNoise.Rip, m.At, 0.8f, 16f); break;
                case Happening.Floored: At(ShipNoise.Gasp, m.At, 0.8f, 5f); break;
                case Happening.Scoop: At(ShipNoise.Scoop, m.At, 0.65f, 4f); break;
                case Happening.Thrown: At(ShipNoise.Throw, m.At, 0.25f + 0.5f * m.What / 100f, 5f); break;
                case Happening.Took: Own(m.Who, ShipNoise.Hold, 0.6f); break;
                case Happening.LetGo: Own(m.Who, ShipNoise.LetGo, 0.4f); break;
                case Happening.Loaded: At(ShipNoise.Loaded, m.At, 0.8f, 6f); break;
                case Happening.Rammed: case Happening.Aground: At(ShipNoise.Crunch, m.At, 1f, 25f); duck = 0.8f; break;
                case Happening.Squall: Shot(ShipNoise.Bell, 0.5f, 0f, 1f, 0f); Shot(ShipNoise.Thunder, 0.8f, 0f, 1f, 0f); break;
                case Happening.Sunk: At(ShipNoise.Groan, m.At, 1f, 60f); At(ShipNoise.Splash, m.At, 1f, 60f, 0.6f); duck = 1f; break;
            }
        }

        // ---------------------------------------------------------------- what goes on all the time

        public void Update(ShipState s, ShipAir air, float dt)
        {
            ShipSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            Listen(s);
            bool still = s.Clock >= Rules.Seconds; // people are reading
            float bad = s.Squall, calm = still ? 0.5f : 1f, fast = 0f;
            for (int i = 0; i < earCount; i++) fast = Mathf.Max(fast, s.Ships[ears[i].Who].Speed / Rules.TopSpeed);
            waves.Set((0.22f + 0.16f * fast + 0.25f * bad) * Master * calm, 0.9f + 0.2f * bad);
            wind.Set((0.05f + 0.05f * fast + 0.3f * bad) * Master * calm, 0.9f + 0.25f * bad);
            rain.Set(0.24f * bad * Master);
            if (air.Struck) thunder = Random.Range(0.5f, 1.8f);
            if (thunder > 0f && (thunder -= dt) <= 0f) Shot(ShipNoise.Thunder, 0.75f, Random.Range(-0.4f, 0.4f), Random.Range(0.85f, 1.1f));

            for (int i = 0; i < 2; i++)
            {
                var ship = s.Ships[i];
                float mine = 0f, at = 0f, flow = 0f;
                for (int k = 0; k < earCount; k++) if (ears[k].Who == i) { mine = 1f; at = ears[k].Side; }
                for (int k = 0; k < ship.HoleCount; k++) flow += ship.Holes[k].Flow;
                bool down = Hull.Floor(ship.Spot) < 0.3f;
                pour[i].Set(mine * Master * Mathf.Clamp01(flow * 0.35f) * (down ? 0.55f : 0.32f) * (ship.Sinking > 2f ? 0f : 1f), 0.85f + 0.2f * Mathf.Clamp01(flow / 4f), at);
                if (mine <= 0f || dt <= 0f || ship.Sinking > 0f) continue;

                // Feet, on planks or in water.
                int feet = Mathf.FloorToInt(ship.Stride / Mathf.PI);
                if (feet != Mathf.FloorToInt(step[i] / Mathf.PI) && ship.Post == Post.Deck) Own(i, ship.Wading > 0.05f ? Any(ShipNoise.Wade1, 2) : Any(ShipNoise.Step1, 3), ship.Wading > 0.05f ? 0.4f : 0.34f);
                step[i] = ship.Stride;
                // Spokes going by, and a gun being hauled out.
                float turned = ship.Rudder * ShipBody.WheelTurn / 22.5f;
                if (Mathf.FloorToInt(turned) != Mathf.FloorToInt(spoke[i])) Own(i, ShipNoise.Spoke, 0.28f);
                spoke[i] = turned;
                float pulls = ship.Manned != null && !ship.Manned.Ready ? ship.Manned.Load * ShipBody.Hauls + 0.7f : 0f; // see ShipBody.Pull
                if (pulls >= 1f && Mathf.FloorToInt(pulls) != Mathf.FloorToInt(hauled[i])) Own(i, ShipNoise.Haul, 0.5f);
                hauled[i] = pulls;
                // The more water in it, the more a ship complains.
                if ((creak[i] -= dt * (1f + 1.6f * ship.Flood + bad)) <= 0f) { creak[i] = Random.Range(2.2f, 5.5f); Own(i, Any(ShipNoise.Creak1, 3), 0.16f + 0.25f * ship.Flood + 0.1f * bad, Random.Range(0.8f, 1.1f)); }
            }

            // A ball that only just misses somebody.
            for (int b = 0; b < s.Balls.Length; b++)
            {
                var ball = s.Balls[b];
                if (!ball.Flying || passed[b] == ball.Number) continue;
                for (int k = 0; k < earCount; k++)
                {
                    if (ears[k].Who == ball.Who || (Geo.Flat(ball.At) - ears[k].At).magnitude > 11f) continue;
                    passed[b] = ball.Number;
                    At(ShipNoise.Whistle, ball.At, 0.8f, 9f);
                    break;
                }
            }
            if ((gull -= dt) <= 0f) { gull = Random.Range(3f, 9f); if (bad < 0.3f) At(Any(ShipNoise.Gull1, 2), new Vector3(0f, 0f, Sea.LighthouseAt.y), 0.35f, 40f, Random.Range(0.9f, 1.1f)); }
            if (s.Clock < 10f && s.Outcome == 0 && Mathf.CeilToInt(s.Clock) != Mathf.CeilToInt(lastTick)) Shot(ShipNoise.Tick, 0.6f, 0f, s.Clock < 4f ? 1.25f : 1f, 0f);
            lastTick = s.Clock;
            Music(s, dt);
        }

        /// <summary>Both layers run together; how badly it's going and how close they are decide how much of the second is heard.</summary>
        void Music(ShipState s, float dt)
        {
            if (!musicOn && shanty.Ready && battle.Ready)
            {
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                shanty.StartAt(when); battle.StartAt(when);
            }
            if (!musicOn) return;
            float apart = (s.Ships[0].At - s.Ships[1].At).magnitude, worst = Mathf.Max(s.Ships[0].Flood, s.Ships[1].Flood);
            bool begun = s.MomentCount > 0;
            float want = s.Outcome != 0 || !begun ? 0f : Mathf.Clamp01(Mathf.InverseLerp(85f, 40f, apart) * 0.75f + worst * 0.7f + s.Squall * 0.6f);
            hot = Mathf.MoveTowards(hot, want, dt * (want > hot ? 0.5f : 0.15f));
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.8f);
            float v = 0.34f * (1f - 0.6f * duck) * (s.Outcome != 0 ? 0.4f : 1f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            shanty.Volume(v * (1f - 0.35f * hot));
            battle.Volume(v * hot);
        }
    }
}
