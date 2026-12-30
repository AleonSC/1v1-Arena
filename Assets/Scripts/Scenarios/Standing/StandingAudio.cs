using Standing.Sim;
using UnityEngine;

namespace Standing
{
    /// <summary>What whoever sits here hears, from where it is: shots, feet and metal, and a war that goes on somewhere else. There is no music.</summary>
    public sealed class StandingAudio
    {
        readonly AudioSource wind, drone, strain;
        readonly AudioSource[] all = new AudioSource[18];
        readonly StandingView view;
        int next, heals;
        float beat, far = 5f, dull, tension;

        public StandingAudio(StandingView view)
        {
            this.view = view;
            StandingSounds.Prepare();
            wind = Source(true); drone = Source(true); strain = Source(true);
            for (int i = 0; i < all.Length; i++) all[i] = Source(false);
        }

        AudioSource Source(bool loop)
        {
            var s = view.Camera.gameObject.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public void Reset() { beat = dull = 0f; heals = 0; }

        /// <summary>Somebody picks something from the list, or is ready.</summary>
        public void Pick(bool ready) => Play(ready ? Noise.Reload : Noise.Click, ready ? 0.8f : 0.7f, 0f, ready ? 1.5f : 1f);

        void Play(Noise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0f)
        {
            var clip = StandingSounds.Get(n);
            volume *= 1f - 0.75f * dull;
            if (clip == null || volume < 0.01f || Time.timeScale <= 0f) return;
            var s = all[next++ % all.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume * Sfx.Volume);
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = Mathf.Clamp(pan, -0.85f, 0.85f);
            s.Play();
        }

        void From(Duel g, Noise n, Vector3 at, float volume, float pitch = 1f, float vary = 0f)
        {
            var way = Quaternion.Euler(0f, -view.Yaw, 0f) * (at - g.P[view.Me].At);
            float d = way.magnitude;
            Play(n, volume / (1f + Mathf.Pow(d / 13f, 1.5f)), d < 0.8f ? 0f : way.x / d * 0.8f, pitch, vary);
        }

        public void Happen(Duel g, in Standing.Sim.Event e)
        {
            int who = e.Who;
            bool mine = who == view.Me;
            void Own(Noise n, float volume, float pitch = 1f, float vary = 0.04f) { if (mine) Play(n, volume, 0f, pitch, vary); else From(g, n, g.P[who].At, volume, pitch, vary); }
            switch (e.Kind)
            {
                case Ev.Count: Reset(); Play(Noise.Reload, 0.9f); break;
                case Ev.Go: Play(Noise.Clang, 0.5f, 0f, 1.6f); break;
                case Ev.Flare: Play(Noise.Flare, 0.8f); break;
                case Ev.Last: Play(Noise.Flare, 0.7f, 0f, 1.2f); break;
                case Ev.End: Play(e.N == 2 || e.N != view.Me && !NetSession.Watching ? Noise.Lost : Noise.Won, 0.85f); break;
                case Ev.Shot:
                    Duel.Shot(e.N, out var gun, out bool blank, out _, out _);
                    if (mine && !blank) Play((Noise)(int)gun, 0.62f, 0.08f, 1f, 0.03f); else From(g, (Noise)(int)gun, e.At, 1f, 1f, 0.03f);
                    break;
                case Ev.Crack: if (mine) From(g, Noise.Crack, e.To, 0.5f + 0.5f * e.F, 1f, 0.12f); break;
                case Ev.Hurt: if (mine) Play(Noise.Hurt, 0.9f, 0f, 1f, 0.05f); else if (!NetSession.Watching) Play((e.N & 4) != 0 ? Noise.Head : Noise.Hit, 0.75f); break;
                case Ev.Down: Own(Noise.Thud, 1f, 0.85f); break;
                case Ev.Jump: case Ev.Vault: case Ev.Climb: case Ev.Dive: case Ev.Swing: case Ev.Throw: case Ev.Decoy: Own(Noise.Cloth, 0.55f, 1f, 0.12f); break;
                case Ev.Slide: Own(Noise.Slide, 0.7f); break;
                case Ev.Land: Own(Noise.Thud, e.F > 9f ? 0.8f : 0.4f, 1.1f, 0.08f); break;
                case Ev.Swap: if (mine) Play(Noise.Click, 0.5f, 0f, 0.7f); break;
                case Ev.Load: Own(Noise.Reload, mine ? 0.7f : 0.9f, 1f / g.P[e.Who].Gun.Reload, 0f); break;
                case Ev.Punch: Own(Noise.Punch, 0.9f, 1f, 0.08f); break;
                case Ev.Clink: From(g, Noise.Clink, e.At, 0.7f, 1f, 0.08f); break;
                case Ev.Frag: From(g, Noise.Boom, e.At, 1.7f); break;
                case Ev.Flash: From(g, Noise.Bang, e.At, 1.6f); break;
                case Ev.Smoke: From(g, Noise.Puff, e.At, 0.9f); break;
                case Ev.Dazed: if (mine) Play(Noise.Ring, Mathf.Clamp01(e.F * 0.5f), 0f, 1f); break;
                case Ev.Hook: Own(Noise.Zip, 0.9f); break;
                case Ev.NoHook: if (mine) Play(Noise.Click, 0.7f, 0f, 0.4f); break;
                case Ev.Pop: From(g, Noise.Puff, e.At, 0.9f, 1.4f); break;
                case Ev.Shield: Own(Noise.Clang, 0.45f, 0.7f); break;
                case Ev.Block: From(g, Noise.Clang, e.At, 0.9f, 1.4f, 0.08f); break;
                case Ev.Broke: From(g, Noise.Clang, e.At, 1.2f, 0.5f); break;
                case Ev.Thunk: From(g, Noise.Thud, e.At, 0.8f, 1.7f, 0.1f); break;
                case Ev.Pick: if (mine) Play(Noise.Click, 0.7f, 0f, 1.3f); break;
                case Ev.Healed: if (mine) Play(Noise.Mended, 0.8f); break;
                case Ev.Stopped: if (mine) Play(Noise.Cloth, 0.7f, 0f, 0.7f); break;
                case Ev.Healthy: if (mine) Play(Noise.Click, 0.6f, 0f, 0.6f); break;
            }
        }

        static void Go(AudioSource s, Noise n) { if (s.clip == null && (s.clip = StandingSounds.Get(n)) != null) s.Play(); }

        /// <summary>Once every picture of the intro, after the view.</summary>
        public void Update(StandingFilm film, float dt)
        {
            StandingSounds.Collect();
            Go(wind, Noise.Wind); Go(drone, Noise.Drone); Go(strain, Noise.Strain);
            dull = Mathf.MoveTowards(dull, film.Dull, dt * 6f);
            Loops(0.3f, film.Tense, dt);
            var ear = view.Camera.transform;
            foreach (var s in film.Sounds)
            {
                if (!(s.At is Vector3 at)) { Play(s.Noise, s.Loud, s.Noise == Noise.Far ? Random.Range(-0.6f, 0.6f) : 0f, s.Pitch); continue; }
                float d = (at - ear.position).magnitude;
                Play(s.Noise, s.Loud / (1f + Mathf.Pow(d / 13f, 1.5f)), d < 0.8f ? 0f : Vector3.Dot(at - ear.position, ear.right) / d * 0.8f, s.Pitch);
            }
            film.Sounds.Clear();
        }

        /// <summary>What goes on all the time. The low note is only there in the intro, and dies away after it.</summary>
        void Loops(float windy, float tense, float dt)
        {
            float all = Sfx.Volume * (1f - 0.6f * dull) * (Time.timeScale > 0f ? 1f : 0.4f);
            wind.volume = windy * all;
            tension = Mathf.MoveTowards(tension, tense, dt * (tense > tension ? 4f : tense > 0f ? 8f : 0.8f));
            drone.volume = tension * 0.75f * all;
            strain.volume = tension * tension * 0.4f * all;
        }

        /// <summary>Once every picture, after the view.</summary>
        public void Update(Duel g, bool open, float dt)
        {
            StandingSounds.Collect();
            Go(wind, Noise.Wind);
            var p = g.P[view.Me];
            float to = Mathf.Max(p.Dead ? 0f : p.Pinned * 0.6f, Mathf.Clamp01(p.Blind * 0.7f));
            dull = Mathf.MoveTowards(dull, to, dt * (to > dull ? 8f : 1.2f));
            Loops(g.Phase == Phase.Kit ? 0.35f : 0.24f, 0f, dt);
            if (!open) return;

            if ((far -= dt) < 0f) { far = Random.Range(7f, 19f); Play(Noise.Far, Random.Range(0.25f, 0.5f), Random.Range(-0.7f, 0.7f), Random.Range(0.8f, 1.1f)); }
            for (int i = 0; i < 2; i++)
            {
                if (!view.Stepped[i]) continue;
                var q = g.P[i];
                float loud = q.Fast ? 1f : q.Tall < 1.5f ? 0.25f : 0.6f;
                var n = (Noise)((int)Noise.Step1 + Random.Range(0, 3));
                if (i == view.Me) Play(n, 0.3f * loud, 0f, 0.95f, 0.08f); else From(g, n, q.At, 0.95f * loud, 1.05f, 0.08f);
            }
            for (int i = 0; i < 2; i++) // the medkit is heard by both
            {
                var q = g.P[i];
                int bit = 1 << i;
                bool now = q.Healing > 0 && q.HealFor % 0.8f < 0.4f;
                if (now && (heals & bit) == 0) { if (i == view.Me) Play(Noise.Tape, 0.7f, 0f, 1f, 0.06f); else From(g, Noise.Tape, q.At, 0.9f, 1f, 0.06f); }
                heals = now ? heals | bit : heals & ~bit;
            }
            if (p.Hp < 35f && !p.Dead && g.Phase == Phase.Live && (beat -= dt) < 0f) { beat = 0.85f; Play(Noise.Heart, 0.75f); }
        }
    }
}
