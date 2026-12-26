using Buzz.Sim;
using UnityEngine;

namespace Buzz
{
    /// <summary>
    /// The sound of a race: the rotors, what lives in the house, and an old carol that gets busier as the race does. With two at one
    /// machine each is heard from their own side.
    /// </summary>
    public sealed class BuzzAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly BuzzNoise noise;
            float now;

            public Loop(GameObject host, BuzzNoise noise) { this.noise = noise; source = Source(host, true); }

            public void Set(float volume, float pitch = 1f, float pan = 0f)
            {
                bool heard = volume > 0.003f && (source.clip != null || (source.clip = BuzzSounds.Get(noise)) != null);
                if (heard) { source.volume = Mathf.Clamp01(volume); source.pitch = Mathf.Clamp(pitch, 0.05f, 3f); source.panStereo = pan; }
                if (heard == source.isPlaying) return;
                if (heard) source.Play(); else source.Pause();
            }

            /// <summary>Goes there bit by bit.</summary>
            public void Ease(float volume, float dt, float pitch = 1f, float pan = 0f) { now = Mathf.Lerp(now, volume, 1f - Mathf.Exp(-8f * dt)); Set(now < 0.004f ? 0f : now, pitch, pan); }
        }

        readonly Loop[] rotor = new Loop[2], rush = new Loop[2];
        readonly Loop wind, train, fire, fan, purr;
        readonly AudioSource[] music = new AudioSource[3], shots = new AudioSource[24];
        readonly float[] loud = new float[3], scrape = new float[2];
        int nextShot, swings = int.MinValue, toasts = int.MinValue;
        float toot = 9f, duck;
        bool playing;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public BuzzAudio(GameObject host)
        {
            BuzzSounds.Prepare();
            for (int i = 0; i < 2; i++) { rotor[i] = new Loop(host, BuzzNoise.Rotor); rush[i] = new Loop(host, BuzzNoise.Rush); }
            wind = new Loop(host, BuzzNoise.Wind); train = new Loop(host, BuzzNoise.Train); fire = new Loop(host, BuzzNoise.Fire); fan = new Loop(host, BuzzNoise.Fan); purr = new Loop(host, BuzzNoise.Purr);
            for (int i = 0; i < 3; i++) music[i] = Source(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        void Shot(BuzzNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = BuzzSounds.Get(n);
            if (clip == null || volume < 0.01f || Time.timeScale <= 0f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume * Sfx.Volume);
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        static bool Shown(int p) => GameManager.ViewportFor(p).HasValue;

        /// <summary>How loud a drone is, and from which side: at full for whoever flies here, by distance for the rival.</summary>
        static float Hear(Race race, int who, out float pan)
        {
            pan = Shown(0) && Shown(1) ? who == 0 ? -0.5f : 0.5f : 0f;
            return Shown(who) ? 1f : 0.8f * From(race.D[who].Pos, race, 2.2f, out pan);
        }

        /// <summary>How loud something at p is for whoever plays here: 1 right beside it, a half at `half` away.</summary>
        static float From(Vector3 p, Race race, float half, out float pan)
        {
            float best = 0f; pan = 0f;
            for (int i = 0; i < 2; i++)
            {
                if (!Shown(i)) continue;
                var to = p - race.D[i].Pos;
                float k = 1f / (1f + to.sqrMagnitude / (half * half));
                if (k <= best) continue;
                best = k;
                float yaw = race.D[i].Yaw * Mathf.Deg2Rad;
                float side = (to.x * Mathf.Cos(yaw) - to.z * Mathf.Sin(yaw)) / Mathf.Max(0.6f, to.magnitude);
                pan = Shown(1 - i) ? (i == 0 ? -0.5f : 0.5f) + side * 0.25f : side * 0.7f;
            }
            return best;
        }

        // ---------------------------------------------------------------- things that happen

        public void Happen(Race race, in Moment m)
        {
            float near = Hear(race, m.Who, out float pan);
            bool mine = Shown(m.Who);
            switch (m.Kind)
            {
                case Happening.Crash: Shot(BuzzNoise.Crash, 0.8f * near, pan); if (mine) duck = 1f; break;
                case Happening.Swat: Shot(BuzzNoise.Swat, 0.95f * near, pan); Shot(BuzzNoise.Crash, 0.5f * near, pan, 1.1f); if (mine) duck = 1f; break;
                case Happening.Reach: Shot(BuzzNoise.Meow, 0.6f * From(m.At, race, 6f, out float side), side, 1f, 0.12f); break;
                case Happening.Back: Shot(BuzzNoise.Back, 0.4f * near, pan, 1f, 0f); break;
                case Happening.Scrape:
                    if (Time.time < scrape[m.Who]) break;
                    scrape[m.Who] = Time.time + 0.09f;
                    Shot(BuzzNoise.Scrape, (0.12f + 0.08f * Mathf.Min(6f, m.What)) * near, pan, 0.95f, 0.15f);
                    break;
                case Happening.Bump: Shot(BuzzNoise.Bump, 0.7f); break;
                case Happening.Shave: if (mine) Shot(BuzzNoise.Shave, 0.34f, pan, 1f, 0.12f); break;
                case Happening.Hoop: Shot(BuzzNoise.Hoop, (mine ? 0.5f : 0.25f) * near, pan, 1f, 0f); break;
                case Happening.Steal: if (mine) Shot(BuzzNoise.Tow, 0.22f, pan); break;
                case Happening.Drip: Shot(BuzzNoise.Drip, 0.8f * near, pan); break;
                case Happening.Lap: Shot(BuzzNoise.Lap, mine ? 0.55f : 0.25f, pan, 1f, 0f); break;
                case Happening.Finish: if (race.Winner == m.Who) Shot(BuzzNoise.Finish, 0.8f, 0f, 1f, 0f); else Shot(BuzzNoise.Lap, 0.4f, pan, 0.8f, 0f); break;
            }
        }

        // ---------------------------------------------------------------- what goes on all the time

        /// <summary>stage: 0 while the rules are read, 1 once it is about to begin, 2 once it has.</summary>
        public void Update(Race race, int stage, float dt)
        {
            BuzzSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            float quiet = stage == 0 ? 0f : Master, fast = 0f;
            for (int p = 0; p < 2; p++)
            {
                ref var d = ref race.D[p];
                float near = Hear(race, p, out float pan), v = Mathf.Clamp01(d.Speed / Rules.Boosted);
                bool ill = d.State == State.Tumbling || d.Fizz > 0f;
                rotor[p].Ease(quiet * near * (ill ? 0.05f : 0.10f + 0.08f * v), dt, ill ? 0.5f : 0.72f + 0.55f * v + (d.Boosting ? 0.28f : 0f) + 0.0006f * Mathf.Abs(d.Turning.x), pan);
                rush[p].Ease(d.Boosting ? quiet * near * 0.26f : 0f, dt, 0.8f + 0.5f * v, pan);
                if (Shown(p)) fast = Mathf.Max(fast, v);
            }
            float t = race.Time;
            wind.Ease(quiet * 0.26f * fast * fast, dt, 0.8f + 0.5f * fast);
            var engine = Things.Car(0, t, out _);
            float close = From(engine, race, 3.2f, out float side);
            train.Ease(quiet * 0.55f * Fade(close), dt, 1f, side);
            fire.Ease(Master * 0.5f * Fade(From(new Vector3(-1f, 3f, 20f), race, 9f, out side)), dt, 1f, side);
            fan.Ease(quiet * 0.6f * Fade(From(Things.Fan, race, 3.4f, out side)), dt, 1f, side);
            purr.Ease(quiet * 0.7f * Fade(From(Things.Shoulder, race, 4.2f, out side)), dt, 1f, side);

            if (stage > 0)
            {
                // The pendulum's ends are when it ticks; and what else goes by the same clock.
                int swing = Mathf.FloorToInt((t + Things.PendulumEvery * 0.25f) / (Things.PendulumEvery * 0.5f)), pop = Mathf.FloorToInt(t / Things.ToastEvery);
                if (swing != swings) { swings = swing; Shot((swing & 1) == 0 ? BuzzNoise.Tick : BuzzNoise.Tock, 0.8f * Fade(From(Things.PendulumFrom + Vector3.down * 4f, race, 5.5f, out side)), side, 1f, 0f); }
                if (pop != toasts) { toasts = pop; Shot(BuzzNoise.Pop, 0.7f * Fade(From(Things.Toaster, race, 4.5f, out side)), side); }
                if ((toot -= dt) < 0f && close > 0.25f) { toot = 11f; Shot(BuzzNoise.Toot, 0.3f * close, 0f); }
            }
            Music(race, stage, dt);
        }

        /// <summary>Things far away aren't heard at all.</summary>
        static float Fade(float k) => Mathf.Clamp01((k - 0.06f) * 1.07f);

        /// <summary>The bells are always there, the strings come in with the race, and drums when it gets close or late.</summary>
        void Music(Race race, int stage, float dt)
        {
            if (!playing)
            {
                for (int i = 0; i < 3; i++) if (music[i].clip == null && (music[i].clip = BuzzSounds.Get(BuzzNoise.Bells + i)) == null) return;
                double at = AudioSettings.dspTime + 0.1; // all three at the very same moment, and never again
                foreach (var m in music) m.PlayScheduled(at);
                playing = true;
            }
            duck = Mathf.MoveTowards(duck, 0f, Time.unscaledDeltaTime * 0.8f);
            bool racing = stage == 2 && race.Winner < 0;
            int lap = Mathf.Max(race.D[0].Lap, race.D[1].Lap);
            float gap = Mathf.Abs(race.D[0].Best - race.D[1].Best), hot = lap >= Rules.Laps - 1 ? 1f : gap < 5f && race.Time > 8f ? 0.75f : 0f;
            float all = Sfx.MusicVolume * (1f - 0.55f * duck) * (Time.timeScale > 0f ? 1f : 0.4f);
            for (int i = 0; i < 3; i++)
            {
                float want = i == 0 ? racing ? 0.34f : 0.26f : i == 1 ? racing ? 0.36f : 0f : racing ? 0.34f * hot : 0f;
                loud[i] = Mathf.MoveTowards(loud[i], want, Time.unscaledDeltaTime * 0.25f);
                music[i].volume = loud[i] * all;
            }
        }
    }
}
