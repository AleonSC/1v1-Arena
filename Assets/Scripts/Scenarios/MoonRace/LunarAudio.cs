using Lunar.Sim;
using UnityEngine;

namespace Lunar
{
    /// <summary>What you hear, from the side of the picture where it happens: your own lander and hands more than your rival's, and the music.</summary>
    public sealed class LunarAudio
    {
        readonly AudioSource[] once = new AudioSource[14], engine = new AudioSource[2];
        readonly LunarMusic music;
        readonly float[] dig = new float[2], rip = new float[2];
        readonly bool[] climbed = new bool[2];
        float up, second, card = 9f;
        int next;

        public LunarAudio(GameObject host)
        {
            AudioSource New(bool loop) { var s = host.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; if (loop) s.volume = 0f; return s; }
            for (int i = 0; i < once.Length; i++) once[i] = New(false);
            for (int p = 0; p < 2; p++) engine[p] = New(true);
            music = new LunarMusic(host);
            LunarSounds.Prepare();
        }

        static float Side(LunarView view, Vector3 at)
        {
            var s = view.Eye.World.transform.InverseTransformPoint(at);
            return Mathf.Clamp(s.x / (8f + Mathf.Abs(s.z)), -0.8f, 0.8f);
        }

        void Say(Snd what, float volume, float pitch = 1f, float side = 0f)
        {
            var clip = LunarSounds.Get(what);
            if (clip == null || volume * Sfx.Volume < 0.01f) return;
            var s = once[next];
            next = (next + 1) % once.Length;
            s.Stop();
            s.clip = clip; s.volume = Mathf.Clamp01(volume) * Sfx.Volume; s.pitch = pitch; s.panStereo = side;
            s.Play();
        }

        /// <summary>How loud something out there is: from the other end of the sheet it's hardly to be heard.</summary>
        static float Near(LunarView view, Vector3 at) => Mathf.Clamp(1.25f - (at - view.Where(view.Star)).magnitude / 34f, 0.18f, 1f);

        /// <summary>me: who sits here, or -1.</summary>
        public void Happen(Game g, Sim.Event e, int me, LunarView view)
        {
            bool mine = e.Who == me || me < 0;
            float luck = Random.Range(0.94f, 1.07f), x = Side(view, e.At), near = mine ? 1f : Near(view, e.At);
            switch (e.Kind)
            {
                case Ev.Down: Say(Snd.Land, Mathf.Lerp(0.95f, 0.5f, e.N / 100f) * near, luck, x); if (e.Who == me) card = -0.35f; break;
                case Ev.Crash: Say(Snd.Crunch, 0.95f * near, luck, x); Say(Snd.Land, 0.8f * near, 0.8f, x); if (e.Who == me) card = -0.35f; break;
                case Ev.Foot: Say(Snd.Thud, 0.4f * near, luck, x); break;
                case Ev.Hop: Say(Snd.Hop, 0.45f * near, luck, x); break;
                case Ev.Thud: Say(Snd.Thud, 0.45f * near, luck, x); break;
                case Ev.Dug: Say(Snd.Dug, 0.75f * near, Mathf.Lerp(1.2f, 0.8f, Luna.Stuffs[(int)g.Samples[e.N].Kind].Kilos / 9f), x); break;
                case Ev.Dropped: Say(Snd.Drop, 0.55f * near, luck, x); break;
                case Ev.Stowed: Say(Snd.Dug, 0.8f * near, 0.72f, x); Say(Snd.Thud, 0.5f * near, 1.1f, x); break;
                case Ev.Fuel: Say(Snd.Fuel, 0.85f * near, luck, x); break;
                case Ev.Full: if (e.Who == me) Say(Snd.Full, 0.6f); break;
                case Ev.No: if (e.Who == me) Say(Snd.No, 0.5f); break;
                case Ev.Flag: Say(Snd.Flag, mine ? 0.85f : 0.5f, mine ? 1f : 0.84f, x); break;
                case Ev.Bump: Say(Snd.Bump, 0.9f * near, luck, x); break;
                case Ev.Lift: Say(Snd.Lift, 0.85f * near, 1f, x); break;
                case Ev.Fell: Say(Snd.Crunch, 0.85f * near, luck, x); break;
                case Ev.Dry: Say(Snd.Dry, 0.7f * near, 1f, x); break;
                case Ev.Home: Say(Snd.Home, mine ? 0.9f : 0.55f, mine ? 1f : 0.84f); break;
                case Ev.Hurry: Say(Snd.Hurry, 0.65f); break;
                case Ev.End: Say(Snd.End, 0.85f); break;
            }
        }

