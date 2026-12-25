using Mart.Sim;
using UnityEngine;

namespace Mart
{
    /// <summary>
    /// The sound of the shop. Each machine makes its own from the state. Split screen has two pairs of ears and one pair of
    /// speakers, so how far away and from which side a thing is heard is worked out here.
    /// </summary>
    public sealed class MartAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly MartNoise noise;

            public Loop(GameObject host, MartNoise noise) { this.noise = noise; source = Source(host, true); }

            public void Set(float volume, float pitch = 1f, float pan = 0f)
            {
                bool heard = volume > 0.003f && (source.clip != null || (source.clip = MartSounds.Get(noise)) != null);
                if (heard) { source.volume = Mathf.Clamp01(volume); source.pitch = Mathf.Clamp(pitch, 0.05f, 3f); source.panStereo = pan; }
                if (heard == source.isPlaying) return;
                if (heard) source.Play(); else source.Pause();
            }
        }

        struct Hearer { public int Who; public Vector3 At; public float Yaw, Side; }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop music, hum;
        readonly Loop[] wheels = new Loop[2], rush = new Loop[2];
        readonly AudioSource[] shots = new AudioSource[20];
        readonly Hearer[] ears = new Hearer[2];
        readonly Vector3[] eyeAt = new Vector3[2];
        readonly float[] eyeYaw = new float[2], stride = new float[2];
        readonly bool[] full = new bool[2];
        int earCount, nextShot, turn;
        float duck, quick, lastTick = 999f;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public MartAudio(GameObject host)
        {
            MartSounds.Prepare();
            music = new Loop(host, MartNoise.Muzak); hum = new Loop(host, MartNoise.Hum);
            for (int p = 0; p < 2; p++) { wheels[p] = new Loop(host, MartNoise.Wheels); rush[p] = new Loop(host, MartNoise.Rush); }
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        // ---------------------------------------------------------------- hearing

        /// <summary>Where a player's camera is: that's where their ears are.</summary>
        public void Ear(int who, Vector3 at, float yaw) { eyeAt[who] = at; eyeYaw[who] = yaw; }

        /// <summary>How loud something is, and from which side, for whoever hears it best.</summary>
        float Hear(Vector3 at, float reach, out float pan)
        {
            float best = 0f;
            pan = 0f;
            for (int i = 0; i < earCount; i++)
            {
                var to = at - ears[i].At;
                float d = Mathf.Max(0f, to.magnitude - 2.5f), v = 1f / (1f + d * d / (reach * reach)); // their own cart is about that far
                if (v <= best) continue;
                best = v;
                float side = Mathf.Sin(Mathf.DeltaAngle(ears[i].Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad) * 0.75f * Mathf.Clamp01(d / 2f);
                pan = Mathf.Clamp(side + ears[i].Side, -1f, 1f);
            }
            return best;
        }

        void Shot(MartNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = MartSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        void At(MartNoise n, Vector3 at, float volume, float reach = 5f, float pitch = 1f, float vary = 0.05f) => Shot(n, volume * Hear(at, reach, out float pan), pan, pitch, vary);

        /// <summary>One of several that are the same thing.</summary>
        MartNoise Any(MartNoise first, int count) => first + turn++ % count;

        /// <summary>Something only one of them hears: straight to their own ears.</summary>
        void Own(int who, MartNoise n, float volume, float pitch = 1f)
        {
            for (int i = 0; i < earCount; i++) if (ears[i].Who == who) Shot(n, volume, ears[i].Side, pitch, 0f);
        }

        void Listen()
        {
            earCount = 0;
            bool shared = GameManager.ViewportFor(0).HasValue && GameManager.ViewportFor(1).HasValue;
            for (int p = 0; p < 2; p++)
                if (GameManager.ViewportFor(p).HasValue)
                    ears[earCount++] = new Hearer { Who = p, At = eyeAt[p], Yaw = eyeYaw[p], Side = shared ? (p == 0 ? -0.4f : 0.4f) : 0f };
        }

        // ---------------------------------------------------------------- things that happen

        public void React(MartState s, Moment m)
        {
            Listen();
            int who = Mathf.Clamp(m.Who, 0, 1);
            float voice = who == 0 ? 1f : 1.12f, hard = Mathf.Clamp01(m.Much / Rules.Ride);
            switch (m.Kind)
            {
                case Happening.Take: At(MartNoise.Take, m.At, 0.4f, 4f); break;
                case Happening.In: At(Any(MartNoise.In1, 2), m.At, 0.55f, 4f); Own(who, MartNoise.Beep, 0.10f, 0.5f + 0.045f * s.Shoppers[who].Count); break;
                case Happening.Spill: At(Any(MartNoise.In1, 2), m.At, 0.4f, 5f, 1.25f); break;
                case Happening.Drop: At(Any(MartNoise.Drop1, 2), m.At, 0.5f * Mathf.Clamp01(m.Much / 3f), 4f, 1f, 0.12f); break;
                case Happening.Bump: At(MartNoise.Bump, m.At, 0.25f + 0.4f * hard, 4f); break;
                case Happening.Crash: At(MartNoise.Crash, m.At, 0.5f + 0.4f * hard, 7f, 1.05f); At(MartNoise.Oof, m.At, 0.5f, 5f, voice); duck = 0.5f; break;
                case Happening.Ram: At(MartNoise.Crash, m.At, 0.6f + 0.4f * hard, 8f, 0.94f); At(MartNoise.Oof, m.At, 0.6f, 6f, who == 0 ? 1.12f : 1f); duck = 0.7f; break;
                case Happening.Topple: At(MartNoise.Topple, m.At, 0.95f, 11f, 1f, 0f); duck = 0.8f; break;
                case Happening.Ride: At(MartNoise.Hop, m.At, 0.45f, 4f, voice); break;
                case Happening.Short: Own(who, MartNoise.Short, 0.5f); break;
                case Happening.Beep: At(MartNoise.Beep, m.At, 0.6f, 12f, 1f, 0f); break;
                case Happening.Paid: Shot(MartNoise.Paid, 0.9f, 0f, 1f, 0f); break;
                case Happening.LastCall: Shot(MartNoise.Chime, 0.6f, 0f, 1f, 0f); duck = 0.6f; break;
            }
            if (m.Kind == Happening.Paid) for (int p = 0; p < 2; p++) Own(p, p == who ? MartNoise.Won : MartNoise.Lost, 0.5f);
        }

        /// <summary>Tins, falling or kicked: how fast.</summary>
        public void Tin(Vector3 at, float speed) => At(Any(MartNoise.Tin1, 3), at, 0.4f * Mathf.Clamp01(speed / 3f), 5f, 1f, 0.12f);

        // ---------------------------------------------------------------- what goes on all the time

        public void Update(MartState s, float dt)
        {
            MartSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            Listen();
            bool going = s.Outcome == 0;
            // The fridges are at the back and on the right.
            hum.Set(0.12f * Master);
            for (int p = 0; p < 2; p++)
            {
                var c = s.Shoppers[p];
                var at = new Vector3(c.Cart.x, 0.3f, c.Cart.y);
                float speed = s.Pace > 0f ? c.Vel.magnitude + Mathf.Abs(c.Spin) * 0.008f : 0f, fast = Mathf.Clamp01(speed / Rules.Ride), near = Hear(at, 4f, out float pan);
                wheels[p].Set((0.05f + 0.33f * fast) * Mathf.Clamp01(speed * 1.5f) * near * Master, 0.55f + 0.75f * fast, pan);
                rush[p].Set(c.Riding ? 0.30f * fast * fast * near * Master : 0f, 0.8f + 0.5f * fast, pan);
                if (Mathf.Floor(c.Stride / 0.62f) != Mathf.Floor(stride[p] / 0.62f) && Mathf.Abs(c.Stride - stride[p]) < 0.5f) At(Any(MartNoise.Step1, 3), at, 0.10f + 0.12f * fast, 3f);
                stride[p] = c.Stride;
                if (c.Full && !full[p] && going) Own(p, MartNoise.Ready, 0.5f);
                full[p] = c.Full;
            }
            if (going && s.Clock < 10f && Mathf.CeilToInt(s.Clock) != Mathf.CeilToInt(lastTick)) Shot(MartNoise.Tick, 0.5f, 0f, s.Clock < 4f ? 1.25f : 1f, 0f);
            lastTick = s.Clock;

            // The same tune, but in a hurry, once the shop is about to close.
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.7f);
            quick = Mathf.MoveTowards(quick, s.Clock < Rules.LastCall ? 1f : 0f, dt * 0.5f);
            music.Set(0.30f * (1f - 0.6f * duck) * (going ? 1f : 0.35f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused), 1f + 0.16f * quick);
        }
    }
}
