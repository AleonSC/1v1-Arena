using Neon.Sim;
using UnityEngine;

namespace Neon
{
    /// <summary>
    /// What you hear: a sound for whatever happens, the crowd, the balls that burn, and the music. Each machine works it out for
    /// itself from the eyes it shows; with two of them, whoever is nearer to it hears it. In slow motion everything sinks.
    /// </summary>
    public sealed class NeonAudio
    {
        readonly AudioSource[] once = new AudioSource[14], burn = new AudioSource[Rules.MostBalls];
        readonly AudioSource crowd;
        readonly NeonMusic music;
        int next;
        float cheer, up, speed = 1f;
        bool came;

        public NeonAudio(GameObject host)
        {
            AudioSource New(bool loop) { var s = host.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; if (loop) s.volume = 0f; return s; }
            for (int i = 0; i < once.Length; i++) once[i] = New(false);
            for (int i = 0; i < burn.Length; i++) burn[i] = New(true);
            crowd = New(true);
            music = new NeonMusic(host);
            NeonSounds.Prepare();
        }

        /// <summary>How loud something is where it is heard best, 0 to 1, and on which side: -1 to 1.</summary>
        static float Heard(Vector3 at, NeonCamera[] eyes, float reach, out float side)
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
                side = part.Value.width < 0.9f ? (part.Value.x > 0f ? 0.45f : -0.45f) : 0.75f * Vector3.Dot(eye.right, to) / Mathf.Max(4f, far);
            }
            return best;
        }

        void Say(Noise what, float volume, float pitch, float side)
        {
            var clip = NeonSounds.Get(what);
            if (clip == null || volume * Sfx.Volume < 0.01f) return;
            var s = once[next];
            next = (next + 1) % once.Length;
            s.Stop();
            s.clip = clip; s.volume = Mathf.Clamp01(volume) * Sfx.Volume; s.pitch = pitch; s.panStereo = side;
            s.Play();
        }

        public void Happen(Game g, Sim.Event e, NeonCamera[] eyes)
        {
            void Here(Noise what, float volume, float pitch, float reach) => Say(what, volume * Heard(e.At, eyes, reach, out float side), pitch, side);
            // Only for the one it is about, on whichever screen they have
            void Tell(int to, Noise what, float volume, float pitch) { if (GameManager.ViewportFor(to).HasValue) Say(what, volume, pitch, 0f); }
            int who = Mathf.Clamp(e.Who, 0, 1), other = 1 - who, ball = Mathf.Clamp(e.N, 0, Rules.MostBalls - 1);
            float own = who == 0 ? 1f : 1.06f;
            switch (e.Kind)
            {
                case Ev.Throw: float hard = Mathf.InverseLerp(Rules.Slow, Rules.Fast, e.Way.magnitude); Here(Noise.Throw, 0.55f + 0.35f * hard, (1.18f - 0.22f * hard) * own, 14f); break;
                case Ev.Bounce:
                    // A step up with every wall
                    int step = Mathf.Min(g.Balls[ball].Hits, 7);
                    Here(step % 3 == 1 ? Noise.Glass1 : step % 3 == 2 ? Noise.Glass2 : Noise.Glass3, 0.75f, Mathf.Pow(1.0595f, new[] { 0, 0, 0, 0, 3, 3, 3, 5 }[step]) * own, 9f);
                    break;
                case Ev.Fizz: Here(Noise.Fizz, 0.5f, 1f, 9f); break;
                case Ev.Pick: Here(Noise.Pick, 0.4f, own, 8f); break;
                case Ev.Back: Here(Noise.Pick, 0.6f, 1.33f * own, 10f); break;
                case Ev.Catch: Here(Noise.Catch, 0.95f, own, 22f); Tell(other, Noise.Lost, 0.5f, 1f); cheer = 1f; break;
                case Ev.Bat: Here(Noise.Bat, 0.95f, own, 18f); cheer = Mathf.Max(cheer, 0.6f); break;
                case Ev.Hit: Here(Noise.Hit, 0.95f, 1f, 20f); cheer = 1f; break;
                case Ev.Out: Say(Noise.Out, 1f, 1f, 0f); cheer = 1f; break;
                case Ev.Dodge: Here(Noise.Dodge, 0.65f, e.N == (int)Act.Dive ? 1f : e.N == (int)Act.Slide ? 0.85f : 1.15f, 8f); break;
                case Ev.Plant: Here(Noise.Plant, 0.5f, own, 7f); break;
                case Ev.Coming: Say(Noise.Slow, 0.75f, 1f, 0f); break;
                case Ev.Close: Here(Noise.Close, 0.9f, 1f, 9f); cheer = Mathf.Max(cheer, 0.45f); break;
                case Ev.Empty: Tell(who, Noise.Plant, 0.35f, 1.6f); break;
                case Ev.Lost: Here(Noise.Lost, 0.45f, 1.2f, 14f); break;
                case Ev.Drop: Here(Noise.Drop, 0.45f, 1f, 14f); break;
                case Ev.Rush: Say(Noise.Rush, 0.8f, 1f, 0f); cheer = 1f; break;
                case Ev.Sudden: Say(Noise.Rush, 0.85f, 0.84f, 0f); cheer = 1f; break;
                case Ev.Won: cheer = 1f; break;
            }
            if (e.Kind == Ev.Hit || e.Kind == Ev.Catch || e.Kind == Ev.Won) Say(Noise.Roar, e.Kind == Ev.Won ? 0.8f : 0.42f, Random.Range(0.92f, 1.08f), 0f);
        }

        public void Draw(Game g, NeonView view, bool started, float dt)
        {
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            if (!came && NeonSounds.Get(Noise.Come) != null) { came = true; if (!started) Say(Noise.Come, 0.6f, 1f, 0f); }
            // How fast time goes, as heard. The joiner's own clock never slows down, so it goes by what it is shown
            speed = Mathf.MoveTowards(speed, real > 0f ? Mathf.Clamp01(dt / Mathf.Max(real, 0.001f)) : 1f, real * 5f);
            int least = Mathf.Min(g.R[0].Lights, g.R[1].Lights);
            music.Draw(g.Rushed || least == 1 ? 1f : least == 2 ? 0.8f : least == 3 ? 0.45f : 0.1f, !started || g.Over, speed, real);
            for (int i = 0; i < once.Length; i++) if (once[i].isPlaying && Time.timeScale <= 0f) once[i].volume = Mathf.MoveTowards(once[i].volume, 0f, real);

            up = Mathf.MoveTowards(up, Time.timeScale <= 0f ? 0f : 1f, real * 3f);
            cheer = Mathf.MoveTowards(cheer, g.Rushed && !g.Over ? 0.3f : 0f, real * 0.4f);
            Loop(crowd, Noise.Crowd, up * Sfx.Volume * (0.10f + 0.24f * cheer), Mathf.Lerp(0.7f, 1f, speed), 0f, real);
            for (int k = 0; k < burn.Length; k++)
            {
                bool lit = g.Balls[k].State == Is.Live;
                var at = view.BallAt(k);
                float loud = Heard(at, view.Eyes, 3.6f, out float side), whose = g.Balls[k].Who == 1 ? 1.12f : 1f;
                Loop(burn[k], Noise.Burn, lit ? up * Sfx.Volume * loud * 0.55f : 0f, whose * Mathf.Lerp(0.55f, 1f, speed) * (0.8f + 0.5f * Mathf.InverseLerp(14f, 33f, g.Balls[k].Vel.magnitude)), side, real);
            }
        }

        static void Loop(AudioSource s, Noise what, float volume, float pitch, float side, float dt)
        {
            if (s.clip == null)
            {
                s.clip = NeonSounds.Get(what);
                if (s.clip == null) return;
                s.Play();
            }
            s.volume = Mathf.MoveTowards(s.volume, volume, dt * 4f);
            s.pitch = pitch; s.panStereo = side;
        }
    }
}
