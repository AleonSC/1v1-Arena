using System;
using System.Threading.Tasks;
using Aces.Sim;
using UnityEngine;

namespace Aces
{
    /// <summary>
    /// What you hear: both engines and the wind as loops, and a sound for everything that happens. Each machine works it out for
    /// itself from the eyes it shows; with two of them, whoever is nearer to it hears it. The loops are made on another thread.
    /// </summary>
    public sealed class AcesAudio
    {
        const int Rate = 32000;
        static Task<float[][]> work;
        static readonly AudioClip[] clips = new AudioClip[4];

        readonly AudioSource[] engines = new AudioSource[2];
        readonly AudioSource wind, fire;
        readonly float[] pitch = { 1f, 1f }, far = new float[2];
        float up, beep, ring;
        bool on;

        public AcesAudio(GameObject host)
        {
            AudioSource Loop() { var s = host.AddComponent<AudioSource>(); s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f; s.volume = 0f; return s; }
            engines[0] = Loop(); engines[1] = Loop(); wind = Loop(); fire = Loop();
            if (work == null) work = Task.Run(Make);
        }

        /// <summary>How loud something is where it is heard best, 0 to 1, and on which side: -1 to 1.</summary>
        static float Heard(Vector3 at, AcesCamera[] eyes, float reach, out float side)
        {
            float best = 0f;
            side = 0f;
            for (int i = 0; i < 2; i++)
            {
                var part = GameManager.ViewportFor(i);
                if (!part.HasValue) continue;
                var eye = eyes[i].Camera.transform;
                Vector3 to = at - eye.position;
                float far = to.magnitude, loud = 1f / (1f + far / reach * (far / reach));
                if (loud <= best) continue;
                best = loud;
                side = part.Value.width < 0.9f ? (part.Value.x > 0f ? 0.45f : -0.45f) : 0.7f * Vector3.Dot(eye.right, to) / Mathf.Max(20f, far);
            }
            return best;
        }

        public void Happen(Battle b, Sim.Event e, AcesCamera[] eyes)
        {
            void Say(Sound s, float volume, float pitch, float reach) { float v = volume * Heard(e.At, eyes, reach, out _); if (v > 0.01f) Sfx.PlayLocal(s, v, pitch); }
            // Only for the one it is about, on whichever screen they have
            void Tell(int who, Sound s, float volume, float pitch) { if (GameManager.ViewportFor(who).HasValue) Sfx.PlayLocal(s, volume, pitch); }
            int who = Mathf.Clamp(e.Who, 0, 1);
            switch (e.Kind)
            {
                case Ev.Shot: Say(Sound.AceGun, b.P[who].Hot > 0f ? 0.62f : 0.5f, (who == 0 ? 0.92f : 1.06f) * (b.P[who].Hot > 0f ? 0.86f : 1f), 70f); break;
                case Ev.Hit: Say(Sound.AceClang, 0.75f, 1f, 60f); Tell(1 - who, Sound.Hit, 0.35f, 1.6f); break;
                case Ev.Deflect: Say(Sound.AceClang, 0.4f, 1.7f, 60f); break;
                case Ev.Chip: Say(Sound.Hit, 0.3f, 0.7f, 45f); break;
                case Ev.Rocket: Say(Sound.AceRocket, 0.8f, 1f, 90f); break;
                case Ev.RocketHit: Say(Sound.AceBlast, 0.9f, 1.15f, 160f); break;
                case Ev.RocketMiss: Say(Sound.AceBlast, 0.6f, 1.35f, 90f); break;
                case Ev.Shaken: Tell(who, Sound.Ding, 0.6f, 1.25f); break;
                case Ev.Empty: Tell(who, Sound.Empty, 0.8f, 0.8f); break;
                case Ev.Locked: Tell(who, Sound.AceLock, 0.6f, 1f); break;
                case Ev.Roll: Say(Sound.AceRoll, 0.75f, 1f, 45f); break;
                case Ev.Jam: Say(Sound.AceJam, 0.75f, 1f, 40f); break;
                case Ev.Scrape: Say(Sound.AceScrape, 0.9f, 1f, 60f); break;
                case Ev.Bump: Say(Sound.AceScrape, 1f, 0.75f, 80f); break;
                case Ev.Down: Say(Sound.AceBlast, 0.9f, 1.25f, 260f); Tell(1 - who, Sound.Cheer, 0.4f, 1.1f); break;
                case Ev.Boom: Say(Sound.AceBlast, 1f, 0.8f, 320f); break;
                case Ev.Back: Tell(who, Sound.Power, 0.4f, 1.2f); break;
                case Ev.Pop: Say(Sound.AcePop, 0.8f, 1f, 70f); Tell(who, Sound.Pickup, 0.55f, 1f); break;
                case Ev.Restock: Tell(who, Sound.Reload, 0.45f, 1.1f); break;
                case Ev.Flares: Say(Sound.AceFlare, 0.85f, 1f, 70f); break;
                case Ev.Lured: Say(Sound.AceBlast, 0.75f, 1.25f, 130f); Tell(who, Sound.Ding, 0.6f, 1.25f); break;
                case Ev.FlaresBack: Tell(who, Sound.Reload, 0.45f, 1.45f); break;
            }
        }

