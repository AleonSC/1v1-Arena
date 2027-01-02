using Robbers.Sim;
using UnityEngine;

namespace Robbers
{
    /// <summary>What you hear, from the side of the picture where it happens: more of what you see than of what goes on behind walls. And the band, which knows when somebody is after you.</summary>
    public sealed class RobbersAudio
    {
        readonly AudioSource[] once = new AudioSource[16];
        readonly AudioSource night, bell, dial;
        readonly RobbersMusic music;
        readonly float[] step = new float[2 + Rules.Guards], ring = new float[House.Rooms];
        float snore = 1f, up, second;
        int next;

        public RobbersAudio(GameObject host)
        {
            AudioSource New(bool loop) { var s = host.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; if (loop) s.volume = 0f; return s; }
            for (int i = 0; i < once.Length; i++) once[i] = New(false);
            night = New(true); bell = New(true); dial = New(true);
            music = new RobbersMusic(host);
            RobbersSounds.Prepare();
        }

        static float Side(float x) => Mathf.Clamp(x / 16f, -0.8f, 0.8f);

        void Say(Snd what, float volume, float pitch = 1f, float x = 0f)
        {
            var clip = RobbersSounds.Get(what);
            if (clip == null || volume * Sfx.Volume < 0.01f) return;
            var s = once[next];
            next = (next + 1) % once.Length;
            s.Stop();
            s.clip = clip; s.volume = Mathf.Clamp01(volume) * Sfx.Volume; s.pitch = pitch; s.panStereo = Side(x);
            s.Play();
        }

        /// <summary>me: who sits here, or -1.</summary>
        public void Happen(Game g, Sim.Event e, int me, RobbersView view)
        {
            bool mine = e.Who == me || me < 0;
            float near = view.Sees(g, e.At) ? 1f : 0.5f, luck = Random.Range(0.95f, 1.06f), x = e.At.x;
            switch (e.Kind)
            {
                case Ev.Take: if (mine || view.Shown(e.Who)) Say(Snd.Take, mine ? 0.75f : 0.4f, (e.N == House.Prize ? 1.2f : 1f) * luck, x); break;
                case Ev.Bank: Say(Snd.Bank, mine ? 0.85f : 0.4f, mine ? 1f : 0.89f, x); break;
                case Ev.Drop: Say(Snd.Drop, 0.6f * near, luck, x); break;
                case Ev.Full: if (e.Who == me) Say(Snd.Full, 0.5f); break;
                case Ev.Throw: Say(Snd.Toss, mine ? 0.6f : 0.4f * near, luck, x); break;
                case Ev.Crash: Say(Snd.Crash, 0.85f * near, luck, x); break;
                case Ev.Shove: Say(Snd.Shove, 0.9f, luck, x); break;
                case Ev.Miss: if (view.Shown(e.Who)) Say(Snd.Whiff, 0.5f, luck, x); break;
                case Ev.Clang: Say(Snd.Clang, 1f, 1f, x); break;
                case Ev.Pocket: if (mine) Say(Snd.Pinch, 0.7f, 1f, x); break;
                case Ev.Click: Say(Snd.Click, 0.7f * near, 1f, x); break;
                case Ev.Open: Say(Snd.Open, 0.95f, 1f, x); break;
                case Ev.Alarm: Say(Snd.Whistle, 0.6f, 0.94f, x); break;
                case Ev.Chime: Say(Snd.Chime, 0.8f, 1f, x); break;
                case Ev.Phone: Say(Snd.Pick, mine ? 0.6f : 0.35f, 1f, x); break;
                case Ev.Light: Say(Snd.Switch, 0.7f * near, 1f, x); break;
                case Ev.Dark: Say(Snd.Switch, 0.45f * near, 0.8f, x); break;
                case Ev.Tip: Say(Snd.Whistle, 0.8f, 1f, x); break;
                case Ev.No: if (e.Who == me) Say(Snd.No, 0.5f); break;
                case Ev.Hm: Say(Snd.Hm, 0.7f * near, Voice(e.N), x); break;
                case Ev.Spot: Say(Snd.Hey, (mine ? 0.95f : 0.55f) * near, Voice(e.N), x); break;
                case Ev.Lost: Say(Snd.Sigh, 0.55f * near, Voice(e.N), x); break;
                case Ev.Caught: Say(Snd.Caught, mine ? 0.95f : 0.65f, 1f, x); break;
                case Ev.Land: Say(Snd.Thud, mine ? 0.8f : 0.4f, 1f, x); break;
                case Ev.Wake: Say(Snd.Yawn, 0.7f * near, 1f, x); break;
                case Ev.Hurry: Say(Snd.Horn, 0.75f, 1f); break;
                case Ev.Home: Say(Snd.Home, 0.95f); break;
            }
        }
        /// <summary>Each guard has a voice of his own.</summary>
        static float Voice(int guard) => 0.9f + 0.09f * Mathf.Clamp(guard, 0, 3);

