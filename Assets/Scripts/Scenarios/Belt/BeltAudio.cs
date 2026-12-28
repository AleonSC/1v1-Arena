using Belt.Sim;
using UnityEngine;

namespace Belt
{
    /// <summary>What you hear. Nothing here says whether something was right: that would spoil the end.</summary>
    public sealed class BeltAudio
    {
        readonly AudioSource[] once = new AudioSource[14];
        readonly AudioSource motor, music;
        int next;
        bool told;
        readonly int[] right = new int[2], wrong = new int[2];
        float ticks;

        public BeltAudio(GameObject host)
        {
            AudioSource New(bool loop) { var s = host.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; if (loop) s.volume = 0f; return s; }
            for (int i = 0; i < once.Length; i++) once[i] = New(false);
            motor = New(true); music = New(true);
            BeltSounds.Prepare();
        }

        static bool Here(int p) => GameManager.ViewportFor(p).HasValue;
        /// <summary>With both players at one screen, on their half of it.</summary>
        static float Side(int p) => Here(0) && Here(1) ? (p == 0 ? -0.45f : 0.45f) : 0f;

        void Say(Noise what, float volume, float pitch = 1f, float side = 0f)
        {
            var clip = BeltSounds.Get(what);
            if (clip == null || volume * Sfx.Volume < 0.01f) return;
            var s = once[next];
            next = (next + 1) % once.Length;
            s.Stop();
            s.clip = clip; s.volume = Mathf.Clamp01(volume) * Sfx.Volume; s.pitch = pitch; s.panStereo = side;
            s.Play();
        }

        public void Happen(Sorting g, Sim.Event e)
        {
            int who = Mathf.Clamp(e.Who, 0, 1), other = 1 - who;
            // What the other one does is only heard from afar, if it doesn't happen on this screen
            void At(int p, Noise what, float volume, float pitch = 1f) => Say(what, Here(p) ? volume : volume * 0.12f, pitch * Random.Range(0.95f, 1.06f), Here(p) ? Side(p) : p == 0 ? -0.6f : 0.6f);
            switch (e.Kind)
            {
                case Ev.Grab: At(who, Noise.Grab, 0.5f); break;
                case Ev.Drop: At(who, Noise.Drop, 0.4f); break;
                case Ev.File: At(who, Noise.File, 0.6f); break;
                case Ev.Bin: At(who, Noise.Bin, 0.6f); break;
                case Ev.Turn: At(who, Noise.Turn, 0.5f); break;
                case Ev.Unwrap: At(who, Noise.Paper, 0.6f); break;
                case Ev.Throw: At(who, Noise.Whoosh, 0.55f); break;
                case Ev.Arrive: At(who, Noise.Thud, 0.8f); break;
                case Ev.NotYet: if (Here(who)) At(who, Noise.No, 0.4f); break;
                case Ev.Tool: if (Here(who)) At(who, Noise.Tool, 0.55f); break;
                case Ev.Swap: At(other, Noise.Flaps, 0.8f); At(who, Noise.Zap, 0.3f, 1.3f); break;
                case Ev.Wrap: At(other, Noise.Paper, 0.8f, 0.8f); At(who, Noise.Zap, 0.3f, 1.3f); break;
                case Ev.Reverse: At(other, Noise.Zap, 0.7f, 0.8f); At(who, Noise.Zap, 0.3f, 1.3f); break;
                case Ev.Soon: Say(Noise.Chime, 0.6f); break;
                case Ev.Change: Say(Noise.Flaps, 0.8f); break;
                case Ev.Stop: Say(Noise.Stop, 0.85f); break;
                case Ev.Box: Say(Noise.Lever, 0.7f); right[0] = right[1] = wrong[0] = wrong[1] = 0; break;
                case Ev.Total: Say(Noise.Lever, 0.8f, 0.8f); break;
            }
        }

        public void Draw(Sorting g, bool open, float dt)
        {
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime), up = Time.timeScale <= 0f ? 0f : Sfx.Volume;
            float speed = Here(0) && Here(1) ? 0.5f * (Mathf.Abs(g.S[0].Speed) + Mathf.Abs(g.S[1].Speed)) : Mathf.Abs(g.S[Here(1) ? 1 : 0].Speed);
            Loop(motor, Noise.Motor, up * 0.30f * Mathf.Clamp01(speed * 3f), 0.75f + 0.6f * Mathf.Clamp01(speed), real);
            Loop(music, Noise.Muzak, up * (g.Over ? 0f : open ? 0.34f : 0.22f), 1f, real);
            ticks -= dt;
            if (!g.Over) { told = false; return; }

            int box = g.Box;
            if (box >= 0 && box < Place.Outs)
                for (int p = 0; p < 2; p++)
                {
                    if (!Here(p)) continue;
                    int r = Report.Right(g, p, box), w = Report.Wrong(g, p, box);
                    if (r > right[p] && ticks <= 0f) { ticks = 0.045f; Say(Noise.Tick, 0.4f, Mathf.Pow(2f, Mathf.Min(r, 14) / 14f), Side(p)); }
                    if (w > wrong[p]) Say(Noise.Honk, 0.45f, 1f - 0.05f * Mathf.Min(w, 6), Side(p));
                    right[p] = r; wrong[p] = w;
                }
            if (!told && Report.Told(g))
            {
                told = true;
                bool lost = g.Winner >= 0 && !Here(g.Winner);
                Say(lost || g.Winner < 0 ? Noise.Lose : Noise.Win, 0.75f);
            }
        }

        static void Loop(AudioSource s, Noise what, float volume, float pitch, float dt)
        {
            if (s.clip == null)
            {
                s.clip = BeltSounds.Get(what);
                if (s.clip == null) return;
                s.Play();
            }
            s.volume = Mathf.MoveTowards(s.volume, volume, dt * 0.9f);
            s.pitch = Mathf.MoveTowards(s.pitch, pitch, dt * 3f);
        }
    }
}
