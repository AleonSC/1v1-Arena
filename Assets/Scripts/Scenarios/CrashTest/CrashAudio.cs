using Crash.Sim;
using UnityEngine;

namespace Crash
{
    /// <summary>
    /// The sound of the fight. Each machine makes its own from the state. How far away and from which side a thing is heard is worked out here.
    /// </summary>
    public sealed class CrashAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly CrashNoise noise;

            public Loop(GameObject host, CrashNoise noise) { this.noise = noise; source = Source(host, true); }
            public bool Ready => source.clip != null || (source.clip = CrashSounds.Get(noise)) != null;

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

        struct Ear { public int Who; public Vector2 At; public float Yaw; }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop pulse, heat, hum, rail, rocket;
        readonly Loop[] breath = new Loop[2];
        readonly AudioSource[] shots = new AudioSource[18];
        readonly Ear[] ears = new Ear[2];
        readonly float[] heart = new float[2];
        int earCount, nextShot, turn;
        bool musicOn;
        float hot, duck, lastTick = 99f;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public CrashAudio(GameObject host)
        {
            CrashSounds.Prepare();
            pulse = new Loop(host, CrashNoise.Pulse); heat = new Loop(host, CrashNoise.Heat); hum = new Loop(host, CrashNoise.Hum); rail = new Loop(host, CrashNoise.Rail); rocket = new Loop(host, CrashNoise.Rocket);
            for (int i = 0; i < 2; i++) breath[i] = new Loop(host, CrashNoise.Breath);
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
                float side = d < 0.4f ? 0f : Mathf.Sin(Mathf.DeltaAngle(ears[i].Yaw, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg) * Mathf.Deg2Rad) * 0.7f * Mathf.Clamp01(d / 2f);
                pan = side;
            }
            return best;
        }

        void Shot(CrashNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = CrashSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        void At(CrashNoise n, Vector3 at, float volume, float reach = 5f, float pitch = 1f) => Shot(n, volume * Hear(Geo.Flat(at), reach, out float pan), pan, pitch);

        /// <summary>One of several that are the same thing.</summary>
        CrashNoise Any(CrashNoise first, int count) => first + turn++ % count;

        /// <summary>Something only one of them hears: straight to their own ears.</summary>
        void Own(int who, CrashNoise n, float volume, float pitch = 1f)
        {
            for (int i = 0; i < earCount; i++) if (ears[i].Who == who) Shot(n, volume, 0f, pitch, 0f);
        }

        // ---------------------------------------------------------------- things that happen

        public void React(CrashState s, Moment m)
        {
            Listen(s);
            switch (m.Kind)
            {
                case Happening.Footstep: At(Any(CrashNoise.Step1, 3), m.At, 0.12f + 0.45f * m.What / 100f, 4f); break;
                case Happening.Drag: At(CrashNoise.Drag, m.At, 0.42f, 4f); break;
                case Happening.Jab: At(Any(CrashNoise.Swing1, 2), m.At, 0.5f, 3f); break;
                case Happening.Stab:
                    At(Any(CrashNoise.Stab1, 2), m.At, 1f, 6f, m.What == (int)Part.Head ? 1.15f : 1f);
                    At(Any(CrashNoise.Grunt1, 2), m.At, 0.7f, 5f, m.Who == 0 ? 1f : 1.12f);
                    duck = Mathf.Max(duck, 0.5f);
                    break;
                case Happening.Block: At(Any(CrashNoise.Block1, 2), m.At, 0.9f, 7f); break;
                case Happening.Clash: At(CrashNoise.Clash, m.At, 0.95f, 8f); break;
                case Happening.Beat: At(CrashNoise.Beat, m.At, 0.85f, 7f); break;
                case Happening.Parry: At(CrashNoise.Parry, m.At, 1f, 9f); duck = Mathf.Max(duck, 0.6f); break;
                case Happening.Feint: At(Any(CrashNoise.Swing1, 2), m.At, 0.2f, 2.5f, 0.8f); break;
                case Happening.Stumble: At(CrashNoise.Drag, m.At, 0.6f, 5f); At(Any(CrashNoise.Step1, 3), m.At, 0.6f, 5f, 0.8f); break;
                case Happening.SledAlarm: At(CrashNoise.Alarm, m.At, 0.6f, 16f); duck = Mathf.Max(duck, 0.6f); break;
                case Happening.SledGo: At(CrashNoise.Bump, m.At, 0.8f, 14f, 0.7f); break;
                case Happening.SledHit: At(CrashNoise.Rammed, m.At, 1f, 10f); At(Any(CrashNoise.Grunt1, 2), m.At, 0.8f, 6f, 0.9f); duck = 1f; break;
                case Happening.SledStop: At(CrashNoise.Slam, m.At, 0.9f, 12f); break;
                case Happening.Thunk: At(CrashNoise.Thunk, m.At, 0.75f, 5f); break;
                case Happening.LimbLost: At(CrashNoise.Crack, m.At, 1f, 7f); duck = 1f; break;
                case Happening.KnifeSwapped: At(CrashNoise.Swap, m.At, 0.7f); break;
                case Happening.ShieldDropped: At(CrashNoise.Clatter, m.At, 0.85f, 7f); break;
                case Happening.ShieldUp: At(CrashNoise.Raise, m.At, 0.35f, 2.5f); break;
                case Happening.ShieldBroken: At(CrashNoise.Broken, m.At, 1f, 8f); duck = 0.8f; break;
                case Happening.Winded: Own(m.Who, CrashNoise.Gasp, 0.6f); break;
                case Happening.Bump: At(CrashNoise.Bump, m.At, 0.5f, 4f); break;
                case Happening.Down: At(CrashNoise.Fall, m.At, 1f, 9f); Shot(CrashNoise.Buzzer, 0.35f, 0f, 0.8f, 0f); duck = 1f; break;
                case Happening.TimeUp: Shot(CrashNoise.Buzzer, 0.55f, 0f, 0.8f, 0f); duck = 1f; break;
            }
        }

        // ---------------------------------------------------------------- what goes on all the time

        void Listen(CrashState s)
        {
            earCount = 0;
            for (int p = 0; p < 2; p++)
                if (GameManager.ViewportFor(p).HasValue)
                    ears[earCount++] = new Ear { Who = p, At = s.Fighters[p].At, Yaw = s.Fighters[p].Yaw };
        }

        public void Update(CrashState s, float dt)
        {
            CrashSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            Listen(s);
            bool still = s.Pace <= 0f || s.Outcome != 0;
            float master = still ? 0f : Master;
            hum.Set(0.14f * Master);

            // The rails: as loud as the nearer sled is fast.
            float near = 0f, side = 0f, speed = 0f;
            for (int i = 0; i < Lab.Dummies.Length; i++)
            {
                if (Lab.Dummies[i].Lap <= 0f) continue;
                float fast = (Lab.DummyAt(i, s.Time + 0.1f) - Lab.DummyAt(i, s.Time)).magnitude * 10f, v = Hear(Lab.DummyAt(i, s.Time), 1.6f, out float pan) * Mathf.Clamp01(fast);
                if (v > near) { near = v; side = pan; speed = fast; }
            }
            rail.Set(near * 0.22f * master, 0.75f + 0.4f * speed, side);

            // The big one: it comes, it's there, it has gone by.
            float roar = 0f, from = 0f, pace = 0f;
            if (Lab.SledGoes(s.Time))
            {
                float at = Lab.SledAt(s.Time), was = Lab.SledAt(s.Time - 0.05f);
                roar = Hear(new Vector2(at, 0f), 4f, out from) * Mathf.Clamp01(Mathf.Abs(at - was) * 3f);
                // Lower once it is on its way out.
                float gone = 0f;
                for (int i = 0; i < earCount; i++) gone = Mathf.Max(gone, Mathf.Clamp((ears[i].At.x - at) * Mathf.Sign(at - was), -1f, 1f));
                pace = gone * 0.18f;
            }
            rocket.Set(roar * master, 1f + pace, from);

            for (int i = 0; i < 2; i++)
            {
                float mine = 0f, tired = 1f - s.Fighters[i].Stamina, weak = Mathf.InverseLerp(0.5f, 0.1f, s.Fighters[i].Vitals);
                for (int k = 0; k < earCount; k++) if (ears[k].Who == i) mine = 1f;
                breath[i].Set(mine * master * Mathf.Max(0.05f, 0.4f * tired, 0.25f * weak), 0.75f + 0.55f * Mathf.Max(tired, weak * 0.7f));
                heart[i] -= dt * (still ? 0f : 1f);
                if (weak <= 0f || heart[i] > 0f || still) continue;
                heart[i] = Mathf.Lerp(0.85f, 0.45f, weak);
                Own(i, CrashNoise.Heart, 0.35f + 0.5f * weak);
            }
            if (s.Clock < 10f && !still && Mathf.CeilToInt(s.Clock) != Mathf.CeilToInt(lastTick)) Shot(CrashNoise.Tick, 0.6f, 0f, s.Clock < 4f ? 1.25f : 1f, 0f);
            lastTick = s.Clock;
            Music(s, dt);
        }

        /// <summary>Both layers run together; how close they are and how badly it's going decide how much of the second is heard.</summary>
        void Music(CrashState s, float dt)
        {
            if (!musicOn && pulse.Ready && heat.Ready)
            {
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                pulse.StartAt(when); heat.StartAt(when);
            }
            if (!musicOn) return;
            float apart = (s.Fighters[0].At - s.Fighters[1].At).magnitude, worst = 1f - Mathf.Min(s.Fighters[0].Vitals, s.Fighters[1].Vitals);
            float want = s.Outcome != 0 || s.Pace <= 0f ? 0f : Mathf.Clamp01(Mathf.InverseLerp(3.4f, 1.6f, apart) * 0.7f + worst * 0.6f + (s.Clock < 20f ? 0.5f : 0f));
            hot = Mathf.MoveTowards(hot, want, dt * (want > hot ? 1.2f : 0.25f));
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.8f);
            float v = 0.36f * (1f - 0.7f * duck) * (s.Outcome != 0 ? 0.4f : 1f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            pulse.Volume(v);
            heat.Volume(v * hot);
        }
    }
}
