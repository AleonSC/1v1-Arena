using Rc.Sim;
using UnityEngine;

namespace Rc
{
    /// <summary>What you hear, from the side of the picture where it happens: your own car more than your rival's, and the band.</summary>
    public sealed class RcAudio
    {
        readonly AudioSource[] once = new AudioSource[12];
        readonly AudioSource[] motor = new AudioSource[2], skid = new AudioSource[2], gravel = new AudioSource[2], rush = new AudioSource[2];
        readonly RcMusic music;
        /// <summary>The truck's motor is the lowest.</summary>
        static readonly float[] voice = { 1f, 0.72f, 1.22f };
        readonly float[] turns = new float[2];
        float up;
        int next;

        public RcAudio(GameObject host)
        {
            AudioSource New(bool loop) { var s = host.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; if (loop) s.volume = 0f; return s; }
            for (int i = 0; i < once.Length; i++) once[i] = New(false);
            for (int p = 0; p < 2; p++) { motor[p] = New(true); skid[p] = New(true); gravel[p] = New(true); rush[p] = New(true); }
            music = new RcMusic(host);
            RcSounds.Prepare();
        }

        static float Side(float x) => Mathf.Clamp(x / 12f, -0.7f, 0.7f);

        void Say(Snd what, float volume, float pitch = 1f, float x = 0f)
        {
            var clip = RcSounds.Get(what);
            if (clip == null || volume * Sfx.Volume < 0.01f) return;
            var s = once[next];
            next = (next + 1) % once.Length;
            s.Stop();
            s.clip = clip; s.volume = Mathf.Clamp01(volume) * Sfx.Volume; s.pitch = pitch; s.panStereo = Side(x);
            s.Play();
        }

        /// <summary>me: who sits here, or -1.</summary>
        public void Happen(Game g, Sim.Event e, int me)
        {
            bool mine = e.Who == me || me < 0;
            float luck = Random.Range(0.94f, 1.07f), x = e.At.x, near = mine ? 1f : 0.5f, size = voice[(int)g.Cars[e.Who].Model];
            switch (e.Kind)
            {
                case Ev.Look: Say(Snd.Look, 0.6f * near, luck); break;
                case Ev.Ready: Say(Snd.Ready, 0.7f * near, mine ? 1f : 0.89f); break;
                case Ev.Light: Say(e.N == 0 ? Snd.Go : Snd.Light, 0.8f); break;
                case Ev.Battery: Say(Snd.Battery, 0.7f * near, 1f, x); break;
                case Ev.Boost: Say(Snd.Boost, 0.75f * near, Mathf.Lerp(1f, size, 0.5f), x); break;
                case Ev.Jump: Say(Snd.Jump, 0.55f * near, luck, x); break;
                case Ev.Land: Say(Snd.Land, (e.N > 0 ? 0.85f : 0.6f) * near, Mathf.Lerp(1f, size, 0.6f) * luck, x); break;
                case Ev.Bump: Say(e.N >= 2 ? Snd.Crunch : Snd.Bump, 0.5f + 0.15f * e.N, luck, x); break;
                case Ev.Thud: Say(Snd.Thud, 0.75f * near, luck, x); break;
                case Ev.Cat: Say(Snd.Cat, 0.95f, Random.Range(0.96f, 1.12f), x); break;
                case Ev.Kick: Say(Snd.Kick, 0.65f, luck, x); break;
                case Ev.Splash: Say(Snd.Splash, 0.75f * near, luck, x); break;
                case Ev.Lost: Say(Snd.Lost, 0.7f * near, 1f, x); break;
                case Ev.Lap: if (g.Over || e.N >= Rules.Laps) break; if (mine) Say(e.N == Rules.Laps - 1 ? Snd.Last : Snd.Lap, 0.7f); break;
                case Ev.Finish: Say(me < 0 || g.Winner == me ? Snd.Win : Snd.Lose, 0.9f); break;
            }
        }

        public void Draw(Game g, int me, RcView view, bool open, float dt)
        {
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            up = Mathf.MoveTowards(up, Time.timeScale <= 0f ? 0f : 1f, real * 4f);
            if (Time.timeScale <= 0f) foreach (var s in once) if (s.isPlaying) s.volume = Mathf.MoveTowards(s.volume, 0f, real);
            music.Draw(Mathf.Max(g.LapOf(0), g.LapOf(1)) >= Rules.Laps ? 1f : 0f, g.Phase != Phase.Race, real);
            bool runs = open && view.Racing && g.Phase != Phase.Pick;
            for (int p = 0; p < 2; p++)
            {
                var c = g.Cars[p];
                float near = p == me || me < 0 ? 1f : 0.42f, x = view.Where(p).x, speed = c.Vel.magnitude, fast = Mathf.Clamp01(speed / 6f);
                // In the air, and against something, the wheels spin
                float wants = c.Act == Act.Drive ? Mathf.Clamp01(fast * 0.85f + 0.22f * Mathf.Max(c.Held.Gas, c.Held.Brake) + (c.Flies ? 0.2f : 0f) + (c.Fast ? 0.12f : 0f)) : 0.05f;
                turns[p] = Mathf.Lerp(turns[p], wants, 1f - Mathf.Exp(-9f * real));
                bool still = g.Over && speed < 0.3f, down = !c.Flies && c.Act == Act.Drive;
                Loop(motor[p], Snd.Motor, runs && !still ? near * (0.05f + 0.20f * turns[p]) : 0f, voice[(int)c.Model] * (0.5f + 1.25f * turns[p]), x, real);
                Loop(skid[p], Snd.Skid, runs && down && c.Slides ? near * 0.22f * fast : 0f, 0.9f + 0.25f * fast, x, real * 2f);
                bool rough = g.Track.Place == Place.Dirt || !g.OnTrack(c);
                Loop(gravel[p], Snd.Gravel, runs && down && rough ? near * 0.24f * fast : 0f, 0.75f + 0.4f * fast, x, real);
                Loop(rush[p], Snd.Rush, runs && c.Fast ? near * 0.28f : 0f, 1f + 0.2f * fast, x, real * 2f);
            }
        }

        void Loop(AudioSource s, Snd what, float volume, float pitch, float x, float dt)
        {
            if (s.clip == null)
            {
                s.clip = RcSounds.Get(what);
                if (s.clip == null) return;
                s.Play();
            }
            s.volume = Mathf.MoveTowards(s.volume, volume * up * Sfx.Volume, dt * 1.6f);
            s.pitch = pitch; s.panStereo = Side(x);
        }
    }
}
