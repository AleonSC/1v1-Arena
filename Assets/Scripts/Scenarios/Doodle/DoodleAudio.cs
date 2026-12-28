using Doodle.Sim;
using UnityEngine;

namespace Doodle
{
    /// <summary>The sound of it. Both hear the same: they look at the same sheet.</summary>
    public sealed class DoodleAudio
    {
        readonly AudioSource music, scratch, rub;
        readonly AudioSource[] shots = new AudioSource[10];
        int next, second;
        float step, rubbed;
        Vector2 pen;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public DoodleAudio(GameObject host)
        {
            DoodleSounds.Prepare();
            music = Source(host, true); scratch = Source(host, true); rub = Source(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        static void Loop(AudioSource s, DoodleNoise n, float volume, float pitch, float pan, float dt)
        {
            if (s.clip == null && (s.clip = DoodleSounds.Get(n)) == null) return;
            s.volume = Mathf.Lerp(s.volume, volume, 1f - Mathf.Exp(-22f * dt));
            s.pitch = pitch; s.panStereo = pan;
            bool heard = volume > 0.002f || s.volume > 0.004f;
            if (heard && !s.isPlaying) s.Play(); else if (!heard && s.isPlaying) s.Pause();
        }

        void Shot(DoodleNoise n, float volume, float pan = 0f, float vary = 0.05f)
        {
            var clip = DoodleSounds.Get(n);
            if (clip == null || Time.timeScale <= 0f) return;
            var s = shots[next++ % shots.Length];
            s.clip = clip; s.volume = Mathf.Clamp01(volume * Sfx.Volume); s.pitch = 1f + Random.Range(-vary, vary); s.panStereo = pan;
            s.Play();
        }

        /// <summary>From the side of the sheet it happens on.</summary>
        static float Side(Vector2 at) => Mathf.Clamp((at.x - 500f) / 900f, -0.5f, 0.5f);

        public void Hear(Sim.Event e)
        {
            float pan = Side(e.At);
            switch (e.Kind)
            {
                case Ev.Wall: Shot(DoodleNoise.Wall, 0.5f, pan); break;
                case Ev.Hole: Shot(DoodleNoise.Hole, 0.6f, pan); break;
                case Ev.Mud: Shot(DoodleNoise.Mud, 0.5f, pan); break;
                case Ev.Snap: Shot(DoodleNoise.Snap, 0.9f, pan); break;
                case Ev.Fall: Shot(DoodleNoise.Fall, 0.6f, pan); break;
                case Ev.Rub: rubbed = 0.25f; break;
                case Ev.Flip: Shot(DoodleNoise.Flip, 0.7f, pan, 0f); break;
                case Ev.Swap: Shot(DoodleNoise.Bell, 0.5f, 0f, 0f); break;
                case Ev.Over: Shot(DoodleNoise.Over, 0.7f, 0f, 0f); break;
            }
        }

        public void Update(Game g, bool open, float dt)
        {
            DoodleSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            float real = Time.unscaledDeltaTime, on = Time.timeScale > 0f ? Sfx.Volume : 0f;
            bool live = open && g.Now == Stage.Run;
            float quick = dt > 0f ? Mathf.Clamp01(Vector2.Distance(g.Pen, pen) / dt / 700f) : 0f;
            pen = g.Pen;
            rubbed = Mathf.Max(0f, rubbed - dt);
            Loop(scratch, DoodleNoise.Scratch, live && g.Draft != null ? on * 0.55f * quick : 0f, 0.8f + 0.5f * quick, Side(g.Pen), real);
            Loop(rub, DoodleNoise.Rub, live && g.Rubbing ? on * (rubbed > 0f ? 0.6f : 0.25f) : 0f, 1f, Side(g.Pos), real);
            Loop(music, DoodleNoise.Music, Sfx.MusicVolume * (live ? 0.3f : 0.18f) * (Time.timeScale > 0f ? 1f : 0.4f), live && g.Left < 10f ? 1.12f : 1f, 0f, real);

            step += live && g.Falling <= 0f ? g.Speed.magnitude * dt : 0f;
            if (step > 34f) { step = 0f; Shot(DoodleNoise.Step, 0.16f, Side(g.Pos), 0.12f); }
            int s = Mathf.CeilToInt(g.Left);
            if (live && s != second && s <= 5) Shot(DoodleNoise.Tick, 0.5f, 0f, 0f);
            second = s;
        }
    }
}
