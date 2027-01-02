using Shoulder.Sim;
using UnityEngine;

namespace Shoulder
{
    /// <summary>The sound of the film: the engine, the wind, guns and metal, and a score that comes closer as they do.</summary>
    public sealed class ShoulderAudio
    {
        readonly AudioSource engine, wind, drops, blaze;
        readonly AudioSource[] music = new AudioSource[2], shots = new AudioSource[18];
        readonly bool rain;
        int nextShot, me;
        float duck, close, beep, step;
        bool playing;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public ShoulderAudio(GameObject host, bool rainy)
        {
            rain = rainy;
            ShoulderSounds.Prepare();
            engine = Source(host, true); wind = Source(host, true); drops = Source(host, true); blaze = Source(host, true);
            for (int i = 0; i < 2; i++) music[i] = Source(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        /// <param name="who">Who listens, or -1 for somebody who only watches.</param>
        public void Reset(int who) { me = who; duck = close = beep = step = 0f; }

        void Shot(ShoulderNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = ShoulderSounds.Get(n);
            if (clip == null || volume < 0.01f || Time.timeScale <= 0f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume * Sfx.Volume);
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = Mathf.Clamp(pan, -0.8f, 0.8f);
            s.Play();
        }

        /// <summary>How loud something is over there, and on which side.</summary>
        void From(Match g, Vector3 at, out float near, out float pan)
        {
            var p = g.P[Mathf.Max(me, 0)];
            var off = at - p.Eye;
            near = 1f / (1f + off.magnitude * 0.07f);
            float a = p.Yaw * Mathf.Deg2Rad;
            pan = off.magnitude < 0.6f ? 0f : (off.x * Mathf.Cos(a) - off.z * Mathf.Sin(a)) / off.magnitude * 0.7f;
        }

        public void Happen(Match g, in Shoulder.Sim.Event e)
        {
            bool mine = me < 0 || e.Who == me;
            var at = e.At == default ? g.P[e.Who].Chest : e.At;
            From(g, at, out float near, out float pan);
            if (mine) { near = 1f; pan *= 0.3f; }
            switch (e.Kind)
            {
                case Ev.Shot:
                    var arm = (Arm)(e.N & 7);
                    Shot(arm == Arm.Shotgun ? ShoulderNoise.Shotgun : arm == Arm.Pistol ? ShoulderNoise.Pistol : ShoulderNoise.Silenced, (arm == Arm.Silenced ? 0.6f : 0.95f) * near, pan);
                    if (arm != Arm.Silenced) duck = Mathf.Max(duck, 0.4f);
                    if ((e.N & 8) != 0) { From(g, e.To, out float there, out float side); Shot(ShoulderNoise.Clang, 0.4f * there, side, 1.5f, 0.15f); }
                    break;
                case Ev.Dry: Shot(ShoulderNoise.Dry, 0.6f * near, pan); break;
                case Ev.Swap: Shot(ShoulderNoise.Dry, 0.35f * near, pan, 0.7f); break;
                case Ev.Load: Shot(g.P[e.Who].Arm == Arm.Shotgun ? ShoulderNoise.Shell : ShoulderNoise.Load, 0.55f * near, pan); break;
                case Ev.Swing: Shot(ShoulderNoise.Swing, 0.5f * near, pan, (Arm)e.N == Arm.Bat ? 0.8f : 1.1f); break;
                case Ev.Land: Shot((Arm)e.N == Arm.Knife ? ShoulderNoise.Blade : ShoulderNoise.Thud, 0.95f * near, pan, (Arm)e.N == Arm.Bat ? 0.85f : 1.05f); break;
                case Ev.Hurt: if ((e.N & 7) == (int)How.Gun) Shot(ShoulderNoise.Thud, 0.5f * near, pan, 1.35f); break;
                case Ev.Block: Shot(ShoulderNoise.Clang, 0.8f * near, pan); break;
                case Ev.Counter: Shot(ShoulderNoise.Clang, 0.9f * near, pan, 0.7f); Shot(ShoulderNoise.Whoosh, 0.6f * near, pan); duck = 0.8f; break;
                case Ev.Broke: Shot(ShoulderNoise.Crash, 0.45f * near, pan, 1.7f); break;
                case Ev.Glass: if (e.F < 0.5f) Shot(ShoulderNoise.Glass, 0.9f * near, pan); else Shot(ShoulderNoise.Door, 0.3f * near, pan, 1.4f); break;
                case Ev.Crash:
                    float hard = ShoulderView.Loud(g, e.N);
                    Shot(hard > 0.5f ? ShoulderNoise.Crash : ShoulderNoise.Cones, 0.95f * Mathf.Max(0.5f, hard) * Mathf.Lerp(near, 1f, 0.5f), pan * 0.5f);
                    break;
                case Ev.Scrape: Shot(ShoulderNoise.Scrape, 0.55f, e.N * 0.6f, 1f, 0.1f); break;
                case Ev.Swept: Shot(ShoulderNoise.Ring, 0.9f * near, pan); Shot(ShoulderNoise.Thud, 0.7f * near, pan); break;
                case Ev.Heal: Shot(ShoulderNoise.Tear, 0.55f * near, pan); break;
                case Ev.Flat: Shot(ShoulderNoise.Emp, 0.5f, 0f, 1.5f, 0f); Shot(ShoulderNoise.Brake, 0.75f, 0f, 1f, 0f); duck = 1.4f; break;
                case Ev.Stands: Shot(ShoulderNoise.Door, 0.5f, 0f, 0.6f); break;
                case Ev.Gas: Shot(ShoulderNoise.Gas, 0.7f * near, pan); break;
                case Ev.Charge: Shot(ShoulderNoise.Clang, 0.6f * near, pan, 0.8f); break;
                case Ev.Boom: Shot(ShoulderNoise.Boom, Mathf.Lerp(near, 1f, 0.6f), pan); duck = 1.4f; break;
                case Ev.Off: Shot(e.Who == g.Driver ? ShoulderNoise.Door : ShoulderNoise.Step, 0.7f * near, pan); break;
                case Ev.Roll: Shot(ShoulderNoise.Whoosh, 0.45f * near, pan, 1.3f); break;
                case Ev.End:
                    if ((End)Mathf.RoundToInt(e.F) == End.Emp) { Shot(ShoulderNoise.Emp, 1f, 0f, 1f, 0f); Shot(ShoulderNoise.Boom, 0.8f, 0f, 0.8f, 0f); }
                    Shot(ShoulderNoise.Sting, 0.75f, 0f, 1f, 0f); duck = 2.2f;
                    break;
            }
        }

        static void Play(AudioSource s, ShoulderNoise n) { if (s.clip == null && (s.clip = ShoulderSounds.Get(n)) != null) s.Play(); }

        /// <param name="ready">It is about to begin, or has. open: it has.</param>
        public void Update(Match g, ShoulderView view, bool ready, bool open)
        {
            ShoulderSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            float master = Time.timeScale > 0f ? Sfx.Volume : 0f, dt = Time.unscaledDeltaTime, k = 1f - Mathf.Exp(-6f * dt), slow = Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(Time.timeScale));
            var p = g.P[Mathf.Max(me, 0)];
            bool inside = view.Playing && p.Place == Place.Seat, foot = p.Place == Place.Foot;
            float fast = Mathf.Clamp01(view.Speed / Rules.Top);

            Play(engine, ShoulderNoise.Engine); Play(wind, ShoulderNoise.Wind); Play(blaze, ShoulderNoise.Blaze); if (rain) Play(drops, ShoulderNoise.Drops);
            bool runs = g.Moving || g.Phase == Phase.Over && view.Speed > 0.5f;
            engine.volume = Mathf.Lerp(engine.volume, runs ? master * (inside ? 0.30f : 0.24f) * (0.55f + 0.45f * fast) : 0f, k);
            engine.pitch = Mathf.Lerp(engine.pitch, (0.62f + 0.6f * fast) * slow, k);
            wind.volume = Mathf.Lerp(wind.volume, master * (inside ? 0.07f + (g.Open[Truck.Left] || g.Open[Truck.Right] || g.Open[Truck.Shield] ? 0.13f : 0f) : foot ? 0.05f : p.Flat ? 0.2f : 0.42f) * Mathf.Max(0.12f, fast), k);
            wind.pitch = Mathf.Lerp(wind.pitch, (0.7f + 0.5f * fast) * slow, k);
            if (rain) drops.volume = Mathf.Lerp(drops.volume, master * (inside ? 0.26f : 0.18f), k);
            float hot = 0f;
            foreach (var f in view.Fires) hot = Mathf.Max(hot, Mathf.Clamp01(1.2f - (f - p.Eye).magnitude / 34f));
            blaze.volume = Mathf.Lerp(blaze.volume, master * 0.4f * hot, k);
            foreach (var b in view.Booms) { From(g, b, out float near, out float pan); Shot(ShoulderNoise.Boom, 0.9f * Mathf.Lerp(near, 1f, 0.3f), pan); }

            if (open && Time.timeScale > 0f)
            {
                float gone = Time.deltaTime;
                // The EMP counts: slowly while it is well, and fast once the truck is too slow
                if (g.Phase == Phase.Drive && g.Slow > 0f && (beep -= gone) <= 0f) { beep = Mathf.Lerp(0.42f, 0.1f, g.Slow / Rules.Fuse); Shot(ShoulderNoise.Beep, 0.6f, 0f, 1f, 0f); }
                if (g.Fuse > 0f && (beep -= gone) <= 0f) { beep = 0.24f; From(g, new Vector3(0f, Truck.CabHigh, Truck.HatchZ), out float near, out float pan); Shot(ShoulderNoise.Beep, 0.55f * near, pan, 1.5f, 0f); }
                // Feet: on the road, and on the roof right above
                step -= gone;
                if (step <= 0f)
                    foreach (var q in g.P)
                    {
                        float pace = q.Place == Place.Foot ? new Vector2(q.Speed.x, q.Speed.z).magnitude : q.Place == Place.Truck ? q.Pace.magnitude : 0f;
                        if (pace < 0.6f || q.Dead) continue;
                        From(g, q.Place == Place.Foot ? q.At : q.Chest, out float near, out float pan);
                        bool tin = q.Place == Place.Truck;
                        Shot(ShoulderNoise.Step, (tin ? inside ? 0.6f : 0.3f : q.Crouched ? 0.12f : 0.34f) * near, pan, tin ? 0.7f : 1f, 0.12f);
                        step = Mathf.Clamp(1.15f / Mathf.Max(pace, 0.5f), 0.24f, 0.55f);
                    }
            }

            if (!playing)
            {
                for (int i = 0; i < 2; i++) if (music[i].clip == null && (music[i].clip = ShoulderSounds.Get((rain ? ShoulderNoise.Rain : ShoulderNoise.Sun) + i)) == null) return;
                double at = AudioSettings.dspTime + 0.1; // both at the very same moment, and never again
                foreach (var m in music) m.PlayScheduled(at);
                playing = true;
            }
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.8f);
            // The driver doesn't hear from the music how close they are before they are at the cab
            float want = !open || g.Phase == Phase.Over ? 0f : g.Phase == Phase.Stand ? 1f : g.Killer.Place == Place.Truck && g.Killer.Z > (me == g.Driver ? -0.4f : -4f) || g.Slow > 0f ? 1f : 0f;
            close = Mathf.MoveTowards(close, want, dt * (want > close ? 1.2f : 0.35f));
            float all = Sfx.MusicVolume * (1f - 0.6f * Mathf.Clamp01(duck)) * (Time.timeScale > 0f ? 1f : 0.4f) * (g.Phase == Phase.Over ? 0.5f : 1f);
            music[0].volume = 0.38f * all; music[1].volume = 0.34f * close * all;
        }
    }
}