        public void Draw(Game g, int me, RobbersView view, bool started, float dt)
        {
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            up = Mathf.MoveTowards(up, Time.timeScale <= 0f ? 0f : 1f, real * 3f);
            if (Time.timeScale <= 0f) foreach (var s in once) if (s.isPlaying) s.volume = Mathf.MoveTowards(s.volume, 0f, real);

            // Somebody after you, or about to be
            float how = 0f;
            foreach (var x in g.G)
            {
                if (x.Mode == Mode.Chase && (me < 0 || x.After == me)) how = 1f;
                else how = Mathf.Max(how, me < 0 ? 0.5f * Mathf.Max(x.Sure[0], x.Sure[1]) : 0.7f * x.Sure[me]);
            }
            if (g.Bell > 0f) how = Mathf.Max(how, 0.8f);
            if (g.Left < Rules.HurryLeft) how = Mathf.Max(how, 0.6f);
            music.Draw(how, !started || g.Over, real);

            Loop(night, Snd.Night, 0.22f, 1f, 0f, real);
            Loop(bell, Snd.Bell, g.Bell > 0f && !g.Over ? 0.24f * Mathf.Clamp01(g.Bell) : 0f, 1f, 0f, real);
            bool cracks = false;
            for (int p = 0; p < 2; p++) if (g.P[p].On == Thief.Dial && (me < 0 || p == me || view.Shown(p))) cracks = true;
            Loop(dial, Snd.Dial, cracks && !g.Open ? 0.5f : 0f, 0.9f + 0.35f * g.Crack, 0f, real);
            if (!started || dt <= 0f || g.Over) return;

            for (int i = 0; i < step.Length; i++)
            {
                bool thief = i < 2, shown = view.Shown(i);
                float speed = thief ? g.P[i].Act == Act.Free ? g.P[i].Vel.magnitude : 0f : g.G[i - 2].Speed;
                if (speed < 0.4f) { step[i] = 0.4f; continue; }
                if ((step[i] += dt * speed) < (thief && g.P[i].Running ? 1.25f : 0.95f)) continue;
                step[i] = 0f;
                float x = view.Where(i).x, luck = Random.Range(0.93f, 1.08f);
                if (!thief) Say(Snd.Boot, shown ? 0.30f : 0.20f, luck * Voice(i - 2), x);
                else if (g.P[i].Running) Say(Snd.Run, i == me || shown ? 0.42f : 0.26f, luck, x);
                else if (i == me) Say(Snd.Tiptoe, 0.16f, luck, x);
            }
            for (int r = 0; r < House.Rooms; r++)
            {
                ring[r] = g.Rings[r] > 0f ? ring[r] - dt : 0f;
                if (g.Rings[r] > 0f && ring[r] <= 0f) { ring[r] = 1.35f; Say(Snd.Telephone, view.Sees(g, House.Phones[r]) ? 0.6f : 0.42f, 0.94f + 0.02f * r, House.Phones[r].x); }
            }
            foreach (var x in g.G) if (x.Mode == Mode.Sleep && (snore -= dt) <= 0f) { snore = 3.4f; Say(Snd.Snore, view.Sees(g, x.Pos) ? 0.35f : 0.12f, 1f, x.Pos.x); }
            if (g.Left < 10f && (second -= dt) <= 0f) { second = 1f; Say(Snd.Tick, 0.6f, Mathf.CeilToInt(g.Left) % 2 == 0 ? 1f : 0.88f); }
        }

        void Loop(AudioSource s, Snd what, float volume, float pitch, float x, float dt)
        {
            if (s.clip == null)
            {
                s.clip = RobbersSounds.Get(what);
                if (s.clip == null) return;
                s.Play();
            }
            s.volume = Mathf.MoveTowards(s.volume, volume * up * Sfx.Volume, dt * 2.5f);
            s.pitch = pitch; s.panStereo = Side(x);
        }
    }
}
