using Dibs.Sim;
using UnityEngine;

namespace Dibs
{
    /// <summary>What you hear, from the side of the picture where it happens and less of it the further away: muffled rain in the shop, all of it outside.</summary>
    public sealed class DibsAudio
    {
        readonly AudioSource[] once = new AudioSource[18];
        readonly AudioSource rain, wind, rotor, fire;
        readonly DibsMusic music;
        float up, flashed, boomed, honk, climb;
        int next, beeps, second;
        Vector3 ear;

        public DibsAudio(GameObject host)
        {
            AudioSource New(bool loop) { var s = host.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; if (loop) s.volume = 0f; return s; }
            for (int i = 0; i < once.Length; i++) once[i] = New(false);
            rain = New(true); wind = New(true); rotor = New(true); fire = New(true);
            music = new DibsMusic(host);
            DibsSounds.Prepare();
            Reset();
        }

        public void Reset() { flashed = boomed = 9f; beeps = 0; second = 99; honk = climb = 0f; music.Reset(); }

        void Say(Snd what, float volume, float pitch = 1f, float side = 0f)
        {
            var clip = DibsSounds.Get(what);
            if (clip == null || volume * Sfx.Volume < 0.01f) return;
            var s = once[next];
            next = (next + 1) % once.Length;
            s.Stop();
            s.clip = clip; s.volume = Mathf.Clamp01(volume) * Sfx.Volume; s.pitch = pitch; s.panStereo = Mathf.Clamp(side, -0.8f, 0.8f);
            s.Play();
        }

        /// <summary>Somewhere on the lot. reach: at how many metres half of it is left.</summary>
        void There(Snd what, Vector2 at, float volume, float pitch = 1f, float reach = 14f)
        {
            float x = at.x - ear.x, far = new Vector2(x, at.y - ear.z).magnitude;
            Say(what, volume / (1f + far * far / (reach * reach)), pitch, x / 12f);
        }

        /// <summary>me: who sits here, or -1.</summary>
        public void Happen(Game g, Sim.Event e, int me)
        {
            bool mine = e.Who == me || me < 0;
            float luck = Random.Range(0.95f, 1.06f), near = mine ? 1f : 0.55f;
            switch (e.Kind)
            {
                case Ev.Take: There(Snd.Take, e.At, 0.65f * near, mine ? luck : 0.85f * luck, 30f); break;
                case Ev.Put: There(Snd.Put, e.At, 0.5f * near, luck, 30f); break;
                case Ev.No: if (e.Who == me) Say(Snd.No, 0.4f); break;
                case Ev.Hurry: Say(Snd.Hurry, 0.6f); break;
                case Ev.Paid: Say(Snd.Paid, 0.95f); break;
                case Ev.Jump: There(Snd.Jump, e.At, 0.4f * near, luck); break;
                case Ev.Land: There(Snd.Land, e.At, 0.45f * near, luck); break;
                case Ev.Shove: There(Snd.Shove, e.At, 0.9f, luck, 20f); break;
                case Ev.Miss: There(Snd.Whiff, e.At, 0.5f * near, luck); break;
                case Ev.Use: There(Uses(e.N), e.At, 0.8f * (mine ? 1f : 0.75f), luck, 24f); break;
                case Ev.Splat: There(e.N == (int)Good.Bread ? Snd.Put : Snd.Splat, e.At, 0.95f, luck, 18f); break;
                case Ev.Hurt: if (e.N != (int)Hit.Shove && e.N != (int)Hit.Bolt && e.N != (int)Hit.Wreck && e.N != (int)Hit.Melon) There(e.N == (int)Hit.Geese ? Snd.Honk : Snd.Shove, e.At, 0.9f, 0.86f * luck, 18f); break;
                case Ev.Block: There(Snd.Block, e.At, 0.85f, luck, 20f); break;
                case Ev.Warn: There(Snd.Warn, e.At, 0.55f, luck, 12f); break;
                case Ev.Bolt: There(Snd.Bolt, e.At, 1f, luck, 30f); break;
                case Ev.Falls: Say(Snd.Falls, 0.75f); break;
                case Ev.Crash: break; // the view's explosion has it
                case Ev.Rattle: There(Snd.Rattle, e.At, 0.65f * near, luck, 20f); break;
                case Ev.Home: Say(Snd.Home, 0.95f); break;
            }
        }

