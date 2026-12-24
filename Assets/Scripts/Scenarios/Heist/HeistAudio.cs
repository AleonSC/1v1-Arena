using Robbery.Sim;
using UnityEngine;

namespace Robbery
{
    /// <summary>
    /// The sound of the robbery. Each machine makes its own from the state. Split screen has two pairs of ears and one
    /// pair of speakers, so how far away and from which side a thing is heard is worked out here.
    /// </summary>
    public sealed class HeistAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly HeistNoise noise;

            public Loop(GameObject host, HeistNoise noise) { this.noise = noise; source = Source(host, true); }
            public bool Ready => source.clip != null || (source.clip = HeistSounds.Get(noise)) != null;

            public void Set(float volume, float pitch = 1f, float pan = 0f)
            {
                bool heard = volume > 0.003f && Ready;
                if (heard) { source.volume = Mathf.Clamp01(volume); source.pitch = Mathf.Clamp(pitch, 0.05f, 3f); source.panStereo = pan; }
                if (heard == source.isPlaying) return;
                if (heard) source.Play(); else source.Pause();
            }

            /// <summary>For the music: plays on unheard, to stay in step with the others.</summary>
            public void Volume(float v) => source.volume = v;
            public void StartAt(double when) => source.PlayScheduled(when);
            public void Pause(bool stop) { if (stop) source.Pause(); else source.UnPause(); }
        }

        struct Ear { public bool Thief; public Vector2 At; public float Yaw, Side; }

        static bool musicOff;

        readonly Loop sneak, chase, siren, hum, bell, cutting, cranking, hissing, rising, noise;
        readonly AudioSource[] shots = new AudioSource[16];
        readonly Ear[] ears = new Ear[2];
        int earCount, nextShot, foot;
        bool musicOn, paused;
        float hot, loud, duck, heart, thiefStride, guardStride, lastTick = 99f;
        Vector2 thiefWas, guardWas;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public HeistAudio(GameObject host)
        {
            HeistSounds.Prepare();
            sneak = new Loop(host, HeistNoise.Sneak); chase = new Loop(host, HeistNoise.Chase); siren = new Loop(host, HeistNoise.Siren);
            hum = new Loop(host, HeistNoise.Hum); bell = new Loop(host, HeistNoise.Bell); cutting = new Loop(host, HeistNoise.Cutting);
            cranking = new Loop(host, HeistNoise.Cranking); hissing = new Loop(host, HeistNoise.Hissing); rising = new Loop(host, HeistNoise.Rising); noise = new Loop(host, HeistNoise.Static);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        // ---------------------------------------------------------------- hearing

        /// <summary>How loud something is, and from which side, for whoever hears it best. Walls take half of it.</summary>
        float Hear(Vector2 at, float reach, out float pan)
        {
            float best = 0f;
            pan = 0f;
            int room = Museum.RoomAt(at);
            for (int i = 0; i < earCount; i++)
            {
                var to = at - ears[i].At;
                float d = to.magnitude, v = 1f / (1f + d * d / (reach * reach)) * (d > 1.5f && room != Museum.RoomAt(ears[i].At) ? 0.5f : 1f);
                if (v <= best) continue;
                best = v;
                float side = d < 0.4f ? 0f : Mathf.Sin(Mathf.DeltaAngle(ears[i].Yaw, HeistSim.Bearing(to)) * Mathf.Deg2Rad) * 0.7f * Mathf.Clamp01(d / 3f);
                pan = Mathf.Clamp(side + ears[i].Side, -1f, 1f);
            }
            return best;
        }

        void Shot(HeistNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.04f)
        {
            var clip = HeistSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        void At(HeistNoise n, Vector2 at, float volume, float reach = 7f, float pitch = 1f) => Shot(n, volume * Hear(at, reach, out float pan), pan, pitch);

        /// <summary>Something only one of them hears: straight to their own ears.</summary>
        void Own(bool thief, HeistNoise n, float volume, float pitch = 1f)
        {
            for (int i = 0; i < earCount; i++) if (ears[i].Thief == thief) Shot(n, volume, ears[i].Side, pitch, 0f);
        }

        // ---------------------------------------------------------------- things that happen

        public void React(HeistState s, Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Slide: At(HeistNoise.Slide, m.At, 0.5f); break;
                case Happening.GlassCut: At(HeistNoise.GlassOut, m.At, 0.75f, 5f); break;
                case Happening.Taken: Own(true, HeistNoise.Prize, (int)m.What == Museum.Star ? 0.7f : 0.5f, (int)m.What == Museum.Star ? 0.89f : 1f); break;
                case Happening.CaseAlarm: Own(false, HeistNoise.Spotted, 0.5f, 0.84f); At(HeistNoise.Zap, m.At, 0.6f, 9f); break;
                case Happening.Spotted: Shot(HeistNoise.Spotted, 0.75f); duck = 0.5f; break;
                case Happening.LaserTrip: At(HeistNoise.Zap, m.At, 0.8f, 8f); Own(false, HeistNoise.Spotted, 0.5f, 0.94f); break;
                case Happening.GrilleDrop: Shot(HeistNoise.GrilleFall, 0.75f * Mathf.Max(0.35f, Hear(m.At, 9f, out float pan)), pan); break;
                case Happening.GrilleShut: At(HeistNoise.GrilleSlam, m.At, 0.85f, 8f); break;
                case Happening.GrilleOpen: At(HeistNoise.GrilleUp, m.At, 0.5f, 6f); break;
                case Happening.Smoke: At(HeistNoise.SmokePop, m.At, 0.8f, 8f); break;
                case Happening.Blackout: Shot(HeistNoise.PowerDown, 0.95f); duck = 1f; break;
                case Happening.PowerBack: Shot(HeistNoise.PowerUp, 0.6f); break;
                case Happening.DartFired: At(HeistNoise.Dart, m.At, 0.75f, 8f); break;
                case Happening.DartHit: At(HeistNoise.DartHit, m.At, 0.9f, 9f); break;
                case Happening.DartMissed: At(HeistNoise.DartWall, m.At, 0.6f, 5f); break;
                case Happening.Lunge: At(HeistNoise.Lunge, m.At, 0.8f); break;
                case Happening.Stumble: At(HeistNoise.Thud, m.At, 0.6f); break;
                case Happening.Flashbang: Shot(HeistNoise.Bang, 1f); Own(false, HeistNoise.Ringing, 0.8f); duck = 1f; break;
                case Happening.Busted: Shot(HeistNoise.Cuffs, 1f); duck = 1f; break;
                case Happening.Dropped: At(HeistNoise.Clatter, m.At, 0.7f, 9f); break;
                case Happening.PickedUp: Own(true, HeistNoise.Pick, 0.55f); break;
                case Happening.Recovered: Own(false, HeistNoise.Prize, 0.5f, 0.75f); break;
                case Happening.Lockdown: Shot(HeistNoise.Lockdown, 1f); duck = 0.8f; break;
                case Happening.ExitForced: At(HeistNoise.Thud, m.At, 0.9f, 14f); break;
                case Happening.Escaped: Shot(HeistNoise.DoorBurst, 1f); duck = 1f; break;
                case Happening.ScreenOn: case Happening.ScreenNext: Own(false, HeistNoise.Blip, 0.5f); break;
                case Happening.Denied: Own(false, HeistNoise.No, 0.45f); break;
                case Happening.TimeUp: Shot(HeistNoise.Bang, 0.5f, 0f, 0.7f); break;
            }
        }

        // ---------------------------------------------------------------- what goes on all the time

        public void Update(HeistState s, float dt)
        {
            HeistSounds.Collect();
            if (Controls.MusicPressed()) musicOff = !musicOff;

            earCount = 0;
            bool shared = GameManager.ViewportFor(0).HasValue && GameManager.ViewportFor(1).HasValue;
            for (int p = 0; p < 2; p++)
            {
                if (!GameManager.ViewportFor(p).HasValue) continue;
                bool thief = p == s.Thief;
                ears[earCount++] = new Ear { Thief = thief, At = thief ? s.At : s.GuardAt, Yaw = thief ? s.Yaw : s.GuardYaw, Side = shared ? (p == 0 ? -0.45f : 0.45f) : 0f };
            }

            bool still = s.Pace <= 0f || s.Outcome != 0;
            float master = still ? 0f : Master, near = (s.At - s.GuardAt).magnitude, pan;
            Steps(s, still);

            // Their hearts. Faster the closer the other one is, and for the last seconds.
            float fear = Mathf.Max(Mathf.InverseLerp(13f, 2.5f, near), s.Clock < 15f ? 0.75f : 0f);
            if (s.Alert > 0f) fear = Mathf.Max(fear, 0.45f);
            heart -= dt * s.Pace;
            if (fear > 0f && heart <= 0f && !still)
            {
                heart = Mathf.Lerp(0.95f, 0.40f, fear);
                Own(true, HeistNoise.Heart, 0.35f + 0.6f * fear, 0.95f + 0.12f * fear);
                if (near < 9f) Own(false, HeistNoise.Heart, 0.3f * fear);
            }
            if (s.Clock < 10f && !still && Mathf.CeilToInt(s.Clock) != Mathf.CeilToInt(lastTick)) Shot(HeistNoise.TickTock, 0.7f, 0f, s.Clock < 5f ? 1.25f : 1f, 0f);
            lastTick = s.Clock;

            hum.Set(s.Dark > 0f ? 0f : 0.10f * master);
            float bells = s.Dark > 0f ? 0f : s.Locked ? Mathf.Lerp(0.40f, 0.13f, Mathf.InverseLerp(2.5f, 7f, s.Lockdown)) : s.Alert > 0f ? 0.10f : 0f;
            loud = Mathf.MoveTowards(loud, bells, dt * 0.8f);
            bell.Set(loud * master);
            Around(cutting, s.Cutting >= 0, s.At, 0.5f, 4.5f, s.Cutting >= 0 ? 0.85f + 0.4f * s.Cut[s.Cutting] : 1f, master);
            Around(cranking, s.Forcing >= 0, s.At, 0.85f, 12f, s.Forcing >= 0 ? 0.9f + 0.35f * s.Forced[s.Forcing] : 1f, master);
            float smoke = 0f, smokePan = 0f;
            for (int i = 0; i < HeistState.Clouds; i++)
            {
                if (s.CloudLeft[i] < Rules.SmokeTime - 3f) continue;
                float v = Hear(s.CloudAt[i], 5f, out pan);
                if (v > smoke) { smoke = v; smokePan = pan; }
            }
            hissing.Set(smoke * 0.3f * master, 1f, smokePan);
            float seen = 0f, own = 0f, screens = 0f;
            for (int i = 0; i < earCount; i++)
            {
                if (ears[i].Thief) { own = ears[i].Side; seen = s.Seen > 0.02f && s.Seen < 1f ? 0.16f + 0.24f * s.Seen : 0f; }
                else if (s.OnScreens) screens = 0.16f;
            }
            rising.Set(seen * master, 0.7f + 0.9f * s.Seen, own);
            noise.Set(screens * master);

            Music(s, dt, near, still);
        }

        void Around(Loop loop, bool on, Vector2 at, float volume, float reach, float pitch, float master)
        {
            float pan = 0f, v = on ? volume * Hear(at, reach, out pan) : 0f;
            loop.Set(v * master, pitch, pan);
        }

        /// <summary>Feet, by how far each has walked. A sneaking thief only hears their own.</summary>
        void Steps(HeistState s, bool still)
        {
            float a = (s.At - thiefWas).magnitude, b = (s.GuardAt - guardWas).magnitude;
            thiefWas = s.At; guardWas = s.GuardAt;
            if (still || a > 2f || b > 2f) return;
            bool quiet = s.Going.magnitude < 3.2f;
            if (s.Slide <= 0f && (thiefStride += a) > (quiet ? 1.15f : 1.7f))
            {
                thiefStride = 0f;
                var n = HeistNoise.Step1 + foot++ % 3;
                if (quiet) Own(true, n, 0.08f, 0.9f); else At(n, s.At, 0.5f, 5f);
            }
            if (s.Lunge <= 0f && (guardStride += b) > 1.75f)
            {
                guardStride = 0f;
                At(HeistNoise.Boot1 + foot++ % 3, s.GuardAt, 0.62f, 5.5f);
            }
        }

        /// <summary>All three layers run together; what is going on decides which are heard.</summary>
        void Music(HeistState s, float dt, float near, bool still)
        {
            if (!musicOn && sneak.Ready && chase.Ready && siren.Ready)
            {
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                sneak.StartAt(when); chase.StartAt(when); siren.StartAt(when);
            }
            if (!musicOn) return;
            bool stop = Time.timeScale <= 0f;
            if (stop != paused) { paused = stop; sneak.Pause(stop); chase.Pause(stop); siren.Pause(stop); }
            float want = s.Outcome != 0 || s.Pace <= 0f && s.Time > 0f ? 0f : s.Locked ? 1f : s.Alert > 0f || near < 6f ? 1f : Mathf.InverseLerp(13f, 6f, near) * 0.5f;
            hot = Mathf.MoveTowards(hot, want, dt * (want > hot ? 2.2f : 0.3f));
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.45f);
            float v = musicOff ? 0f : Master * 0.42f * (1f - 0.8f * duck) * (s.Outcome != 0 ? 0.35f : 1f);
            sneak.Volume(v * Mathf.Lerp(0.85f, 0.4f, hot));
            chase.Volume(v * hot * 0.95f);
            siren.Volume(v * (s.Locked ? 0.85f * Mathf.Clamp01(s.Lockdown - 1.2f) : 0f));
        }
    }
}
