using Bull.Sim;
using UnityEngine;

namespace Bull
{
    /// <summary>What you hear: the bull's clockwork, the crowd, what your own hands do, and the piano.</summary>
    public sealed class BullAudio
    {
        readonly AudioSource[] once = new AudioSource[14];
        readonly AudioSource works, steam;
        readonly BullMusic music;
        float up, hay = -1f;
        int next, step, held;

        public BullAudio(GameObject host)
        {
            AudioSource New(bool loop) { var s = host.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; if (loop) s.volume = 0f; return s; }
            for (int i = 0; i < once.Length; i++) once[i] = New(false);
            works = New(true); steam = New(true);
            music = new BullMusic(host);
            BullSounds.Prepare();
        }

        void Say(Snd what, float volume, float pitch = 1f, float pan = 0f)
        {
            var clip = BullSounds.Get(what);
            if (clip == null || volume * Sfx.Volume < 0.01f) return;
            var s = once[next];
            next = (next + 1) % once.Length;
            s.Stop();
            s.clip = clip; s.volume = Mathf.Clamp01(volume) * Sfx.Volume; s.pitch = pitch; s.panStereo = pan;
            s.Play();
        }

        /// <summary>me: who sits here, or -1.</summary>
        public void Happen(Match g, Sim.Event e, int me)
        {
            float near = e.Who == me || me < 0 ? 1f : 0.6f, luck = Random.Range(0.97f, 1.04f);
            switch (e.Kind)
            {
                case Ev.Mount: Say(Snd.Wind, 0.55f); break;
                case Ev.Go: Say(Snd.Go, 0.6f); Say(Snd.Cheer, 0.3f); break;
                case Ev.Call: Say((Kind)(e.N & 7) == Kind.Dont ? Snd.Dont : Snd.Call, 0.65f * near, (e.N & 8) != 0 ? 1.15f : 1f); break;
                case Ev.Good: Say(Snd.Good, 0.6f * near, 1f + 0.06f * g.Pace); break;
                case Ev.Perfect: Say(Snd.Perfect, 0.7f * near, 1f + 0.06f * g.Pace); Say(Snd.Cheer, 0.18f, luck); break;
                case Ev.Miss: Say(Snd.Miss, 0.85f * near, luck); Say(Snd.Gasp, 0.5f, luck); break;
                case Ev.Slip: Say(Snd.Slip, 0.6f * near); break;
                case Ev.Pace: Say(Snd.Pace, 0.6f); Say(e.N == 3 ? Snd.Fury : Snd.Cheer, e.N == 3 ? 0.85f : 0.35f); break;
                case Ev.Lead: Say(Snd.Lead, 0.6f); Say(Snd.Cheer, 0.4f); break;
                case Ev.Thrown: Say(Snd.Thrown, 0.7f); Say(Snd.Gasp, 0.7f); hay = 0.95f; break;
                case Ev.Tamed: Say(Snd.Tamed, 0.85f); Say(Snd.Cheer, 0.7f); break;
                case Ev.Home: Say(Snd.Home, 0.8f); Say(Snd.Cheer, 0.6f, 0.97f); break;
            }
        }

        public void Draw(Match g, int me, BullView view, bool started, float dt)
        {
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            up = Mathf.MoveTowards(up, Time.timeScale <= 0f ? 0f : 1f, real * 3f);
            if (Time.timeScale <= 0f) foreach (var s in once) if (s.isPlaying) s.volume = Mathf.MoveTowards(s.volume, 0f, real);
            bool rides = g.Phase == Phase.Ride;
            music.Draw(rides ? 0.25f * (1 + g.Pace) : 0.05f, !started || g.Over && g.PhaseT < 3.2f, real);
            Loop(works, Snd.Works, rides ? 0.22f + 0.05f * g.Pace : g.Over ? 0.12f : 0f, 1f + 0.16f * g.Pace, real);
            Loop(steam, Snd.Steam, rides && g.Pace == 3 ? 0.30f : 0f, 1f, real);
            if (hay >= 0f && (hay -= dt) < 0f) { Say(Snd.Hay, 0.95f, 1f, 0.45f); Say(Snd.Cheer, 0.55f, 1.05f); }
            if (!started || dt <= 0f) return;
            if (view.Beast.Lands && (rides || g.Phase == Phase.Down)) Say(Snd.Clank, rides ? 0.22f + 0.10f * g.Pace : 0.3f, Random.Range(0.92f, 1.06f));

            // What the rider's hands do
            int now = rides ? g.Held.Held : 0, pressed = now & ~held;
            held = now;
            float near = g.Rider == me || me < 0 ? 0.4f : 0.2f;
            if (pressed != 0 && g.Call.On) Say(Snd.Press, near, g.Call.Kind == Kind.Mash ? 0.9f + 0.5f * g.Call.Done : 1f);
            int arrows = g.Call.On && g.Call.Kind == Kind.Row ? g.Call.Step : 0;
            if (arrows > step) Say(Snd.Arrow, near * 1.4f, Mathf.Pow(1.122f, arrows - 1));
            step = arrows;
        }

        void Loop(AudioSource s, Snd what, float volume, float pitch, float dt)
        {
            if (s.clip == null)
            {
                s.clip = BullSounds.Get(what);
                if (s.clip == null) return;
                s.Play();
            }
            s.volume = Mathf.MoveTowards(s.volume, volume * up * Sfx.Volume, dt * 1.5f);
            s.pitch = Mathf.MoveTowards(s.pitch, pitch, dt);
        }
    }
}
