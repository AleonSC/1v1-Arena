using Hushed.Sim;
using UnityEngine;

namespace Hushed
{
    /// <summary>
    /// The sound of the station and the train. Each machine makes its own from the state. How far away and from which side a thing is heard is worked out here.
    /// </summary>
    public sealed class HushAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly HushNoise noise;

            public Loop(GameObject host, HushNoise noise) { this.noise = noise; source = Source(host, true); }
            public bool Ready => source.clip != null || (source.clip = HushSounds.Get(noise)) != null;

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
        }

        struct Hearer { public int Who; public Vector3 At; public float Yaw; }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop prowl, nerves, blades, murmur, vent, roar, rails, heart;
        readonly AudioSource[] shots = new AudioSource[24];
        readonly Hearer[] ears = new Hearer[2];
        readonly Vector3[] eyeAt = new Vector3[2];
        readonly float[] eyeYaw = new float[2], step = new float[2];
        readonly Vector2[] was = new Vector2[2];
        int earCount, nextShot, turn;
        bool musicOn, braked, shut, wasDark;
        float hot, sharp, duck, lastTick = 99f, hush, others = 0.4f;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public HushAudio(GameObject host)
        {
            HushSounds.Prepare();
            prowl = new Loop(host, HushNoise.Prowl); nerves = new Loop(host, HushNoise.Nerves); blades = new Loop(host, HushNoise.Blades);
            murmur = new Loop(host, HushNoise.Murmur); vent = new Loop(host, HushNoise.Vent); roar = new Loop(host, HushNoise.Roar); rails = new Loop(host, HushNoise.Rails);
            heart = new Loop(host, HushNoise.Heart);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        // ---------------------------------------------------------------- hearing

        /// <summary>Where a player's camera is: that's where their ears are.</summary>
        public void Ear(int who, Vector3 at, Quaternion facing) { eyeAt[who] = at; eyeYaw[who] = Geo.YawOf(Geo.Flat(facing * Vector3.forward)); }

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
                float side = d < 0.4f ? 0f : Mathf.Sin(Mathf.DeltaAngle(ears[i].Yaw, Geo.YawOf(Geo.Flat(to))) * Mathf.Deg2Rad) * 0.75f * Mathf.Clamp01(d / 2f);
                pan = side;
            }
            return best;
        }

        void Shot(HushNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = HushSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        void At(HushNoise n, Vector3 at, float volume, float reach = 5f, float pitch = 1f) => Shot(n, volume * Hear(at, reach, out float pan), pan, pitch);

        /// <summary>One of several that are the same thing.</summary>
        HushNoise Any(HushNoise first, int count) => first + turn++ % count;

        /// <summary>Something only one of them hears: straight to their own ears.</summary>
        void Own(int who, HushNoise n, float volume, float pitch = 1f)
        {
            for (int i = 0; i < earCount; i++) if (ears[i].Who == who) Shot(n, volume, 0f, pitch, 0.02f);
        }

        void Listen()
        {
            earCount = 0;
            for (int p = 0; p < 2; p++)
                if (GameManager.ViewportFor(p).HasValue)
                    ears[earCount++] = new Hearer { Who = p, At = eyeAt[p], Yaw = eyeYaw[p] };
        }

        // ---------------------------------------------------------------- things that happen

        public void React(HushState s, Moment m)
        {
            Listen();
            int who = Mathf.Min(m.Who, 1);
            float voice = who == 0 ? 1f : 1.45f; // hers is higher
            switch (m.Kind)
            {
                case Happening.Shot: At(Any(HushNoise.Pfft1, 2), m.At, s.Loud ? 0.4f : 0.8f, 7f); At(HushNoise.Shell, m.At, 0.3f, 3f, Random.Range(0.95f, 1.1f)); break;
                case Happening.Reload: At(HushNoise.Dry, m.At, 0.6f, 3f); At(HushNoise.MagOut, m.At, 0.6f, 3f); break;
                case Happening.Reloaded: At(HushNoise.MagIn, m.At, 0.7f, 3f); break;
                case Happening.HitRival:
                    if (m.What == 1) { At(Any(HushNoise.Flesh1, 2), m.At, 1f, 8f); At(Any(HushNoise.Grunt1, 2), m.At, 0.8f, 6f, voice); Own(1 - who, HushNoise.Flesh1, 0.5f, 1.3f); duck = Mathf.Max(duck, 0.6f); }
                    else At(HushNoise.Lining, m.At, 0.9f, 7f);
                    break;
                case Happening.HitInnocent: At(Any(HushNoise.Flesh1, 2), m.At, 0.8f, 7f); At(HushNoise.Scream, m.At, 0.9f, 12f, Random.Range(0.75f, 1.05f)); Shot(HushNoise.Whistle, 0.35f, 0f, 1f, 0f); break;
                case Happening.HitWall: At(Any(HushNoise.Tile1, 2), m.At, 0.6f, 6f); break;
                case Happening.Smash: At(m.What < Station.Lamps ? HushNoise.LampOut : HushNoise.WindowOut, m.At, 1f, 10f); if (!s.Loud) for (int i = 0; i < 2; i++) At(Any(HushNoise.Gasp1, 2), m.At + new Vector3(i * 2f - 1f, 0f, 0f), 0.6f, 7f, 0.9f + 0.2f * i); hush = 1f; break;
                case Happening.Noticed: Own(who, HushNoise.Stare, 0.16f + 0.1f * m.What, 0.94f + 0.05f * m.What); if (m.What > 1) At(Any(HushNoise.Gasp1, 2), m.At, 0.2f * m.What, 5f); break;
                case Happening.Telling: if (m.What < (int)Tell.Searching) Own(who, HushNoise.Stare, 0.7f, 1.06f); if (m.What == (int)Tell.Bringing) At(HushNoise.Whistle, m.At, 0.3f, 9f); break;
                case Happening.GivenUp: Own(who, HushNoise.Relief, 0.6f); break;
                case Happening.Sneak: Own(1 - who, HushNoise.Draw, 0.8f); Own(who, HushNoise.Draw, 0.4f); break;
                case Happening.SneakMiss: At(HushNoise.Cloth, m.At, 0.8f, 5f); At(Any(HushNoise.Swish1, 2), m.At, 0.5f, 4f); break;
                case Happening.Warned: Own(who, HushNoise.Stare, 0.7f, 1.06f); At(HushNoise.Whistle, m.At + Vector3.forward * 6f, 0.25f, 9f); break;
                case Happening.Caught: Shot(HushNoise.Whistle, 0.7f, 0f, 1f, 0f); break;
                case Happening.Bandaged: Own(who, HushNoise.Relief, 0.6f); break;
                case Happening.Bump: At(HushNoise.Cloth, m.At, 0.7f, 4f); At(Any(HushNoise.Gasp1, 2), m.At, 0.4f, 4f); break;
                case Happening.TrainComing: Shot(HushNoise.Chime, 0.4f, 0f, 1f, 0f); break;
                case Happening.LastTrain: Shot(HushNoise.Chime, 0.5f, 0f, 1.06f, 0f); break;
                case Happening.Knives: for (int i = 0; i < 2; i++) Shot(HushNoise.Draw, 0.3f, 0.4f - 0.8f * i, 1f + 0.06f * i, 0f); break;
                case Happening.Swing: At(Any(HushNoise.Swish1, 2), m.At, 0.34f, 3.5f, 1.15f); break;
                // All of it under the noise of the train: cloth, breath through the teeth, a tick of steel.
                case Happening.Cut: At(Any(HushNoise.Cut1, 2), m.At, 0.6f, 4f); At(Any(HushNoise.Grunt1, 2), m.At, 0.22f, 3f, voice * 1.08f); break;
                case Happening.Blocked: At(Any(HushNoise.Clang1, 2), m.At, 0.3f, 4f, 1.25f); At(HushNoise.Cloth, m.At, 0.6f, 3f, 1.2f); break;
                case Happening.Broken: At(HushNoise.Clang1, m.At, 0.45f, 5f, 0.95f); At(HushNoise.Cloth, m.At, 0.8f, 4f); At(HushNoise.Grunt1, m.At, 0.3f, 3f, voice); break;
                case Happening.Parried: At(HushNoise.Parry, m.At, 0.5f, 5f, 1.1f); duck = Mathf.Max(duck, 0.35f); break;
                case Happening.Clash: At(HushNoise.Clang1, m.At, 0.4f, 5f, 1.1f); At(HushNoise.Clang2, m.At, 0.25f, 5f, 1.35f); break;
                case Happening.Slip: At(HushNoise.Cloth, m.At, 0.6f, 4f); At(Any(HushNoise.Step1, 3), m.At, 0.4f, 3f); break;
                case Happening.LightsOut: Shot(HushNoise.PowerDown, 0.6f, 0f, 1f, 0f); break;
                case Happening.Down: if (s.Riding) At(HushNoise.Cloth, m.At, 0.9f, 5f, 0.7f); else At(HushNoise.Fall, m.At, 1f, 9f); break;
                case Happening.NextStop: Shot(HushNoise.Chime, 0.5f, 0f, 1f, 0f); break;
            }
            if (m.Kind == Happening.Down || m.Kind == Happening.Caught || m.Kind == Happening.NextStop) for (int p = 0; p < 2; p++) if (s.Outcome != 0 && s.Outcome != 3) Own(p, s.Outcome == p + 1 ? HushNoise.Won : HushNoise.Lost, 0.55f);
        }

        // ---------------------------------------------------------------- what goes on all the time

        /// <summary>All of it unheard while the opening film plays its own. The music runs on, to stay in step.</summary>
        public void Silence()
        {
            HushSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            murmur.Set(0f); vent.Set(0f); roar.Set(0f); rails.Set(0f); heart.Set(0f);
            prowl.Volume(0f); nerves.Volume(0f); blades.Volume(0f);
        }

        public void Update(HushState s, HushStage stage, float dt)
        {
            HushSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            Listen();
            float soft(float quick) => 1f - Mathf.Exp(-quick * dt);

            // The crowd talks, and stops talking for a moment when something breaks.
            hush = Mathf.MoveTowards(hush, 0f, dt * 0.5f);
            float talk = s.Riding ? 0.13f : s.Phase == Phase.Boarding ? 0.12f : 0.30f * (1f - 0.75f * hush);
            others = Mathf.Lerp(others, talk, soft(4f));
            murmur.Set(others * Master);
            vent.Set((s.Riding ? 0f : 0.14f) * Master);

            // A train: far off in the tunnel first, then everywhere.
            float near = 0f, side = 0f;
            if (!s.Riding && Mathf.Abs(stage.TrainAt) < 160f)
            {
                float z = 0f;
                for (int i = 0; i < earCount; i++) z += ears[i].At.z / earCount;
                var beside = new Vector3(s.TrainSide * 8f, 1f, Mathf.Clamp(z, stage.TrainAt - 24f, stage.TrainAt + 24f));
                near = Hear(beside, 13f, out side) * Mathf.Clamp01(stage.TrainSpeed / 14f);
            }
            roar.Set(near * 1.1f * Master, 0.7f + 0.3f * Mathf.Clamp01(stage.TrainSpeed / 20f), side * 0.6f);
            bool stopping = s.Last && !s.Riding && s.TrainT < 3.6f && s.TrainT > -1f;
            if (stopping && !braked) At(HushNoise.Brakes, new Vector3(s.TrainSide * 7f, 1f, 0f), 0.55f, 16f);
            braked = stopping || braked && !s.Riding && s.Last;
            float left = Rules.TrainSeconds + Rules.BoardingSeconds - s.Clock;
            bool closing = s.Phase == Phase.Boarding && left > 1.2f;
            if (closing && !shut) At(HushNoise.Doors, new Vector3(s.TrainSide * 7f, 1f, 0f), 0.7f, 14f);
            shut = closing;

            float fast = s.Riding ? Bend.Ease(-0.5f, 5f, s.RideT) : 0f;
            rails.Set(fast * 0.42f * Master * (s.Going ? 1f : 0.6f), 0.6f + 0.42f * fast);
            if (wasDark && !s.Dark && s.Riding) Shot(HushNoise.PowerUp, 0.5f, 0f, 1f, 0f);
            wasDark = s.Dark;

            // Their own hearts, once it gets close.
            float worst = 0f;
            for (int i = 0; i < earCount; i++) { var me = s.Seats[ears[i].Who]; worst = Mathf.Max(worst, Mathf.Clamp01((me.Heat - 0.5f) * 2f), Mathf.Clamp01((45f - me.Health) / 30f)); }
            heart.Set(s.Going ? worst * 0.55f * Master : 0f, 0.9f + 0.35f * worst);

            for (int i = 0; i < 2; i++)
            {
                float far = (s.Seats[i].At - was[i]).magnitude;
                was[i] = s.Seats[i].At;
                if (far > 1f || dt <= 0f || s.Seats[i].Act == Act.Slip) continue;
                bool runs = s.Seats[i].Hurrying;
                step[i] += far;
                if (step[i] < (runs ? 1.15f : 0.72f)) continue;
                step[i] = 0f;
                At(Any(HushNoise.Step1, 3), Geo.Up(s.Seats[i].At, 0.1f), runs ? 0.6f : 0.26f, runs ? 6f : 3.5f, i == 0 ? 0.95f : 1.1f);
            }
            if (s.Going && s.Clock < 10f && Mathf.CeilToInt(s.Clock) != Mathf.CeilToInt(lastTick)) Shot(HushNoise.Tick, 0.5f, 0f, s.Clock < 4f ? 1.25f : 1f, 0f);
            lastTick = s.Clock;
            Music(s, worst, dt);
        }

        /// <summary>All layers run together. Eyes on either of them bring the strings in; the train brings the drums.</summary>
        void Music(HushState s, float worst, float dt)
        {
            if (!musicOn && prowl.Ready && nerves.Ready && blades.Ready)
            {
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                prowl.StartAt(when); nerves.StartAt(when); blades.StartAt(when);
            }
            if (!musicOn) return;
            float heat = Mathf.Max(s.Seats[0].Heat, s.Seats[1].Heat), since = Mathf.Min(s.Seats[0].SinceShot, s.Seats[1].SinceShot);
            float want = !s.Going ? 0f : s.Riding ? 0.35f : Mathf.Clamp01(Mathf.Max(heat * 1.3f - 0.1f, 0.9f - since * 0.12f, worst));
            hot = Mathf.MoveTowards(hot, want, dt * (want > hot ? 1.4f : 0.3f));
            sharp = Mathf.MoveTowards(sharp, s.Riding && s.Going && s.RideT > 0.6f ? 1f : 0f, dt * 1.6f);
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.8f);
            float v = 0.34f * (1f - 0.6f * duck) * (s.Going ? 1f : 0.35f) * (s.Loud && !s.Last ? 0.5f : 1f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            prowl.Volume(v * (1f - sharp));
            nerves.Volume(v * 0.75f * hot);
            blades.Volume(v * sharp);
        }
    }
}
