using Splash.Sim;
using UnityEngine;

namespace Splash
{
    /// <summary>What you hear: a sound for whatever happens, on the side of the page where it does, and the music. Each machine works it out for itself. In slow motion everything sinks.</summary>
    public sealed class SplashAudio
    {
        readonly AudioSource[] once = new AudioSource[14];
        readonly float[] pitches = new float[14];
        readonly SplashMusic music;
        int next;
        float speed = 1f;

        public SplashAudio(GameObject host)
        {
            for (int i = 0; i < once.Length; i++) { var s = once[i] = host.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0f; }
            music = new SplashMusic(host);
            SplashSounds.Prepare();
        }

        void Say(Noise what, float volume, float pitch, float side)
        {
            var clip = SplashSounds.Get(what);
            if (clip == null || volume * Sfx.Volume < 0.01f) return;
            var s = once[next];
            pitches[next] = pitch;
            next = (next + 1) % once.Length;
            s.Stop();
            s.clip = clip; s.volume = Mathf.Clamp01(volume) * Sfx.Volume; s.pitch = pitch * Mathf.Lerp(0.5f, 1f, speed); s.panStereo = side * 0.6f;
            s.Play();
        }

        public void Happen(Game g, in Sim.Event e, Page page)
        {
            float side = page.Side(e.At.x), own = e.Who == 1 ? 0.88f : 1f; // Gozu is the heavier of the two
            var move = (Move)e.N;
            void Here(Noise what, float volume, float pitch) => Say(what, volume, pitch * Random.Range(0.96f, 1.04f), side);
            switch (e.Kind)
            {
                case Ev.Swing: if (move == Move.Hail && e.More < Rules.HailMost) Here(Noise.Swish, 0.45f, own * (1f + 0.03f * e.More)); else Here(Noise.Sweep, 0.75f, own * (move == Move.Riser ? 1.15f : move == Move.Drop ? 1.1f : 1f)); break;
                case Ev.Hit:
                    if (move == Move.Hail && e.More < Rules.HailMost) Here(Noise.Jab, 0.65f, 1f + 0.035f * e.More);
                    else if (move == Move.Splash) Say(Noise.Huge, 1f, 1f, 0f);
                    else if (move == Move.Vanish) Here(Noise.Slam, 1f, 1f);
                    else Here(Noise.Blow, 0.95f, move == Move.Riser ? 1.1f : move == Move.Drop ? 1.18f : 1f);
                    break;
                case Ev.Block: Here(Noise.Block, move == Move.Hail ? 0.55f : 0.8f, move == Move.Hail ? 1.2f : 0.95f); break;
                case Ev.Sharp: Here(Noise.Sharp, 0.95f, 1f); break;
                case Ev.Break: Here(Noise.Crash, 1f, 1f); break;
                case Ev.Dash: Here(Noise.Dash, 0.6f, own); break;
                case Ev.Jump: Here(Noise.Jump, 0.45f, own); break;
                case Ev.Recover: Here(Noise.Jump, 0.7f, own * 1.25f); Here(Noise.Swish, 0.6f, own * 0.9f); break;
                case Ev.Land: Here(Noise.Step, 0.5f, own); break;
                case Ev.Fall: Here(Noise.Fall, 0.85f, own); break;
                case Ev.Gone: Here(Noise.Gone, 0.75f, own); break;
                case Ev.Back: Here(Noise.There, 0.7f, own); break;
                case Ev.Cut: Say(Noise.Panels, 1f, 1f, 0f); break;
                case Ev.Beam: Here(Noise.Beam, 0.9f, own); break;
                case Ev.Short: if (e.Who == page.Me) Say(Noise.Short, 0.5f, 1f, 0f); break;
                case Ev.Won: Say(Noise.Out, 1f, 1f, 0f); break;
            }
        }

        public void Draw(Game g, bool started, float dt)
        {
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            // How fast time goes, as heard. The joiner's own clock never slows down, so it goes by what it is shown
            speed = Mathf.MoveTowards(speed, real > 0f ? Mathf.Clamp01(dt / Mathf.Max(real, 0.001f)) : 1f, real * 6f);
            for (int i = 0; i < once.Length; i++) if (once[i].isPlaying) once[i].pitch = pitches[i] * Mathf.Lerp(0.5f, 1f, speed);
            float least = Mathf.Min(g.P[0].Hp, g.P[1].Hp) / Rules.Health;
            music.Draw(least < 0.25f || g.Left < 900 ? 1f : least < 0.5f ? 0.55f : 0f, !started || g.Over, g.Cut > 0, speed, real);
        }
    }
}
