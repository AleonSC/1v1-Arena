using Foam.Sim;
using UnityEngine;

namespace Foam
{
    /// <summary>
    /// What you hear: a sound for whatever happens, the yard on a summer afternoon, and the commercial's own music. Each machine works
    /// it out for itself from the eyes it shows; with two of them, whoever is nearer to it hears it. In slow motion everything sinks.
    /// </summary>
    public sealed class FoamAudio
    {
        readonly AudioSource[] once = new AudioSource[16];
        readonly AudioSource yard, whine;
        readonly FoamMusic music;
        int next;
        float up, speed = 1f, tense;

        public FoamAudio(GameObject host)
        {
            AudioSource New(bool loop) { var s = host.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; if (loop) s.volume = 0f; return s; }
            for (int i = 0; i < once.Length; i++) once[i] = New(false);
            yard = New(true); whine = New(true);
            music = new FoamMusic(host);
            FoamSounds.Prepare();
        }

        /// <summary>How loud something is where it is heard best, 0 to 1, and on which side: -1 to 1.</summary>
        static float Heard(Vector3 at, FoamCamera[] eyes, float reach, out float side)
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
                side = 0.75f * Vector3.Dot(eye.right, to) / Mathf.Max(2.5f, far);
            }
            return best;
        }

        void Play(Noise what, float volume, float pitch, float side)
        {
            var clip = FoamSounds.Get(what);
            if (clip == null || volume * Sfx.Volume < 0.01f) return;
            var s = once[next];
            next = (next + 1) % once.Length;
            s.Stop();
            s.clip = clip; s.volume = Mathf.Clamp01(volume) * Sfx.Volume; s.pitch = pitch; s.panStereo = side;
            s.Play();
        }

        public void Say(Noise what, Vector3 at, FoamCamera[] eyes, float volume, float pitch, float reach = 9f) => Play(what, volume * Heard(at, eyes, reach, out float side), pitch, side);

        public void Happen(Game g, Sim.Event e, FoamCamera[] eyes)
        {
            void Here(Noise what, float volume, float pitch, float reach) => Say(what, e.At, eyes, volume, pitch, reach);
            // Only for the one it is about, on whichever screen they have
            void Tell(int to, Noise what, float volume, float pitch) { if (GameManager.ViewportFor(to).HasValue) Play(what, volume, pitch, 0f); }
            int who = Mathf.Clamp(e.Who, 0, 1), other = 1 - who;
            float any = Random.Range(0.95f, 1.05f);
            switch (e.Kind)
            {
                case Ev.Shot: Here(Noise.Pop, 0.85f, any * (e.N == 0 ? 0.9f : 1f), 14f); break;
                case Ev.Hit:
                    Here(Noise.Thwack, 0.95f, any, 14f);
                    // A note higher with every hit of a turn
                    Tell(other, Noise.Ding, 0.5f, Mathf.Pow(2f, new[] { 0, 2, 4, 5, 7, 9, 11, 12, 14, 16 }[Mathf.Clamp(g.Got[other, g.Round] - 1, 0, 9)] / 12f));
                    break;
                case Ev.Land: Here(e.At.y > 0.04f ? Noise.Fence : Noise.Grass, 0.55f, any, 8f); break;
                case Ev.Coming: Play(Noise.Slow, 0.7f, 1f, 0f); break;
                case Ev.Close: Here(Noise.Whiz, 0.85f, any, 8f); break;
                case Ev.Click: Tell(who, Noise.Click, 0.6f, 1f); break;
                case Ev.Dodge: Here(e.N == (int)Den.Sim.Dodge.Plant ? Noise.Plant : Noise.Dodge, 0.6f, any, 8f); break;
                case Ev.Duck: Here(Noise.Plant, 0.5f, 0.85f * any, 8f); break;
                case Ev.Toss: Here(Noise.Whirl, 0.7f, 1f, 10f); break;
                case Ev.Catch: Here(Noise.Grab, 0.8f, any, 12f); break;
                case Ev.Load: Here(Noise.Load, 0.65f, Mathf.Pow(2f, (e.N - 1) / 14f), 12f); break;
                case Ev.Go: Play(Noise.Go, 0.7f, 1f, 0f); break;
                case Ev.Slow: Play(Noise.Buzz, 0.55f, 1f, 0f); break;
                case Ev.Done: Play(Noise.Tape, 0.6f, 1f, 0f); break;
                case Ev.Tie: Play(Noise.Go, 0.7f, 0.75f, 0f); break;
                case Ev.Rise: Here(Noise.Boing, 0.7f, any, 12f); break;
                case Ev.Prize:
                    Here(Noise.Prize, 0.8f, 1f, 16f);
                    if (e.N == (int)Prize.Sprinkler) Play(Noise.Splash, 0.8f, 0.7f, 0f);
                    break;
                case Ev.Block: Here(Noise.Clang, 0.9f, any, 14f); break;
                case Ev.Double: Tell(who, Noise.Prize, 0.5f, 1.5f); break;
                case Ev.Won: Play(Noise.Win, 0.85f, 1f, 0f); break;
            }
        }

        /// <summary>All of it unheard while the film before the first turn has its own. The music runs on, to stay in step.</summary>
        public void Silence()
        {
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            yard.volume = whine.volume = 0f;
            music.Silence();
        }

        public void Draw(Game g, FoamView view, bool started, float dt)
        {
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            // How fast time goes, as heard. The joiner's own clock never slows down, so it goes by what it is shown
            speed = Mathf.MoveTowards(speed, real > 0f ? Mathf.Clamp01(dt / Mathf.Max(real, 0.001f)) : 1f, real * 5f);
            for (int i = 0; i < once.Length; i++) if (once[i].isPlaying && Time.timeScale <= 0f) once[i].volume = Mathf.MoveTowards(once[i].volume, 0f, real);
            up = Mathf.MoveTowards(up, Time.timeScale <= 0f ? 0f : 1f, real * 3f);

            // The drums stop while the blaster is on its way over, and the guitar comes in when it gets tight
            int gap = Mathf.Abs(g.Hits[0] - g.Hits[1]);
            bool last = g.Round >= Rules.Turns - 1;
            music.Draw(g.Tied ? 1f : last ? (gap < 8 ? 1f : 0.7f) : g.Round >= 2 ? 0.6f : 0.25f, g.Phase == Phase.Fire, !started || g.Over, speed, real);
            Loop(yard, Noise.Yard, up * Sfx.Volume * 0.30f, Mathf.Lerp(0.7f, 1f, speed), 0f, real);

            // The spring of the blaster sings while it points right at them, for whoever is in front of it
            int dodger = 1 - g.Shooter;
            bool hears = GameManager.ViewportFor(dodger).HasValue && g.Phase == Phase.Fire && g.Drum > 0;
            tense = Mathf.MoveTowards(tense, hears ? g.R[g.Shooter].Bead : 0f, real * 6f);
            Loop(whine, Noise.Whine, up * Sfx.Volume * 0.16f * tense, Mathf.Lerp(0.6f, 1f, speed) * (0.85f + 0.3f * tense), 0f, real);
        }

        static void Loop(AudioSource s, Noise what, float volume, float pitch, float side, float dt)
        {
            if (s.clip == null)
            {
                s.clip = FoamSounds.Get(what);
                if (s.clip == null) return;
                s.Play();
            }
            s.volume = Mathf.MoveTowards(s.volume, volume, dt * 4f);
            s.pitch = pitch; s.panStereo = side;
        }
    }
}