        static Snd Uses(int what)
        {
            switch ((Good)what)
            {
                case Good.Milk: return Snd.Milk;
                case Good.Drink: return Snd.Drink;
                case Good.Umbrella: return Snd.Umbrella;
                case Good.Balloons: return Snd.Balloons;
                case Good.Key: return Snd.Lock;
                case Good.Aerial: return Snd.Aerial;
                default: return Snd.Throw; // a melon, a loaf
            }
        }

        public void Draw(Game g, int me, DibsView view, bool started, float dt)
        {
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            up = Mathf.MoveTowards(up, Time.timeScale <= 0f ? 0f : 1f, real * 3f);
            if (Time.timeScale <= 0f) foreach (var s in once) if (s.isPlaying) s.volume = Mathf.MoveTowards(s.volume, 0f, real);
            // One hears from where one runs; whoever watches, from halfway between the two
            Vector2 at = me >= 0 ? view.Where(me) : (view.Where(0) + view.Where(1)) * 0.5f;
            ear = new Vector3(at.x, 1.5f, at.y);
            float outside = g.Open ? Mathf.Clamp01(at.y / 6f + 0.6f) : 0f, nearest = Mathf.Min(g.Away(0), g.Away(1));
            music.Draw(!g.Open, 1f - Mathf.Clamp01((nearest - 8f) / 40f), g.Over, real);
            Loop(rain, Snd.Rain, Mathf.Lerp(0.09f, 0.42f, outside), Mathf.Lerp(0.72f, 1f, outside), real);
            Loop(wind, Snd.Wind, Mathf.Lerp(0.04f, 0.34f, outside) * (1f + 0.4f * Mathf.Abs(g.Wind)), 1f + 0.12f * Mathf.Abs(g.Wind), real);
            Loop(rotor, Snd.Rotor, outside * 0.30f * Mathf.Clamp01(at.y / Place.Goal), 1f, real);
            Loop(fire, Snd.Fire, outside * 0.22f, 1f, real);

            // What only the view knows: the sky, explosions, the till, feet
            if (view.Flashed < flashed) Say(Snd.Thunder, Mathf.Lerp(0.18f, 0.5f, outside), Random.Range(0.85f, 1.1f), Random.Range(-0.6f, 0.6f));
            flashed = view.Flashed;
            if (view.Boomed < boomed) There(Snd.Boom, new Vector2(view.BoomedAt.x, view.BoomedAt.z), 1f, Random.Range(0.88f, 1.08f), 28f);
            boomed = view.Boomed;
            if (view.Beeps > beeps && !g.Open) Say(Snd.Beep, 0.35f, 1f, 0.3f);
            beeps = view.Beeps;
            if (!started || dt <= 0f || g.Over) return;

            bool climbs = false;
            for (int p = 0; p < 2; p++)
            {
                var u = g.P[p];
                float near = p == me || me < 0 ? 1f : 0.5f;
                if (view.Stepped(p) && u.High <= 0f) There(u.Pos.y > 0f ? Snd.Wade : Snd.Step, u.Pos, (u.Pos.y > 0f ? 0.34f : 0.26f) * near, Random.Range(0.92f, 1.09f));
                climbs |= u.Seat > 0f;
                if (u.Pecked && (honk -= dt) <= 0f) { honk = Random.Range(0.16f, 0.4f); There(Snd.Honk, u.Pos, 0.6f, Random.Range(0.85f, 1.2f), 20f); }
            }
            if (!climbs) climb = 0f; else if ((climb -= dt) <= 0f) { climb = 0.3f; There(Snd.Climb, Place.Seat, 0.6f, Random.Range(0.92f, 1.1f), 20f); }
            // The last seconds before Mom has paid
            int left = g.Open ? 99 : Mathf.CeilToInt(g.Shopping);
            if (left != second) { if (left < second && left <= (int)Rules.HurryLeft && left > 0) Say(Snd.Tick, 0.5f, left % 2 == 0 ? 1f : 0.88f); second = left; }
        }

        void Loop(AudioSource s, Snd what, float volume, float pitch, float dt)
        {
            if (s.clip == null)
            {
                s.clip = DibsSounds.Get(what);
                if (s.clip == null) return;
                s.Play();
            }
            s.volume = Mathf.MoveTowards(s.volume, volume * up * Sfx.Volume, dt * 1.2f);
            s.pitch = pitch;
        }
    }
}
