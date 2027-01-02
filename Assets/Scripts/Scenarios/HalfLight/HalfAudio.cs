using HalfPipe.Sim;
using UnityEngine;

namespace HalfPipe
{
    /// <summary>What you hear: both engines, the wind, the hum of a wall of light close by, and the bangs. Past the speed of sound your own engine stays behind you.</summary>
    public sealed class HalfAudio
    {
        readonly AudioSource[] once = new AudioSource[8], engine = new AudioSource[2];
        readonly AudioSource wind, hum;
        readonly int who;
        float up, last;
        int next;

        /// <param name="who">Who plays here, or -1 for somebody who only watches.</param>
        public HalfAudio(GameObject host, int who)
        {
            this.who = who;
            AudioSource New(bool loop) { var s = host.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; if (loop) s.volume = 0f; return s; }
            for (int i = 0; i < once.Length; i++) once[i] = New(false);
            for (int p = 0; p < 2; p++) engine[p] = New(true);
            wind = New(true); hum = New(true);
            HalfSounds.Prepare();
        }

        void Say(Snd what, float volume, float pitch = 1f, float side = 0f)
        {
            var clip = HalfSounds.Get(what);
            if (clip == null || volume * Sfx.Volume < 0.01f) return;
            var s = once[next];
            next = (next + 1) % once.Length;
            s.Stop();
            s.clip = clip; s.volume = Mathf.Clamp01(volume) * Sfx.Volume; s.pitch = pitch; s.panStereo = side;
            s.Play();
        }

        public void Happen(Race g, HalfView view, in Moment m)
        {
            bool mine = m.Who == view.Me;
            float far = Mathf.Abs(view.S[0] - view.S[1]), near = mine ? 1f : 0.7f * Mathf.Clamp01(1f - far / 260f), luck = Random.Range(0.95f, 1.06f);
            switch (m.Kind)
            {
                case Ev.Pad: Say(Snd.Pad, 0.6f * near, luck); break;
                case Ev.Smash: Say(Snd.Smash, 0.9f * near, luck); break;
                case Ev.Touch: Say(Snd.Touch, 0.8f * near, luck); break;
                case Ev.Dash: Say(Snd.Dash, 0.7f * near, luck); break;
                case Ev.Knock: Say(Snd.Knock, 0.95f, luck); break;
                case Ev.Boom: Say(Snd.Boom, near, 1f); break;
                case Ev.Top: Say(Snd.Top, 0.7f * near); break;
                case Ev.Pass: if (who >= 0) Say(Snd.Pass, 0.45f, mine ? 1f : 0.75f); break;
                case Ev.Finish: Say(who < 0 || g.Winner == who ? Snd.Win : Snd.Lose, 0.85f); break;
            }
        }

        public void Update(Race g, HalfView view, bool open, float dt)
        {
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            up = Mathf.MoveTowards(up, Time.timeScale <= 0f ? 0f : 1f, real * 4f);
            if (Time.timeScale <= 0f) foreach (var s in once) if (s.isPlaying) s.volume = Mathf.MoveTowards(s.volume, 0f, real);
            int me = view.Me;
            for (int p = 0; p < 2; p++)
            {
                float f = view.V[p] / Rules.Top, apart = view.S[p] - view.S[me], near = p == me ? view.V[p] > Rules.Sound ? 0.35f : 1f : 0.75f * Mathf.Clamp01(1f - Mathf.Abs(apart) / 160f);
                float side = p == me ? 0f : Mathf.Clamp(Track.Wrap(view.A[p] - view.A[me]) / 90f, -0.8f, 0.8f);
                Loop(engine[p], Snd.Engine, open ? near * (0.16f + 0.10f * f) : 0.07f, 0.55f + 1.9f * f, side, real);
            }
            float fast = view.V[me] / Rules.Top;
            Loop(wind, Snd.Wind, open ? 0.42f * fast * fast : 0f, 0.7f + 0.9f * fast, 0f, real);
            Loop(hum, Snd.Hum, open && g.Riders[me].Draft ? 0.30f : 0f, 0.9f + 0.3f * fast, 0f, real * 2f);
            foreach (var gate in Track.Gates) if (gate.S > last && gate.S <= view.S[me] && view.S[me] - last < 60f && open) Say(Snd.Gate, 0.45f, 0.8f + 0.6f * fast);
            last = view.S[me];
        }

        void Loop(AudioSource s, Snd what, float volume, float pitch, float side, float dt)
        {
            if (s.clip == null)
            {
                s.clip = HalfSounds.Get(what);
                if (s.clip == null) return;
                s.Play();
            }
            s.volume = Mathf.MoveTowards(s.volume, volume * up * Sfx.Volume, dt * 1.6f);
            s.pitch = pitch; s.panStereo = side;
        }
    }
}
