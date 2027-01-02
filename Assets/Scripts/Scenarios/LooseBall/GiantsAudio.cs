using Giants.Sim;
using UnityEngine;

namespace Giants
{
    /// <summary>What you hear, from the side of the picture where it happens: men, leather, rain, and a stand that likes a good kick.</summary>
    public sealed class GiantsAudio
    {
        readonly AudioSource[] once = new AudioSource[16];
        readonly AudioSource crowd, rain;
        readonly GiantsMusic music;
        float up, cool, step;
        int next, second;

        public GiantsAudio(GameObject host)
        {
            AudioSource New(bool loop) { var s = host.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; if (loop) s.volume = 0f; return s; }
            for (int i = 0; i < once.Length; i++) once[i] = New(false);
            crowd = New(true); rain = New(true);
            music = new GiantsMusic(host);
            GiantsSounds.Prepare();
        }

        static float Side(GiantsView view, Vector2 at)
        {
            var s = view.Eye.World.transform.InverseTransformPoint(new Vector3(at.x, 2f, at.y));
            return Mathf.Clamp(s.x / (12f + Mathf.Abs(s.z)), -0.8f, 0.8f);
        }

        void Say(Snd what, float volume, float pitch = 1f, float side = 0f)
        {
            var clip = GiantsSounds.Get(what);
            if (clip == null || volume * Sfx.Volume < 0.01f) return;
            var s = once[next];
            next = (next + 1) % once.Length;
            s.Stop();
            s.clip = clip; s.volume = Mathf.Clamp01(volume) * Sfx.Volume; s.pitch = pitch; s.panStereo = side;
            s.Play();
        }

        /// <summary>me: who sits here, or -1.</summary>
        public void Happen(Game g, Sim.Event e, int me, GiantsView view)
        {
            bool mine = e.Who == me || me < 0;
            float luck = Random.Range(0.93f, 1.08f), x = Side(view, e.At);
            switch (e.Kind)
            {
                case Ev.Go: Say(Snd.Whistle, 0.55f); second = -1; break;
                case Ev.Dash: Say(Snd.Dash, mine ? 0.6f : 0.4f, luck, x); break;
                case Ev.Bounce: Say(Snd.Bounce, 0.6f, luck, x); break;
                case Ev.Wind: Say(Snd.Heave, 0.7f, luck * 0.95f, x); break;
                case Ev.Swing: Say(Snd.Swing, 0.75f, luck, x); break;
                case Ev.Kick: Say(Snd.Kick, 1f, luck, x); Say(Snd.Yelp, mine ? 0.65f : 0.5f, e.Who == 0 ? luck : luck * 1.18f, x); Say(Snd.Roar, 0.6f, Random.Range(0.94f, 1.05f)); break;
                case Ev.Miss: Say(Snd.Slam, 0.8f, luck, x); if ((e.At - g.Pos).magnitude < 13f) Say(Snd.Ooh, 0.5f, Random.Range(0.94f, 1.06f)); break;
                case Ev.Time: Say(Snd.Time, 0.6f); break;
                case Ev.End: Say(Snd.Cheer, 0.85f); break;
            }
        }

        public void Draw(Game g, int me, GiantsView view, bool started, float dt)
        {
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            up = Mathf.MoveTowards(up, Time.timeScale <= 0f ? 0f : 1f, real * 3f);
            if (Time.timeScale <= 0f) foreach (var s in once) if (s.isPlaying) s.volume = Mathf.MoveTowards(s.volume, 0f, real);
            music.Draw(g.Phase != Phase.Live ? 0.15f : g.Clock <= Rules.LastSeconds ? 1f : g.Late * 0.8f + 0.12f * g.Turn / Rules.Turns, !started || g.Over, real);
            Loop(crowd, Snd.Crowd, 0.16f + 0.42f * view.Loud, 0.96f + 0.10f * view.Loud, real * 3f);
            Loop(rain, Snd.Rain, 0.20f, 1f, real);
            if (!started || dt <= 0f || g.Over) return;
            if (view.Landed >= 0) Say(Snd.Land, 0.55f, Random.Range(0.86f, 1.12f), Side(view, g.Men[view.Landed].Pos));
            // The nearer his foot, the more it shakes
            if ((step -= dt) <= 0f)
                for (int i = 0; i < g.Men.Length; i++)
                {
                    if (!view.Men[i].Stepped) continue;
                    float near = Mathf.Clamp01(1.15f - (g.Men[i].Pos - g.Pos).magnitude / 30f);
                    if (near < 0.05f) continue;
                    Say(Snd.Stomp, 0.42f * near * near, Random.Range(0.86f, 1.12f), Side(view, g.Men[i].Pos)); step = 0.045f;
                    break;
                }
            if (cool > 0f && g.Cool <= 0f && g.Phase == Phase.Live && g.Who == me) Say(Snd.Ready, 0.35f);
            cool = g.Cool;
            int left = Mathf.CeilToInt(g.Clock);
            if (g.Phase == Phase.Live && left <= Rules.LastSeconds && left > 0 && left != second) { second = left; Say(Snd.Tick, 0.55f, left == 1 ? 1.25f : 1f); }
        }

        void Loop(AudioSource s, Snd what, float volume, float pitch, float dt)
        {
            if (s.clip == null)
            {
                s.clip = GiantsSounds.Get(what);
                if (s.clip == null) return;
                s.Play();
            }
            s.volume = Mathf.MoveTowards(s.volume, volume * up * Sfx.Volume, dt);
            s.pitch = pitch;
        }
    }
}
