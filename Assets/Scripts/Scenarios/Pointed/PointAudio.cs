using Pointed.Sim;
using UnityEngine;

namespace Pointed
{
    /// <summary>What whoever sits here hears. The seeker has a merry tune, the one who hides a crowd that falls silent as the pointer comes near, and their own heart.</summary>
    public sealed class PointAudio
    {
        readonly PointView view;
        readonly AudioSource crowd, tune, dread, heart;
        readonly AudioSource[] shots = new AudioSource[12];
        int next;
        float duck, tick, foot, loud;

        public PointAudio(PointView view)
        {
            this.view = view;
            PointSounds.Prepare();
            crowd = Source(true); tune = Source(true); dread = Source(true); heart = Source(false);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(false);
        }

        AudioSource Source(bool loop)
        {
            var s = view.Eye.gameObject.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public void Reset() { duck = tick = foot = 0f; }

        void Shot(Snd n, float volume, float pan = 0f, float pitch = 1f, float vary = 0f)
        {
            var clip = PointSounds.Get(n);
            if (clip == null || volume < 0.01f || Time.timeScale <= 0f) return;
            var s = shots[next++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume * Sfx.Volume);
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = Mathf.Clamp(pan, -0.8f, 0.8f);
            s.Play();
        }

        /// <summary>How loud something at a place is to the one who hides, and on which side.</summary>
        float Heard(Match g, Vector2 from, out float pan)
        {
            var way = from - g.At;
            float far = way.magnitude;
            pan = far < 0.5f ? 0f : Mathf.Sin(Mathf.Atan2(way.x, way.y) - view.Yaw * Mathf.Deg2Rad) * 0.7f;
            return 1f / (1f + far / 8f);
        }

        /// <param name="seat">Somebody plays here.</param>
        public void Happen(Match g, in Sim.Event e, bool hides, bool seat)
        {
            float pan, near = Heard(g, view.Pointer, out pan);
            switch (e.Kind)
            {
                case Ev.Stab: if (hides) Shot(Snd.Swing, 0.25f + 0.6f * near, pan); else Shot(Snd.Click, 0.6f); break;
                case Ev.Miss: if (hides) { Shot(Snd.Land, 0.2f + 0.8f * near, pan); duck = 1f; } else Shot(Snd.Miss, 0.6f); break;
                case Ev.Ready: if (hides) Shot(Snd.Tick, 0.5f * near, pan); else Shot(Snd.Ready, 0.45f); break;
                case Ev.Ticket: if (hides) Shot(Snd.Ticket, 0.7f, 0f, 1f + 0.02f * g.Got); else Shot(Snd.Lost, 0.55f); break;
                case Ev.Copy: if (hides) Shot(Snd.Copy, 0.6f); break;
                case Ev.Wear: if (hides) Shot(Snd.Wear, 0.55f); break;
                case Ev.Off: if (hides) Shot(Snd.Off, 0.6f); break;
                case Ev.Again: if (hides) Shot(Snd.Again, 0.4f); break;
                case Ev.No: if (hides) Shot(Snd.No, 0.4f); break;
                case Ev.Hurry: Shot(Snd.Hurry, 0.45f); break;
                case Ev.Over:
                    duck = 1f;
                    if (e.N == (int)End.Found) { if (hides) { Shot(Snd.Land, 1f); Shot(Snd.Caught, 0.8f); } else Shot(Snd.Found, 0.75f); }
                    else Shot((e.N == (int)End.Away) == hides || !seat ? Snd.Away : Snd.Late, 0.7f);
                    break;
            }
        }

        static void Run(AudioSource s, Snd n, float volume)
        {
            if (s.clip == null && (s.clip = PointSounds.Get(n)) != null) s.Play();
            s.volume = volume;
        }

        public void Update(Match g, bool open, bool hides)
        {
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            float dt = Time.unscaledDeltaTime, run = Time.timeScale > 0f ? 1f : 0.3f, fear = view.Fear;
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.6f);
            loud = Mathf.MoveTowards(loud, g.Over ? 0.15f : open ? 1f : 0.6f, dt * 0.7f);
            Run(crowd, Snd.Crowd, (hides ? 0.34f * (1f - 0.75f * fear) : 0.10f) * loud * (1f - 0.7f * duck) * Sfx.Volume * run);
            Run(tune, Snd.Tune, (hides ? 0f : 0.24f) * loud * (1f - 0.7f * duck) * Sfx.MusicVolume * run);
            Run(dread, Snd.Dread, (hides ? 0.10f + 0.55f * fear : 0f) * loud * Sfx.MusicVolume * run);
            dread.pitch = 1f + 0.12f * fear;
            if (!hides || !open || g.Over || Time.timeScale <= 0f) return;

            // The heart: faster and louder the nearer it is
            if (fear > 0.12f && (tick -= dt) <= 0f)
            {
                tick = Mathf.Lerp(1.15f, 0.52f, fear);
                heart.clip = PointSounds.Get(Snd.Heart);
                heart.volume = Mathf.Clamp01(0.95f * fear) * Sfx.Volume;
                if (heart.clip != null) heart.Play();
            }
            if (g.Glass > 0f && Mathf.FloorToInt(g.Glass * 2f) != Mathf.FloorToInt((g.Glass + dt) * 2f)) Shot(Snd.Tick, 0.7f * Heard(g, view.Pointer, out float side), side);
            if ((foot += g.Speed * dt) > (g.Speed > 3f ? 1.05f : 0.72f)) { foot = 0f; Shot(Snd.Step, g.Speed > 3f ? 0.3f : 0.14f, 0f, 1f, 0.08f); }
        }
    }
}
