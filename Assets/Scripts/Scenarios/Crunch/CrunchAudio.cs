using Crunch.Sim;
using UnityEngine;

namespace Crunch
{
    /// <summary>What you hear: a low hum for each god's black hole that gets deeper as it grows, planets that gather, fly and fall in, and the powers.</summary>
    public sealed class CrunchAudio
    {
        readonly AudioSource[] once = new AudioSource[10], hole = new AudioSource[2], gather = new AudioSource[2];
        readonly AudioSource danger;
        readonly int who;
        float up, hits, took, bounced, quiet;
        int next;

        /// <param name="who">Who plays here, or -1 for somebody who only watches.</param>
        public CrunchAudio(GameObject host, int who)
        {
            this.who = who;
            AudioSource New(bool loop) { var s = host.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; if (loop) s.volume = 0f; return s; }
            for (int i = 0; i < once.Length; i++) once[i] = New(false);
            for (int p = 0; p < 2; p++) { hole[p] = New(true); gather[p] = New(true); }
            danger = New(true);
            CrunchSounds.Prepare();
        }

        void Say(Snd what, float volume, float pitch = 1f, float side = 0f)
        {
            var clip = CrunchSounds.Get(what);
            if (clip == null || volume * Sfx.Volume < 0.01f) return;
            var s = once[next];
            next = (next + 1) % once.Length;
            s.Stop();
            s.clip = clip; s.volume = Mathf.Clamp01(volume) * Sfx.Volume; s.pitch = pitch; s.panStereo = side;
            s.Play();
        }

        static float Side(float x) => Mathf.Clamp(x / 55f, -0.7f, 0.7f);

        public void Happen(Heavens h, in Moment m)
        {
            float x = Side(h.G[m.Who].At.x), luck = Random.Range(0.95f, 1.06f);
            switch (m.Kind)
            {
                case Ev.Throw: Say(Snd.Throw, 0.3f + 0.45f * m.N / 100f, luck * (1.15f - 0.3f * m.N / 100f), x); break;
                case Ev.Cast: Say(m.N == (int)Power.White ? Snd.White : m.N == (int)Power.Quake ? Snd.Quake : Rules.Good(m.N) ? Snd.Good : Snd.Bad, 0.7f, 1f, x * 0.6f); break;
                case Ev.Merge: Say(Snd.Merge, 0.9f, luck, x); break;
                case Ev.Over:
                    Say(h.Fate == Fate.Crunch ? Snd.Crunch : Snd.Rogue, 0.95f);
                    Say(who < 0 || h.Loser != who ? Snd.Win : Snd.Lose, 0.6f);
                    break;
            }
        }

        /// <summary>After every step: what fell in, what changed hands. Many at once become one sound.</summary>
        public void Hear(Swarm s) { for (int p = 0; p < 2; p++) { hits += s.Hits[p]; bounced += s.Bounced[p]; took += s.Took[p]; } }

        public void Update(Heavens h, bool open, float dt)
        {
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            up = Mathf.MoveTowards(up, Time.timeScale <= 0f ? 0f : 1f, real * 4f);
            if (Time.timeScale <= 0f) foreach (var s in once) if (s.isPlaying) s.volume = Mathf.MoveTowards(s.volume, 0f, real);
            for (int p = 0; p < 2; p++)
            {
                var g = h.G[p];
                float full = Mathf.Clamp01(g.Mass / Rules.Full), x = Side(g.At.x);
                Loop(hole[p], Snd.Hole, !g.Alive || h.Over ? 0f : 0.10f + 0.20f * full + 0.12f * g.Pulse, 1.5f - 0.75f * full, x, real);
                Loop(gather[p], Snd.Gather, g.Wind > 0f ? (p == who ? 0.22f : 0.13f) * (0.3f + 0.7f * g.Wind) : 0f, 0.8f + 0.7f * g.Wind, x, real * 3f);
            }
            float mass = who >= 0 ? h.G[who].Mass : Mathf.Max(h.G[0].Mass, h.G[1].Mass);
            Loop(danger, Snd.Danger, open && !h.Over ? 0.28f * Mathf.Clamp01((mass - 70f) / 20f) : 0f, 1f + 0.4f * Mathf.Clamp01((mass - 85f) / 15f), 0f, real);

            quiet -= dt;
            if (quiet > 0f || !open) return;
            if (hits > 6f) { Say(Snd.Hit, Mathf.Clamp(0.12f + hits * 0.008f, 0f, 0.6f), Random.Range(0.8f, 1.2f)); quiet = 0.07f; }
            else if (bounced > 8f) { Say(Snd.Bounce, 0.35f, Random.Range(0.9f, 1.15f)); quiet = 0.1f; }
            else if (took > 14f) { Say(Snd.Take, Mathf.Clamp(0.06f + took * 0.002f, 0f, 0.28f), Random.Range(0.8f, 1.3f)); quiet = 0.09f; }
            if (quiet > 0f) hits = bounced = took = 0f;
        }

        void Loop(AudioSource s, Snd what, float volume, float pitch, float side, float dt)
        {
            if (s.clip == null)
            {
                s.clip = CrunchSounds.Get(what);
                if (s.clip == null) return;
                s.Play();
            }
            s.volume = Mathf.MoveTowards(s.volume, volume * up * Sfx.Volume, dt * 1.2f);
            s.pitch = pitch; s.panStereo = side;
        }
    }
}
