using System;
using System.Threading.Tasks;
using Claim.Sim;
using UnityEngine;

namespace Claim
{
    /// <summary>
    /// What you hear, by way of the suit: jets and cutters as loops, a sound for whatever happens, and the music. Each machine works
    /// it out for itself from the eyes it shows; with two of them, whoever is nearer to it hears it. The loops are made on another thread.
    /// </summary>
    public sealed class ClaimAudio
    {
        const int Rate = 32000;
        static Task<float[][]> work;
        static readonly AudioClip[] clips = new AudioClip[3];

        readonly AudioSource[] jets = new AudioSource[2], cutters = new AudioSource[2];
        readonly AudioSource pull;
        readonly ClaimMusic music;
        readonly float[] siren = new float[2], fuse = new float[Dig.MaxCharges], thump = new float[2];
        float up, chime;
        int chimes;
        bool on;

        public ClaimAudio(GameObject host)
        {
            AudioSource Loop() { var s = host.AddComponent<AudioSource>(); s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f; s.volume = 0f; return s; }
            for (int i = 0; i < 2; i++) { jets[i] = Loop(); cutters[i] = Loop(); }
            pull = Loop();
            music = new ClaimMusic(host);
            if (work == null) work = Task.Run(Make);
        }

        /// <summary>How loud something is where it is heard best, 0 to 1, and on which side: -1 to 1.</summary>
        static float Heard(Vector3 at, ClaimCamera[] eyes, float reach, out float side)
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
                side = part.Value.width < 0.9f ? (part.Value.x > 0f ? 0.45f : -0.45f) : 0.7f * Vector3.Dot(eye.right, to) / Mathf.Max(12f, far);
            }
            return best;
        }

        // Only for the one it is about, on whichever screen they have
        static void Tell(int who, Sound s, float volume, float pitch) { if (GameManager.ViewportFor(who).HasValue) Sfx.PlayLocal(s, volume, pitch); }

        public void Happen(Dig d, Sim.Event e, ClaimCamera[] eyes)
        {
            void Say(Sound s, float volume, float pitch, float reach) { float v = volume * Heard(e.At, eyes, reach, out _); if (v > 0.012f) Sfx.PlayLocal(s, v, pitch); }
            int who = Mathf.Clamp(e.Who, 0, 1), other = 1 - who;
            switch (e.Kind)
            {
                case Ev.Mined: Say(Sound.StoneHit, 0.6f, 1.25f, 22f); Tell(who, e.N == 0 ? Sound.Ding : Sound.SunderChime, e.N == 0 ? 0.32f : 0.4f, e.N == 0 ? 0.9f : e.N == 1 ? 1f : 1.35f); break;
                case Ev.Dry: Say(Sound.Crumble, 0.4f, 0.9f, 20f); break;
                case Ev.Hooked: Say(Sound.Snap, 0.45f, 1.25f, 14f); Tell(who, Sound.Pickup, 0.3f, 1f + 0.07f * d.M[who].Count); break;
                case Ev.Dropped: Say(Sound.Snap, 0.4f, 0.8f, 16f); break;
                case Ev.Cut: Say(Sound.Sever, 0.8f, 1f, 30f); Tell(who, Sound.AceJam, 0.35f, 1.4f); Tell(other, Sound.Ding, 0.5f, 1.3f); break;
                case Ev.Bank:
                    // Each one a note higher, as long as they keep coming
                    chimes = chime > 0f ? chimes + 1 : 0; chime = 0.7f;
                    Say(Sound.Coins, 0.5f, 1f + 0.05f * Mathf.Min(chimes, 8), 40f);
                    Tell(who, Sound.Ding, 0.45f, Mathf.Pow(1.0595f, new[] { 0, 2, 4, 7, 9, 12, 14, 16, 19 }[Mathf.Min(chimes, 8)]) * 0.8f);
                    break;
                case Ev.Throw: Say(Sound.AcePop, 0.4f, 1.5f, 22f); break;
                case Ev.Stick: Say(Sound.Bolt, 0.7f, 1f, 24f); if (e.N == (int)Stuck.Miner) Tell(other, Sound.AceClang, 0.6f, 0.9f); break;
                case Ev.Restock: Tell(who, Sound.Reload, 0.4f, 1.15f); break;
                case Ev.Empty: Tell(who, Sound.Empty, 0.7f, 0.9f); break;
                case Ev.Defused: Tell(who, Sound.Ding, 0.4f, 1.2f); break;
                case Ev.Blast: Say(Sound.AceBlast, 1f, 1f, 60f); break;
                case Ev.Crystal: Say(Sound.IceShatter, 0.9f, 0.9f, 50f); Say(Sound.AceBlast, 0.6f, 1.45f, 50f); break;
                case Ev.Booby: Say(Sound.AceBlast, 1f, 0.75f, 90f); Tell(other, Sound.Cheer, 0.4f, 1.1f); break;
                case Ev.Jam: Say(Sound.AceJam, 0.8f, 0.8f, 50f); Tell(who, Sound.AceJam, 0.5f, 0.8f); break;
                case Ev.Unjam: Say(Sound.Power, 0.4f, 1f, 40f); break;
                case Ev.Alarm: Tell(who, Sound.WarHorn, 0.45f, 1.5f); break;
                case Ev.Spill: Say(Sound.Collapse, 0.8f, 1.2f, 50f); Say(Sound.Coins, 0.8f, 0.75f, 50f); Tell(who, Sound.AceJam, 0.6f, 0.7f); break;
                case Ev.Burn: Say(Sound.Sizzle, 0.45f, 1.1f, 20f); Tell(who, Sound.Hurt, 0.25f, 1.2f); break;
                case Ev.Dazed: Say(Sound.WardBreak, 0.9f, 0.85f, 34f); Tell(who, Sound.SaberOff, 0.7f, 0.7f); Tell(other, Sound.Ding, 0.5f, 1.5f); break;
                case Ev.Woken: Tell(who, Sound.SaberOn, 0.5f, 1.1f); break;
                case Ev.Ram: Say(Sound.SunderPunch, 0.9f, 1f, 26f); break;
                case Ev.Wallop: Say(Sound.StoneHit, 0.9f, 0.8f, 24f); Tell(who, Sound.Hurt, 0.4f, 1f); break;
                case Ev.Bump: Say(Sound.Bump, Mathf.Clamp(e.N / 24f, 0.35f, 0.9f), 0.8f, 14f); break;
                case Ev.Clunk: Say(Sound.StoneHit, Mathf.Clamp(e.N / 40f, 0.1f, 0.5f), 1.1f, 12f); break;
                case Ev.Rush: Sfx.PlayLocal(Sound.WarHorn, 0.7f, 0.8f); break;
                case Ev.Won: Say(Sound.Coins, 1f, 0.9f, 200f); Tell(who, Sound.Cheer, 0.6f, 1f); break;
            }
        }

        public void Draw(Dig d, ClaimView view, ClaimCamera[] eyes, bool started, float dt)
        {
            chime -= dt;
            int most = Mathf.Max(d.Ships[0].Score, d.Ships[1].Score);
            float close = (d.M[0].Pos - d.M[1].Pos).magnitude, heat = d.Rushed ? 1f : most > Rules.Goal * 0.8f ? 0.9f : 0.55f * Mathf.InverseLerp(48f, 18f, close);
            music.Draw(heat, !started || d.Over, dt);
            if (!on)
            {
                if (work == null || !work.IsCompleted || work.IsFaulted) return;
                for (int i = 0; i < clips.Length; i++)
                    if (clips[i] == null) { var v = work.Result[i]; clips[i] = AudioClip.Create("Claim loop " + i, v.Length, 1, Rate, false); clips[i].SetData(v, 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
                for (int i = 0; i < 2; i++) { jets[i].clip = clips[0]; cutters[i].clip = clips[1]; jets[i].Play(); cutters[i].Play(); }
                pull.clip = clips[2]; pull.Play();
                on = true;
            }
            up = Mathf.MoveTowards(up, Time.timeScale <= 0f ? 0f : 1f, Mathf.Max(dt, Time.unscaledDeltaTime) * 3f);
            float loud = up * Sfx.Volume, drawing = 0f, side;
            for (int i = 0; i < 2; i++)
            {
                var m = d.M[i];
                float push = !started || !m.Awake || d.Over ? 0f : m.Boosting ? 1f : 0.42f * Mathf.Clamp01(m.Held.Move.magnitude), heard = Heard(view.Miners[i].At, eyes, 13f, out side);
                jets[i].panStereo = side;
                jets[i].volume = Mathf.MoveTowards(jets[i].volume, loud * push * heard * 0.42f, dt * 2.6f);
                jets[i].pitch = Mathf.MoveTowards(jets[i].pitch, m.Boosting ? 1.22f : 0.86f, dt * 3f);
                bool cuts = started && m.Cutting && !d.Over, bites = m.Target != Aim.Nothing;
                cutters[i].panStereo = side;
                cutters[i].volume = Mathf.MoveTowards(cutters[i].volume, cuts ? loud * Mathf.Max(heard, bites ? Heard(m.Spot, eyes, 11f, out _) : 0f) * (bites ? 0.40f : 0.24f) : 0f, dt * 5f);
                // It climbs while something is nearly through
                float through = m.Target == Aim.Vein ? d.Left[m.Which] - Mathf.Floor(d.Left[m.Which]) : m.Target == Aim.Line ? m.LineCut / Rules.LineTime : m.Target == Aim.Hatch ? d.Ships[m.Which].Hatch : m.Target == Aim.Rival ? d.M[1 - i].Heat : 0f;
                cutters[i].pitch = Mathf.MoveTowards(cutters[i].pitch, (i == 0 ? 0.96f : 1.06f) * (bites ? 0.95f + 0.45f * Mathf.Clamp01(through) : 0.85f), dt * 4f);
                if (m.Drawing >= 0) drawing = Mathf.Max(drawing, heard);

                if (!GameManager.ViewportFor(i).HasValue || !started || d.Over) continue;
                // Somebody is at your silo
                if (d.Ships[i].Alarm > 0f && (siren[i] -= dt) <= 0f) { siren[i] = 0.42f; Sfx.PlayLocal(Sound.AceLock, 0.55f, 0.72f); }
                // The suit's warning
                if (m.Awake && m.Heat > 0.5f && (thump[i] -= dt) <= 0f) { thump[i] = Mathf.Lerp(0.5f, 0.16f, m.Heat); Sfx.PlayLocal(Sound.Beep, 0.35f, 1.5f); }
            }
            pull.volume = Mathf.MoveTowards(pull.volume, loud * drawing * 0.26f, dt * 2f);
            for (int k = 0; k < Dig.MaxCharges; k++)
            {
                var c = d.Charges[k];
                if (c.State != Stuck.Miner && c.State != Stuck.Ship) { fuse[k] = 0f; continue; }
                if ((fuse[k] -= dt) > 0f) continue;
                fuse[k] = Mathf.Lerp(0.07f, 0.34f, c.Left / Rules.Fuse);
                float v = 0.7f * Heard(d.Spot(k), eyes, 30f, out _);
                if (v > 0.02f) Sfx.PlayLocal(Sound.Beep, v, Mathf.Lerp(2f, 1.4f, c.Left / Rules.Fuse));
            }
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        /// <summary>A band of sound that rings.</summary>
        internal struct Ringing
        {
            float low, band; readonly float f, q;
            public Ringing(float hz, float sharp) { low = band = 0f; f = 2f * (float)Math.Sin(Math.PI * Math.Min(hz, Rate * 0.16f) / Rate); q = 1f / sharp; }
            public float Run(float v) { low += f * band; float high = v - low - q * band; band += f * high; return band; }
        }

        static float[][] Make() => new[] { Jet(), Cutter(), Draws() };

        static float[] Jet()
        {
            var rng = new System.Random(3);
            int n = Rate * 2, over = Rate / 3;
            var raw = new float[n + over];
            Ringing low = new Ringing(95f, 0.9f), body = new Ringing(420f, 0.8f), hiss = new Ringing(2600f, 0.9f);
            for (int i = 0; i < raw.Length; i++)
            {
                float v = (float)rng.NextDouble() * 2f - 1f, t = i / (float)Rate;
                raw[i] = low.Run(v) * 1.6f + body.Run(v) * (0.7f + 0.12f * (float)Math.Sin(t * 47f)) + hiss.Run(v) * 0.11f;
            }
            return Level(Closed(raw, n, over), 0.8f, 0.9f);
        }

        /// <summary>A buzz of a few notes that are nearly the same, so that it beats, with a crackle on top.</summary>
        static float[] Cutter()
        {
            var rng = new System.Random(8);
            int n = Rate * 2; // every note fits in it a whole number of times
            var o = new float[n];
            Ringing fizz = new Ringing(3200f, 1.6f);
            float crack = 0f;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < n; i++)
                {
                    double t = i / (double)Rate;
                    float a = Saw(t * 110) + Saw(t * 110.5) + 0.7f * Saw(t * 220.5) + 0.5f * Saw(t * 330), v = (float)rng.NextDouble() * 2f - 1f;
                    if (rng.NextDouble() < 0.0016) crack = 1f;
                    crack *= 0.992f;
                    a *= 0.75f + 0.25f * (float)Math.Sin(t * 2 * Math.PI * 27);
                    o[i] = a * 0.22f + (float)Math.Sin(t * 2 * Math.PI * 880) * 0.10f + fizz.Run(v * (0.15f + crack)) * 0.6f;
                }
            return Level(o, 0.75f, 0.8f);
        }

        static float[] Draws()
        {
            int n = Rate * 2;
            var o = new float[n];
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate, w = 2 * Math.PI;
                o[i] = (float)((0.6 + 0.4 * Math.Sin(w * 7 * t)) * (Math.Sin(w * 196 * t + 2.2 * Math.Sin(w * 7 * t)) + 0.5 * Math.Sin(w * 294 * t) + 0.25 * Math.Sin(w * 588 * t)));
            }
            return Level(o, 0.7f, 0.5f);
        }

        internal static float Saw(double p) => (float)(2 * (p - Math.Floor(p)) - 1);

        /// <summary>Makes a loop of it: the piece past the end fades into the beginning.</summary>
        static float[] Closed(float[] raw, int n, int over)
        {
            var o = new float[n];
            for (int i = 0; i < n; i++) { float u = Math.Min(1f, i / (float)over); o[i] = i < over ? raw[i] * (float)Math.Sqrt(u) + raw[n + i] * (float)Math.Sqrt(1f - u) : raw[i]; }
            return o;
        }

        internal static float[] Level(float[] v, float to, float drive)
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
