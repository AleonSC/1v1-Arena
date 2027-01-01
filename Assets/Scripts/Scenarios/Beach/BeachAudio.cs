using Beach.Sim;
using UnityEngine;

namespace Beach
{
    /// <summary>What you hear, from the side of the picture where it happens: your own hands more than your rival's, the sea, and the band.</summary>
    public sealed class BeachAudio
    {
        readonly AudioSource[] once = new AudioSource[14];
        readonly AudioSource surf;
        readonly AudioSource[] fill = new AudioSource[2], pour = new AudioSource[2];
        readonly BeachMusic music;
        readonly float[] step = new float[2];
        float up, second, snore = 1f, gull = 6f, warned;
        int next;

        public BeachAudio(GameObject host)
        {
            AudioSource New(bool loop) { var s = host.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; if (loop) s.volume = 0f; return s; }
            for (int i = 0; i < once.Length; i++) once[i] = New(false);
            surf = New(true);
            for (int p = 0; p < 2; p++) { fill[p] = New(true); pour[p] = New(true); }
            music = new BeachMusic(host);
            BeachSounds.Prepare();
        }

        static float Side(float x) => Mathf.Clamp(x / 9f, -0.8f, 0.8f);

        void Say(Snd what, float volume, float pitch = 1f, float x = 0f)
        {
            var clip = BeachSounds.Get(what);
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
            float luck = Random.Range(0.95f, 1.06f), x = e.At.x, near = mine ? 1f : 0.55f;
            // Large things sound lower
            float size = e.N < 0 ? 1f : Mathf.Lerp(1.25f, 0.72f, Mathf.Clamp01(Shore.Vessels[e.N].Litres / 38f));
            switch (e.Kind)
            {
                case Ev.Take: Say(Snd.Take, 0.7f * near, size * luck, x); break;
                case Ev.Put: Say(Snd.Put, 0.6f * near, size * luck, x); break;
                case Ev.Full: if (mine) Say(Snd.Full, 0.6f, 1f, x); break;
                case Ev.Pour: Say(Snd.Done, 0.75f * near, mine ? 1f : 0.84f, Shore.Tanks[e.Who].x); break;
                case Ev.Hit: Say(Snd.Whack, 0.85f, luck, x); if (e.N >= 0) Say(Snd.Splash, 0.8f, size * luck, x); break;
                case Ev.Miss: Say(Snd.Whiff, 0.5f * near, luck, x); break;
                case Ev.Seen: Say(Snd.Squawk, mine ? 0.9f : 0.6f, 1f); Say(Snd.Splash, 0.45f * near, 1.1f, x); break;
                case Ev.No: if (e.Who == me) Say(Snd.No, 0.5f); break;
                case Ev.Pop: Say(Snd.Pop, 0.8f, size * luck, x); break;
                case Ev.Wake: Say(Snd.Squawk, 0.8f, 1.16f); break;
                case Ev.Hurry: Say(Snd.Hurry, 0.7f); break;
                case Ev.Brim: Say(Snd.Brim, 0.9f, 1f, x); break;
                case Ev.Home: Say(Snd.Home, 0.9f); break;
            }
        }

        public void Draw(Game g, int me, BeachView view, bool started, float dt)
        {
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            up = Mathf.MoveTowards(up, Time.timeScale <= 0f ? 0f : 1f, real * 3f);
            if (Time.timeScale <= 0f) foreach (var s in once) if (s.isPlaying) s.volume = Mathf.MoveTowards(s.volume, 0f, real);
            music.Draw(g.Left < Rules.HurryLeft ? 1f : g.Left < 75f ? 0.45f : 0f, !started || g.Over, real);
            Loop(surf, Snd.Surf, 0.30f, 1f, 0f, real);
            for (int p = 0; p < 2; p++)
            {
                float near = p == me || me < 0 ? 1f : 0.45f, x = view.Where(p).x;
                // It goes up as it fills
                Loop(fill[p], Snd.Fill, g.P[p].Fills && !g.Over ? 0.55f * near : 0f, 0.8f + 0.6f * g.Fullness(p), x, real * 3f);
                Loop(pour[p], Snd.Pour, g.P[p].Pours && !g.Over ? 0.45f * near : 0f, 0.85f + 0.4f * g.P[p].Tank / Rules.Tank, x, real * 3f);
            }
            if (!started || dt <= 0f || g.Over) return;

            for (int p = 0; p < 2; p++)
            {
                var u = g.P[p];
                float speed = u.Act == Act.Free ? u.Vel.magnitude : 0f;
                if (speed < 0.4f) { step[p] = 0.4f; continue; }
                if ((step[p] += dt * speed) < 1.05f) continue;
                step[p] = 0f;
                Say(Shore.Wet(u.Pos) ? Snd.Wade : Snd.Step, (Shore.Wet(u.Pos) ? 0.32f : 0.24f) * (p == me ? 1f : 0.6f), Random.Range(0.92f, 1.09f), view.Where(p).x);
            }
            // It has an eye on you
            warned -= dt;
            if (me >= 0 && g.P[me].Seen > 0.15f && g.P[me].Fills && warned <= 0f) { warned = 1.2f; Say(Snd.Suspect, 0.7f); }
            if (g.Dozes) { if ((snore -= dt) <= 0f) { snore = 2.6f; Say(Snd.Snore, 0.35f); } } else snore = 0.4f;
            if ((gull -= dt) <= 0f) { gull = Random.Range(9f, 20f); Say(Snd.Gull, 0.16f, Random.Range(0.9f, 1.15f), Random.Range(-8f, 8f)); }
            if (g.Left < 10f && (second -= dt) <= 0f) { second = 1f; Say(Snd.Tick, 0.55f, Mathf.CeilToInt(g.Left) % 2 == 0 ? 1f : 0.88f); }
        }

        void Loop(AudioSource s, Snd what, float volume, float pitch, float x, float dt)
        {
            if (s.clip == null)
            {
                s.clip = BeachSounds.Get(what);
                if (s.clip == null) return;
                s.Play();
            }
            s.volume = Mathf.MoveTowards(s.volume, volume * up * Sfx.Volume, dt * 2.5f);
            s.pitch = pitch; s.panStereo = Side(x);
        }
    }
}
