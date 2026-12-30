using Robed.Sim;
using UnityEngine;

namespace Robed
{
    /// <summary>What you hear: a sound for whatever happens, on the side of the picture where it does, and the music. Each machine works it out for itself. In slow motion everything sinks.</summary>
    public sealed class DressAudio
    {
        readonly AudioSource[] once = new AudioSource[14];
        readonly float[] pitches = new float[14];
        readonly DressMusic music;
        readonly DressView view;
        int next;
        float speed = 1f;

        public DressAudio(DressView view)
        {
            this.view = view;
            var host = view.Camera.gameObject;
            for (int i = 0; i < once.Length; i++) { var s = once[i] = host.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0f; }
            music = new DressMusic(host);
            DressSounds.Prepare();
        }

        void Say(Noise what, float volume, float pitch = 1f, float side = 0f)
        {
            var clip = DressSounds.Get(what);
            if (clip == null || volume * Sfx.Volume < 0.01f) return;
            var s = once[next];
            pitches[next] = pitch;
            next = (next + 1) % once.Length;
            s.Stop();
            s.clip = clip; s.volume = Mathf.Clamp01(volume) * Sfx.Volume; s.pitch = pitch * Mathf.Lerp(0.6f, 1f, speed); s.panStereo = side;
            s.Play();
        }

        /// <summary>Somebody chose: a robe, or to begin.</summary>
        public void Pick(bool ready) => Say(ready ? Noise.Last : Noise.Pick, 0.5f);

        public void Happen(Game g, in Sim.Event e)
        {
            var at = view.Camera.WorldToViewportPoint(e.At);
            float side = at.z > 0f ? Mathf.Clamp(at.x - 0.5f, -0.5f, 0.5f) : 0f;
            bool mine = e.Who == view.Me;
            void Here(Noise what, float volume, float pitch = 1f) => Say(what, volume, pitch * Random.Range(0.94f, 1.06f), side);
            switch (e.Kind)
            {
                case Ev.Intro: Say(Noise.Form, 0.7f); break;
                case Ev.Swing: if (Rules.Of((Move)e.N).Heavy) Here(Noise.Sweep, 0.55f); else Here(Noise.Swish, 0.4f); break;
                case Ev.Hit: Here(e.More == 2 ? Noise.Final : e.More == 1 ? Noise.Blow : Noise.Jab, e.More > 0 ? 1f : 0.75f); break;
                case Ev.Block: Here(Noise.Block, 0.65f, e.More > 0 ? 0.88f : 1.05f); break;
                case Ev.Parry: Here(Noise.Parry, 0.8f); break;
                case Ev.Avoid: Here(Noise.Duck, mine ? 0.5f : 0.35f, (Way)e.N == Way.Hop ? 1.2f : (Way)e.N == Way.Duck ? 0.9f : 1f); break;
                case Ev.Missed: if (e.More == 1) Here(Noise.Last, 0.7f, 1f + 0.04f * Mathf.Min(6, e.N)); break;
                case Ev.Dash: Here(Noise.Dash, 0.45f); break;
                case Ev.Break: case Ev.Crush: Here(Noise.Crash, 0.95f); break;
                case Ev.Edge: Here(Noise.Edge, 0.75f); break;
                case Ev.Fall: Here(Noise.Fall, 0.7f); break;
                case Ev.Rise: Here(Noise.Rise, 0.6f); break;
                case Ev.Wave: Here(Noise.Wave, 1f); break;
                case Ev.Focus: Say(Noise.Focus, 0.6f); break;
                case Ev.Won: Say(Noise.Won, 0.8f); break;
            }
        }

        /// <param name="pace">How fast time goes in the fight.</param>
        public void Update(Game g, bool started, float pace)
        {
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            speed = Mathf.MoveTowards(speed, Mathf.Clamp01(pace), real * 6f);
            for (int i = 0; i < once.Length; i++) if (once[i].isPlaying) once[i].pitch = pitches[i] * Mathf.Lerp(0.6f, 1f, speed);
            float how = 0f;
            foreach (var p in g.P) how = Mathf.Max(how, p.Falls > 0 ? p.Hp < 35f ? 1f : 0.6f : p.Hp < 25f ? 0.4f : 0f);
            music.Draw(g.Left < 20f ? 1f : how, !started || g.Phase != Phase.Fight, speed, real);
        }
    }
}