        public void Draw(Battle b, AcesPlane[] planes, AcesCamera[] eyes, bool started, float dt)
        {
            if (!on)
            {
                if (work == null || !work.IsCompleted || work.IsFaulted) return;
                for (int i = 0; i < clips.Length; i++)
                {
                    if (clips[i] == null) { var d = work.Result[i]; clips[i] = AudioClip.Create("Aces loop " + i, d.Length, 1, Rate, false); clips[i].SetData(d, 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
                    var s = i < 2 ? engines[i] : i == 2 ? wind : fire;
                    s.clip = clips[i];
                    s.Play();
                }
                on = true;
            }
            up = Mathf.MoveTowards(up, Time.timeScale <= 0f ? 0f : started ? 1f : 0.6f, Mathf.Max(dt, Time.unscaledDeltaTime) * 2f);
            float loud = up * Sfx.Volume, burning = 0f, rush = 0f;
            for (int i = 0; i < 2; i++)
            {
                var p = b.P[i];
                float heard = Heard(planes[i].At, eyes, 42f, out float side), was = far[i];
                far[i] = Mathf.Sqrt(Mathf.Max(0f, 1f / Mathf.Max(heard, 1e-4f) - 1f)) * 42f;
                // The note falls as it goes by
                float coming = dt > 0.0001f ? Mathf.Clamp((was - far[i]) / dt, -160f, 160f) : 0f;
                float want = (p.Flying ? 0.80f + 0.30f * p.Speed / Rules.Cruise * 0.7f + (p.Boosting ? 0.16f : p.Braking ? -0.12f : 0f) + p.Fwd.y * -0.05f : 0.75f + 0.3f * Mathf.Sin(Time.time * 19f)) * (1f + coming / 900f);
                pitch[i] = Mathf.Lerp(pitch[i], want, 1f - Mathf.Exp(-dt * 7f));
                engines[i].pitch = Mathf.Clamp(pitch[i], 0.3f, 2f);
                engines[i].panStereo = side;
                engines[i].volume = p.Burst && !p.Flying ? 0f : loud * heard * (0.34f + (p.Boosting ? 0.14f : 0f));
                if (!p.Flying && !p.Burst || p.Flying && p.Hp < Rules.Health * 0.28f) burning = Mathf.Max(burning, heard);
                if (!GameManager.ViewportFor(i).HasValue || !p.Flying) continue;
                rush = Mathf.Max(rush, Mathf.InverseLerp(35f, 125f, p.Speed) * 0.5f + Mathf.Clamp01(p.Turning.magnitude / 90f) * 0.3f + (p.Rolling ? 0.3f : 0f));

                // A rocket on the way: beeps that come quicker the nearer it is
                if (started && !b.Over && b.Coming(i, out float dist) >= 0 && (beep -= dt) <= 0f)
                {
                    beep = Mathf.Lerp(0.09f, 0.45f, dist / 520f);
                    Sfx.PlayLocal(Sound.Beep, 0.55f, dist < Battle.ShakeRange ? 1.75f : 1.3f);
                }
                // Aiming one: ticks until it has them
                if (started && !b.Over && p.Lock > 0.12f && p.Lock < 1f && p.Rockets > 0 && (ring -= dt) <= 0f) { ring = 0.13f; Sfx.PlayLocal(Sound.Click, 0.3f, 0.8f + p.Lock * 0.7f); }
            }
            wind.volume = Mathf.MoveTowards(wind.volume, loud * rush * 0.36f, dt * 1.4f);
            wind.pitch = 0.75f + rush * 0.5f;
            fire.volume = Mathf.MoveTowards(fire.volume, loud * burning * 0.45f, dt * 2f);
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        /// <summary>A band of sound that rings.</summary>
        struct Ringing
        {
            float low, band; readonly float f, q;
            public Ringing(float hz, float sharp) { low = band = 0f; f = 2f * (float)Math.Sin(Math.PI * Math.Min(hz, Rate * 0.16f) / Rate); q = 1f / sharp; }
            public float Run(float v) { low += f * band; float high = v - low - q * band; band += f * high; return band; }
        }

        static float[][] Make() => new[] { Engine(1), Engine(2), Wind(), Fire() };

        /// <summary>which: 1 a big round engine with nine cylinders in a star, that rumbles; 2 a slim one with twelve in two rows, that sings.</summary>
        static float[] Engine(int which)
        {
            int cylinders = which == 1 ? 18 : 24; // bangs in the two turns after which it starts again
            float turns = which == 1 ? 34f : 40f; // a second
            const int rounds = 30;
            int n = (int)(rounds * 2 / turns * Rate);
            var rng = new System.Random(which);
            float Noise() => (float)rng.NextDouble() * 2f - 1f;
            var strong = new float[cylinders]; var late = new float[cylinders];
            for (int c = 0; c < cylinders; c++) { strong[c] = 1f + Noise() * (which == 1 ? 0.42f : 0.22f); late[c] = Noise() * (which == 1 ? 0.10f : 0.05f); }
            var push = new float[n];
            float gap = (float)n / (rounds * cylinders);
            for (int k = 0; k < rounds * cylinders; k++)
            {
                float at = (k + late[k % cylinders]) * gap, hard = strong[k % cylinders] * (1f + Noise() * 0.08f), fall = gap * (which == 1 ? 0.24f : 0.20f);
                int first = (int)Math.Ceiling(at), length = (int)(fall * 7f);
                for (int i = 0; i < length; i++)
                {
                    float t = first + i - at;
                    push[((first + i) % n + n) % n] += ((1f - (float)Math.Exp(-t / 5f)) * (float)Math.Exp(-t / fall) - 0.3f * (float)Math.Exp(-t / (fall * 2.4f))) * hard;
                }
            }
            float[] hz = which == 1 ? new[] { 74f, 150f, 310f, 720f, 1500f } : new[] { 96f, 240f, 480f, 1050f, 2300f }, sharp = { 1.4f, 2f, 2.6f, 2.4f, 1.8f }, much = which == 1 ? new[] { 1.8f, 1.5f, 0.9f, 0.42f, 0.16f } : new[] { 1.1f, 1.5f, 1.2f, 0.62f, 0.30f };
            var pipes = new Ringing[hz.Length];
            for (int i = 0; i < pipes.Length; i++) pipes[i] = new Ringing(hz[i], sharp[i]);
            var air = new Ringing(900f, 0.8f);
            var o = new float[n];
            int blades = which == 1 ? 3 : 4;
            for (int pass = 0; pass < 2; pass++) // the first time round only sets it ringing, so that the end runs into the start
                for (int i = 0; i < n; i++)
                {
                    // The propeller turns half as fast as the engine, and beats the air
                    double prop = (double)i / n * rounds * blades;
                    float beat = (float)Math.Pow(0.5 + 0.5 * Math.Cos(prop * 2 * Math.PI), 3), sum = 0f, v = push[i];
                    for (int k = 0; k < pipes.Length; k++) sum += pipes[k].Run(v + Noise() * 0.05f) * much[k];
                    sum = sum * (0.78f + 0.3f * beat) + air.Run(Noise()) * (0.05f + 0.12f * beat) + (float)Math.Sin(prop * 2 * Math.PI) * 0.28f;
                    if (pass == 1) o[i] = sum;
                }
            return Level(o, 0.85f, 1.5f);
        }

        static float[] Wind()
        {
            var rng = new System.Random(9);
            int n = Rate * 3, over = Rate / 2;
            var raw = new float[n + over];
            Ringing low = new Ringing(260f, 0.7f), high = new Ringing(1300f, 0.9f), thin = new Ringing(3400f, 1.4f);
            for (int i = 0; i < raw.Length; i++)
            {
                float v = (float)rng.NextDouble() * 2f - 1f, t = i / (float)Rate;
                raw[i] = low.Run(v) + high.Run(v) * (0.5f + 0.2f * (float)Math.Sin(t * 5.1f)) + thin.Run(v) * 0.22f;
            }
            return Level(Closed(raw, n, over), 0.8f, 0.6f);
        }

        static float[] Fire()
        {
            var rng = new System.Random(4);
            int n = Rate * 2, over = Rate / 3;
            var raw = new float[n + over];
            Ringing low = new Ringing(120f, 0.8f), snap = new Ringing(2100f, 2f);
            float crack = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float v = (float)rng.NextDouble() * 2f - 1f;
                if (rng.NextDouble() < 0.0007) crack = 1f;
                crack *= 0.994f;
                raw[i] = low.Run(v) * 1.2f + snap.Run(v * crack) * 1.4f;
            }
            return Level(Closed(raw, n, over), 0.8f, 0.8f);
        }

        /// <summary>Makes a loop of it: the piece past the end fades into the beginning.</summary>
        static float[] Closed(float[] raw, int n, int over)
        {
            var o = new float[n];
            for (int i = 0; i < n; i++) { float u = Math.Min(1f, i / (float)over); o[i] = i < over ? raw[i] * (float)Math.Sqrt(u) + raw[n + i] * (float)Math.Sqrt(1f - u) : raw[i]; }
            return o;
        }

        static float[] Level(float[] v, float to, float drive)
        {
            float sum = 0f, peak = 1e-4f;
            foreach (float x in v) sum += x * x;
            float mean = (float)Math.Sqrt(sum / v.Length) + 1e-6f;
            for (int i = 0; i < v.Length; i++) { v[i] = (float)Math.Tanh(v[i] / mean * 0.45f * drive); peak = Math.Max(peak, Math.Abs(v[i])); }
            for (int i = 0; i < v.Length; i++) v[i] *= to / peak;
            return v;
        }
    }
}