        public void Draw(Game g, int me, LunarView view, bool started, float dt)
        {
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            up = Mathf.MoveTowards(up, Time.timeScale <= 0f ? 0f : 1f, real * 3f);
            if (Time.timeScale <= 0f) foreach (var s in once) if (s.isPlaying) s.volume = Mathf.MoveTowards(s.volume, 0f, real);
            music.Draw(g.Left < Rules.HurryLeft || g.P[0].Stage == Stage.Home || g.P[1].Stage == Stage.Home ? 1f : g.Left < 90f ? 0.45f : 0f, !started || g.Over, real);
            for (int p = 0; p < 2; p++)
            {
                var u = g.P[p];
                float near = p == me || me < 0 && p == view.Star ? 1f : 0.6f * Near(view, view.Where(p));
                Loop(engine[p], Snd.Engine, g.Over ? 0f : view.Fire(p) * 0.55f * near, 0.82f + 0.24f * view.Fire(p), Side(view, view.Where(p)), real * 3f);
                if (!started || dt <= 0f || g.Over) continue;
                float side = Side(view, view.Where(p));
                if (view.Stepped(p)) Say(Snd.Step, 0.26f * near, Random.Range(0.9f, 1.1f), side);
                if (u.Stage == Stage.Dig || u.Stage == Stage.Plant) { if ((dig[p] -= dt) <= 0f) { dig[p] = 0.52f; if (u.Stage == Stage.Dig) Say(Snd.Dig, 0.45f * near, Random.Range(0.92f, 1.08f), side); } } else dig[p] = 0f;
                if (u.Stage == Stage.Tape && u.T > 0.9f && u.T < Rules.TapeUp - 0.8f) { if ((rip[p] -= dt) <= 0f) { rip[p] = Random.Range(0.75f, 1.05f); Say(Snd.Tape, 0.6f * near, Random.Range(0.9f, 1.15f), side); } } else rip[p] = 0f;
                bool climbs = u.Stage == Stage.Out || u.Stage == Stage.In;
                if (climbs && !climbed[p]) Say(Snd.Climb, 0.5f * near, u.Stage == Stage.In ? 1.1f : 0.9f, side);
                climbed[p] = climbs;
            }
            if (!started || dt <= 0f || g.Over) return;
            // The three lines of the card
            for (int k = 0; card < 1f && k < 3; k++) if (card < k * 0.35f && card + dt >= k * 0.35f) Say(Snd.Point, 0.45f, 1f + 0.12f * k);
            card += dt;
            if (g.Left < 10f && (second -= dt) <= 0f) { second = 1f; Say(Snd.Tick, 0.55f, Mathf.CeilToInt(g.Left) % 2 == 0 ? 1f : 0.88f); }
        }

        void Loop(AudioSource s, Snd what, float volume, float pitch, float side, float dt)
        {
            if (s.clip == null)
            {
                s.clip = LunarSounds.Get(what);
                if (s.clip == null) return;
                s.Play();
            }
            s.volume = Mathf.MoveTowards(s.volume, volume * up * Sfx.Volume, dt * 2.5f);
            s.pitch = pitch; s.panStereo = side;
        }
    }
}
