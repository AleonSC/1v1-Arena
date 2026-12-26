using Loops.Sim;
using UnityEngine;

namespace Loops
{
    /// <summary>
    /// The sound of the ship. Each machine makes its own from the game. The tune is as long as the loop and starts with it, and the
    /// more of them there are, the more instruments play. Split screen has two pairs of ears and one pair of speakers, so each player
    /// is heard from their own side then.
    /// </summary>
    public sealed class LoopsAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly LoopsNoise noise;
            float now;

            public Loop(GameObject host, LoopsNoise noise) { this.noise = noise; source = Source(host, true); }

            public bool Playing => source.isPlaying;
            public float At { get => source.time; set { if (source.clip != null) source.time = Mathf.Clamp(value, 0f, source.clip.length - 0.02f); } }

            /// <summary>Gets there in a tenth of a second.</summary>
            public bool Set(float volume, float pitch = 1f, float pan = 0f, float quick = 9f)
            {
                now = Time.timeScale > 0f ? Mathf.MoveTowards(now, volume, Time.deltaTime * quick * Mathf.Max(0.12f, Mathf.Max(now, volume))) : volume;
                bool heard = now > 0.003f && (source.clip != null || (source.clip = LoopsSounds.Get(noise)) != null);
                if (heard) { source.volume = Mathf.Clamp01(now); source.pitch = Mathf.Clamp(pitch, 0.05f, 3f); source.panStereo = Mathf.Clamp(pan, -1f, 1f); }
                if (heard == source.isPlaying) return false;
                if (heard) source.Play(); else source.Pause();
                return heard;
            }

