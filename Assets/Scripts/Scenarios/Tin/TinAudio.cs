using Tin.Sim;
using UnityEngine;

namespace Tin
{
    /// <summary>What the camcorder hears: a tin can, two kids, a summer evening, and a radio somewhere. Each machine works it out for itself.</summary>
    public sealed class TinAudio
    {
        readonly AudioSource[] once = new AudioSource[14];
        readonly AudioSource evening, tune;
        readonly float[] steps = new float[2];
        int next, told = 99;
        float up;
        bool began, ended;

        public TinAudio(GameObject host)
        {
            AudioSource New(bool loop) { var s = host.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; if (loop) s.volume = 0f; return s; }
            for (int i = 0; i < once.Length; i++) once[i] = New(false);
            evening = New(true); tune = New(true);
            TinSounds.Prepare();
        }

        /// <summary>Everything from the start again.</summary>
        public void Reset(bool arrived) { began = arrived; ended = false; told = 99; steps[0] = steps[1] = 0f; }

        void Say(Noise what, float volume, float pitch = 1f, float side = 0f)
        {
            var clip = TinSounds.Get(what);
            if (clip == null || volume * Sfx.Volume < 0.01f) return;
            var s = once[next];
            next = (next + 1) % once.Length;
            s.Stop();
            s.clip = clip; s.volume = Mathf.Clamp01(volume) * Sfx.Volume; s.pitch = pitch; s.panStereo = side;
            s.Play();
        }

        /// <summary>From somewhere on the street.</summary>
        void At(Noise what, Vector3 at, in Seen seen, float volume, float pitch = 1f)
        {
            var to = at - seen.Eye;
            float far = to.magnitude;
            Say(what, volume / (1f + far * far / 90f), pitch * Random.Range(0.95f, 1.05f), 0.6f * Vector3.Dot(seen.Turn * Vector3.right, to) / Mathf.Max(2f, far));
        }

        public void Hear(Sim.Event e, in Seen seen, bool[] mine)
        {
            float own = e.Who == 0 ? 0.96f : 1.06f;
            switch (e.Kind)
            {
                case Ev.Poke: At(Noise.Poke, e.At, seen, 0.75f, own); break;
                case Ev.Boot: At(Noise.Boot, e.At, seen, 1f, own); break;
                case Ev.Whiff: At(Noise.Whiff, e.At, seen, 0.3f + 0.4f * e.N, own * (1.1f - 0.2f * e.N)); break;
                case Ev.Clank: At(Noise.Clank, e.At, seen, 0.15f + 0.55f * e.N, 1.1f - 0.15f * e.N); break;
                case Ev.Floored: At(Noise.Oof, e.At, seen, 0.95f, own); break;
                case Ev.String: At(Noise.Twang, e.At, seen, 0.8f, own); break;
                case Ev.Bump: Say(Noise.Bump, 0.95f); break;
                case Ev.Thumb: Say(Noise.Thumb, 0.75f, own, e.N * 0.6f); break;
                case Ev.Rewind: Say(Noise.Rewind, 0.8f); break;
                case Ev.Ready: if (e.Who >= 0 && e.Who < 2 && mine[e.Who]) Say(Noise.Beep, 0.22f, 0.75f + 0.08f * e.N, e.Who == 0 ? -0.35f : 0.35f); break;
                case Ev.Sudden: Say(Noise.Sudden, 0.7f); break;
                case Ev.Over: if (!ended) { ended = true; Say(Noise.Off, 0.8f); } break;
            }
        }

        /// <summary>Once every picture. open: it has started.</summary>
        public void Draw(Game g, in Seen seen, bool open, float wild)
        {
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            bool paused = Time.timeScale <= 0f;
            if (open && !began) { began = true; Say(Noise.On, 0.6f); }
            for (int p = 0; p < 2; p++)
            {
                var k = g.P[p];
                float step = Mathf.Floor(k.Stride / 0.92f);
                if (step != steps[p] && k.Up && !paused && open) At(Noise.Step, new Vector3(k.Pos.x, 0f, k.Pos.y), seen, 0.30f, p == 0 ? 0.95f : 1.1f);
                steps[p] = step;
            }
            int second = !open || g.Over ? 99 : Mathf.CeilToInt(g.Left);
            if (second <= 10 && second > 0 && second < told) Say(Noise.Beep, second <= 3 ? 0.7f : 0.4f, second <= 3 ? 1.34f : 1f);
            told = second;

            up = Mathf.MoveTowards(up, paused ? 0f : 1f, dt * 3f);
            Loop(evening, Noise.Evening, up * 0.30f * Sfx.Volume, 1f, dt);
            // The radio is on the tape as well, so it is rewound with it
            float fast = g.Sudden ? 1.12f : g.Left < 15f ? 1.06f : 1f;
            Loop(tune, Noise.Tune, Sfx.MusicVolume * (g.Over ? 0f : open ? paused ? 0.12f : 0.30f : 0.14f), Mathf.Lerp(fast, 2.2f, wild), dt);
            if (paused) foreach (var s in once) if (s.isPlaying) s.volume = Mathf.MoveTowards(s.volume, 0f, dt);
        }

        static void Loop(AudioSource s, Noise what, float volume, float pitch, float dt)
        {
            if (s.clip == null)
            {
                s.clip = TinSounds.Get(what);
                if (s.clip == null) return;
                s.Play();
            }
            s.volume = Mathf.MoveTowards(s.volume, volume, dt * 1.2f);
            s.pitch = pitch;
        }
    }
}
