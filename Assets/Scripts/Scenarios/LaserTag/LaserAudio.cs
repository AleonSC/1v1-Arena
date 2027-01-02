using Laser.Sim;
using UnityEngine;

namespace Laser
{
    /// <summary>What whoever sits here hears: shots and feet from where they are, and an arcade's music far down below them.</summary>
    public sealed class LaserAudio
    {
        readonly AudioSource music;
        readonly AudioSource[] shots = new AudioSource[14];
        readonly LaserView view;
        int next;
        float duck, band;

        public LaserAudio(LaserView view)
        {
            this.view = view;
            LaserSounds.Prepare();
            music = Source(true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(false);
        }

        AudioSource Source(bool loop)
        {
            var s = view.Camera.gameObject.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public void Reset() => duck = 0f;

        void Shot(Snd n, float volume, float pan = 0f, float pitch = 1f, float vary = 0f)
        {
            var clip = LaserSounds.Get(n);
            if (clip == null || volume < 0.01f || Time.timeScale <= 0f) return;
            var s = shots[next++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume * Sfx.Volume);
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = Mathf.Clamp(pan, -0.85f, 0.85f);
            s.Play();
        }

        public void Happen(Match g, in Laser.Sim.Event e)
        {
            int me = GameManager.LocalPlayer;
            bool mine = e.Who == me;
            var way = Quaternion.Inverse(view.Camera.transform.rotation) * (g.P[e.Who].At - g.P[me].At);
            float far = new Vector2(way.x, way.z).magnitude, near = mine ? 1f : 1f / (1f + far / 9f), pan = mine || far < 0.5f ? 0f : way.x / far * 0.8f;
            switch (e.Kind)
            {
                case Ev.Shot: Shot(Snd.Zap, mine ? 0.42f : 0.15f + 0.45f * near, mine ? 0.12f : pan, mine ? 1f : 0.82f, 0.03f); break;
                case Ev.Tag: if (mine) Shot(Snd.Tagged, 0.55f); else { Shot(Snd.Out, 0.8f); duck = 1f; } break;
                case Ev.Blocked: if (mine) Shot(Snd.Blocked, 0.4f); break;
                case Ev.Chip: Shot(mine ? Snd.Chip : Snd.Chipped, mine ? 0.6f : 0.5f); break;
                case Ev.Tower: Shot(mine ? Snd.Down : Snd.Lost, 0.85f); duck = 1f; break;
                case Ev.Wasted: if (mine) Shot(Snd.Blocked, 0.4f, 0f, 0.8f); break;
                case Ev.Empty: if (mine) Shot(Snd.Empty, 0.5f); break;
                case Ev.Fill: if (mine) Shot(e.N >= Rules.Shots ? Snd.Full : Snd.Fill, 0.4f, 0f, e.N >= Rules.Shots ? 1f : 0.8f + 0.06f * e.N); break;
                case Ev.Back: if (mine) Shot(Snd.Back, 0.5f); break;
                case Ev.Up: Shot(Snd.Up, 0.35f); break;
                case Ev.Hurry: Shot(Snd.Hurry, 0.4f); break;
                case Ev.Last: Shot(Snd.Last, 0.6f); break;
                case Ev.Foot: Shot(Snd.Foot, mine ? 0.16f : 0.06f + 0.9f * near * near, pan, mine ? 0.85f : 1.1f, 0.08f); break;
                case Ev.Jump: if (mine) Shot(Snd.Jump, 0.2f); break;
                case Ev.Land: Shot(Snd.Land, 0.45f * near, pan); break;
                case Ev.Over: Shot(e.N == 0 && (mine || NetSession.Watching) ? Snd.Win : Snd.Lose, 0.7f); duck = 1f; break;
            }
        }

        /// <param name="open">It has begun.</param>
        public void Update(Match g, bool open)
        {
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            if (music.clip == null && (music.clip = LaserSounds.Get(Snd.Music)) != null) music.Play();
            float dt = Time.unscaledDeltaTime;
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.8f);
            band = Mathf.MoveTowards(band, g.Over ? 0.05f : open ? 0.26f : 0.16f, dt * 0.25f);
            music.volume = band * Sfx.MusicVolume * (1f - 0.55f * duck) * (Time.timeScale > 0f ? 1f : 0.4f);
            music.pitch = Mathf.MoveTowards(music.pitch, open && !g.Over && g.Left < 20f ? 1.08f : 1f, dt * 0.05f); // it hurries at the end
        }
    }
}