            public void Cut() { now = 0f; source.volume = 0f; }
        }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused
        /// <summary>In which loop each part of the tune joins in.</summary>
        static readonly int[] joins = { 1, 2, 3, 4, 6, 8 };

        readonly Loop[] tune = new Loop[6];
        readonly Loop hum, floating, tank, scribble;
        readonly Loop[] fire = new Loop[2], crank = new Loop[2];
        readonly AudioSource[] shots = new AudioSource[24];
        readonly bool[] here = new bool[2];
        readonly Vector3[] ears = new Vector3[2];
        readonly int[] steps = new int[2 * (Rules.Selves + 1)];
        int nextShot, tapped;
        bool shared, sang, left, wasOver;
        float lastLeft = 99f, clock;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public LoopsAudio(GameObject host)
        {
            LoopsSounds.Prepare();
            for (int i = 0; i < tune.Length; i++) tune[i] = new Loop(host, LoopsNoise.Clock + i);
            hum = new Loop(host, LoopsNoise.Hum); floating = new Loop(host, LoopsNoise.Float); tank = new Loop(host, LoopsNoise.Tank); scribble = new Loop(host, LoopsNoise.Scribble);
            for (int i = 0; i < 2; i++) { fire[i] = new Loop(host, LoopsNoise.Fire); crank[i] = new Loop(host, LoopsNoise.Crank); }
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        // ---------------------------------------------------------------- hearing

        void Listen(LoopsView view)
        {
            for (int p = 0; p < 2; p++) { here[p] = GameManager.ViewportFor(p).HasValue; ears[p] = view.Body(p, LoopsView.Live).Root; }
            shared = here[0] && here[1];
        }

        /// <summary>How loud something is that far away, for whoever here is closest to it, and from which side.</summary>
        float Hear(LoopsView view, Vector3 at, out float pan, float wide = 7f)
        {
            float loud = 0f; pan = 0f;
            for (int p = 0; p < 2; p++)
            {
                if (!here[p]) continue;
                float d = (at - ears[p]).magnitude / wide, l = 1f / (1f + d * d);
                if (l <= loud) continue;
                loud = l;
                pan = shared ? p == 0 ? -0.4f : 0.4f : 0.6f * Mathf.Clamp(view.Eye(p).transform.InverseTransformPoint(at).x / 6f, -1f, 1f);
            }
            return loud;
        }

        void Shot(LoopsNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = LoopsSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        void There(LoopsView view, Vector3 at, LoopsNoise n, float volume, float pitch = 1f, float vary = 0.05f, float wide = 9f) { float l = Hear(view, at, out float pan, wide); Shot(n, volume * l, pan, pitch, vary); }

        // ---------------------------------------------------------------- things that happen

        public void Happen(Voyage v, LoopsView view, Sim.Event e)
        {
            Listen(view);
            Vector3 at = new Vector3(e.At.x, 1f, e.At.y);
            switch (e.Kind)
            {
                case Ev.Grab: There(view, at, LoopsNoise.Grab, 0.6f); break;
                case Ev.Shove: There(view, at, LoopsNoise.Shove, 0.5f); break;
                case Ev.Hit: There(view, at, LoopsNoise.Hit, 0.95f, 1f, 0.08f, 14f); break;
                case Ev.Erase: There(view, at, LoopsNoise.Hit, 0.5f, 1.3f); There(view, at, LoopsNoise.Erase, 0.8f, 1f, 0.06f, 14f); break;
                case Ev.Stuck: There(view, at, LoopsNoise.Huh, 0.55f, e.Who == 0 ? 1f : 1.18f, 0.06f, 12f); break;
                case Ev.Drop: There(view, at, LoopsNoise.Whee, 0.5f, 1f, 0.08f, 12f); break;
                case Ev.Fall: There(view, at, LoopsNoise.Fall, 0.7f); break;
                case Ev.Burn: There(view, at, LoopsNoise.Burn, 0.8f); break;
                case Ev.Bump: There(view, at, LoopsNoise.Bonk, 0.9f); break;
                case Ev.Open:
                    if (e.N < 0 || Deck.KindOf(e.N) == Kind.Wheel) break;
                    There(view, Gate(e.N), Deck.KindOf(e.N) == Kind.Lever ? LoopsNoise.Door : Deck.KindOf(e.N) == Kind.Plate ? LoopsNoise.Bridge : LoopsNoise.Lift, 0.75f, 1f, 0.03f, 12f);
                    break;
                case Ev.Shut:
                    if (e.N < 0 || Deck.KindOf(e.N) == Kind.Wheel) break;
                    There(view, Gate(e.N), Deck.KindOf(e.N) == Kind.Lever ? LoopsNoise.Shut : Deck.KindOf(e.N) == Kind.Plate ? LoopsNoise.Bridge : LoopsNoise.Drop, 0.7f, Deck.KindOf(e.N) == Kind.Plate ? 0.8f : 1f, 0.03f, 12f);
                    break;
                case Ev.Free: Shot(LoopsNoise.Free, 0.8f, 0f, 1f, 0f); break;
                case Ev.Fire: There(view, at, LoopsNoise.Flare, 0.7f, e.N == 0 ? 1f : 0.88f, 0.03f, 8f); break;
                case Ev.Off: Shot(LoopsNoise.Off, 0.6f, 0f, 1f, 0f); break;
                case Ev.On: Shot(LoopsNoise.On, 0.75f, 0f, 1f, 0f); break;
                case Ev.Back: Shot(LoopsNoise.Back, 0.75f * Mathf.Max(0.3f, Sfx.MusicOff ? 0.3f : 1f), 0f, 1f, 0f); break;
                case Ev.Start: Shot(LoopsNoise.Start, 0.5f, 0f, 1f, 0f); break;
                case Ev.Escape: Shot(LoopsNoise.Free, 0.6f, 0f, 1.12f, 0f); break;
                case Ev.TimeUp: Shot(LoopsNoise.TimeUp, 0.7f, 0f, 1f, 0f); break;
            }
        }

        static Vector3 Gate(int station)
        {
            float x = Deck.Sign(Deck.SideOf(station)) * Deck.LaneX;
            return new Vector3(x, 1f, Deck.KindOf(station) == Kind.Lever ? Deck.DoorZ : Deck.KindOf(station) == Kind.Plate ? (Deck.GapFrom + Deck.GapTo) * 0.5f : Deck.ShutterZ);
        }

        // ---------------------------------------------------------------- what goes on all the time

        public void Draw(Voyage v, LoopsView view, bool started, float dt)
        {
            LoopsSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            Listen(view);
            clock += dt;
            bool on = started && v.Phase == Phase.Run;
            float t = view.Time, floats = on ? view.Floats : 0f;
            Tune(v, view, started, t);

            hum.Set((v.Over && v.Escaped && v.Since > LoopsTour.First && v.Since < LoopsTour.Second ? 0.05f : 0.26f * (1f - 0.7f * floats)) * Master);
            floating.Set(0.34f * floats * Master);
            for (int f = 0; f < 2; f++)
            {
                float loud = Hear(view, new Vector3(0f, 1f, Trouble.FireZ(f)), out float pan, 6f);
                fire[f].Set(on && v.Trouble.Burns(f, t) ? 0.65f * loud * Master : 0f, 1f - 0.1f * f, pan);
                float c = f == 0 ? view.Ship.Now.C0 : view.Ship.Now.C1; int many = v.Held[Deck.Station(Kind.Wheel, f)];
                loud = Hear(view, LoopsShip.Hub(f), out pan, 9f);
                crank[f].Set(on && many > 0 && c < 1f ? 0.55f * loud * Master : 0f, 0.8f + 0.2f * many, pan);
            }
            {
                float fast = Mathf.Abs(v.Trouble.TankSpeed(t)), loud = Hear(view, new Vector3(v.Trouble.Tank(t), 0.5f, Deck.TankZ), out float pan, 6f);
                tank.Set(on && fast > 0.2f ? 0.6f * Mathf.Clamp01(fast / 4f) * loud * Master : 0f, 0.7f + 0.09f * fast, pan);
            }
            scribble.Set(started && v.Loop > 1 && view.Woke < 0.5f && !v.Over ? 0.30f * Master : 0f, 1f, 0f, 20f); // somebody is being drawn

            // Feet. The older they are, the lighter
            for (int p = 0; p < 2; p++)
                for (int i = 0; i <= LoopsView.Live; i++)
                {
                    var m = view.Shown(p, i);
                    int k = p * (Rules.Selves + 1) + i, n = m.Here ? Mathf.FloorToInt(m.Run / 1.175f) : 0;
                    if (n == steps[k]) continue;
                    steps[k] = n;
                    if (!on || !m.Here || m.Act != Act.Run || floats > 0.3f) continue;
                    bool live = i == LoopsView.Live;
                    if (!live && ++tapped % 2 != 0 && v.Loop > 4) continue;
                    float loud = Hear(view, view.Body(p, i).Root, out float pan, live ? 5f : 3.5f);
                    if (live) Shot(LoopsNoise.Step, 0.42f * loud, pan, p == 0 ? 1f : 1.08f, 0.08f); else if (loud > 0.15f) Shot(LoopsNoise.Tap, 0.22f * loud, pan, 1f, 0.15f);
                }

            // The last five seconds of every loop
            float rest = Rules.Loop - v.Time;
            if (on && rest < 5f && Mathf.CeilToInt(rest) != Mathf.CeilToInt(lastLeft)) Shot(LoopsNoise.Tick, 0.55f, 0f, rest < 1f ? 1.25f : 1f, 0f);
            lastLeft = on ? rest : 99f;

            bool out_ = v.Over && v.Escaped && v.Since > LoopsTour.First;
            if (out_ && !left) Shot(LoopsNoise.Escape, 0.9f, 0f, 1f, 0f);
            left = out_;
            bool song = v.Over && v.Since > (v.Escaped ? LoopsTour.First + 0.9f : LoopsTour.First + 0.6f);
            if (song && !sang && v.Winner >= 0) Shot(here[v.Winner] ? LoopsNoise.Won : LoopsNoise.Lost, 0.55f, 0f, 1f, 0f);
            sang = song;
        }

        /// <summary>It always is where the loop is.</summary>
        void Tune(Voyage v, LoopsView view, bool started, float t)
        {
            bool over = v.Over, again = over && v.Escaped && v.Since > LoopsTour.Second; // for whoever is still there it just goes on
            float at = again ? v.Since - LoopsTour.Second : t % Rules.Loop, level = Sfx.MusicOff ? 0f : 0.42f * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            if (!started) { at = clock % Rules.Loop; level *= 0.6f; }
            if (over && !again) level *= Mathf.Clamp01(1f - v.Since * 2f);
            bool back = v.Phase == Phase.Rewind;
            bool jump = over != wasOver && !over;
            wasOver = over;
            for (int i = 0; i < tune.Length; i++)
            {
                if (back) { tune[i].Cut(); tune[i].Set(0f); continue; }
                bool plays = again ? i < 3 : v.Loop >= joins[i];
                tune[i].Set(plays ? level * (1f - 0.35f * view.Floats) : 0f, v.Hurried ? 3f : 1f, 0f, 14f);
                if (!tune[i].Playing || v.Hurried) continue;
                float off = Mathf.Abs(tune[i].At - at);
                if (jump || Mathf.Min(off, Rules.Loop - off) > 0.12f) tune[i].At = at;
            }
        }
    }
}
