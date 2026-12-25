using Racing.Procedural;
using Strip.Sim;
using UnityEngine;

namespace Strip
{
    /// <summary>
    /// Two engines, mostly. Shifting by ear works: the note rises to the green, and the limiter stutters past it. With two at one
    /// machine each is heard from their own side.
    /// </summary>
    public sealed class StripAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly StripNoise noise;

            public Loop(GameObject host, StripNoise noise) { this.noise = noise; source = Source(host, true); }

            public void Set(float volume, float pitch = 1f, float pan = 0f)
            {
                bool heard = volume > 0.003f && (source.clip != null || (source.clip = StripSounds.Get(noise)) != null);
                if (heard) { source.volume = Mathf.Clamp01(volume); source.pitch = Mathf.Clamp(pitch, 0.05f, 3f); source.panStereo = pan; }
                if (heard == source.isPlaying) return;
                if (heard) source.Play(); else source.Pause();
            }
        }

        sealed class Engine
        {
            public readonly Loop[] Pull = new Loop[5], Coast = new Loop[2];
            public Loop Squeal;
            public float Load, Revs = Rules.Idle, Slide;
        }

        readonly Engine[] engines = new Engine[2];
        readonly Loop wind, crowd;
        readonly AudioSource[] shots = new AudioSource[20];
        int nextShot;
        float quiet, cheer;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public StripAudio(GameObject host)
        {
            StripSounds.Prepare();
            for (int p = 0; p < 2; p++)
            {
                var e = engines[p] = new Engine { Squeal = new Loop(host, StripNoise.Squeal) };
                for (int i = 0; i < 5; i++) e.Pull[i] = new Loop(host, StripNoise.Pull0 + i);
                for (int i = 0; i < 2; i++) e.Coast[i] = new Loop(host, StripNoise.Coast0 + i);
            }
            wind = new Loop(host, StripNoise.Wind); crowd = new Loop(host, StripNoise.Crowd);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        void Shot(StripNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.04f)
        {
            var clip = StripSounds.Get(n);
            volume *= Sfx.Volume;
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume);
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        static bool Shown(int p) => GameManager.ViewportFor(p).HasValue;

        /// <summary>How loud a car is, and from which side: at full for whoever plays here, by distance for the rival.</summary>
        static float Hear(Runner run, int who, out float pan)
        {
            bool both = Shown(0) && Shown(1);
            pan = both ? who == 0 ? -0.55f : 0.55f : 0f;
            if (Shown(who)) return both ? 0.8f : 1f;
            float d = run.At(who) - run.At(1 - who), side = who == 0 ? -1f : 1f;
            pan = side * 0.75f / (1f + Mathf.Abs(d) / 12f);
            return 0.62f / (1f + d * d / 420f);
        }

        // ---------------------------------------------------------------- things that happen

        public void React(Runner run, Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Run: quiet = 0f; return;
                case Happening.Amber: Shot(StripNoise.Amber, 0.55f, 0f, 1f, 0f); return;
                case Happening.Green: Shot(StripNoise.Green, 0.6f, 0f, 1f, 0f); return;
                case Happening.Won: case Happening.Match:
                    Shot(StripNoise.Cheer, m.Who < 2 ? 0.75f : 0.3f); cheer = 1f;
                    if (m.Who < 2) for (int i = 0; i < (m.Kind == Happening.Match ? 4 : 2); i++) Shot(StripNoise.Boom, 0.42f - 0.05f * i, Random.Range(-0.6f, 0.6f), Random.Range(0.8f, 1.1f));
                    return;
            }
            float near = Hear(run, m.Who, out float pan);
            bool mine = Shown(m.Who);
            switch (m.Kind)
            {
                case Happening.Launch: Shot(StripNoise.Clunk, 0.6f * near, pan); break;
                case Happening.Foul: Shot(StripNoise.Foul, mine ? 0.55f : 0.25f, pan, 1f, 0f); break;
                case Happening.Shift:
                {
                    var g = (Grade)m.What;
                    if (g == Grade.Blown) { Shot(StripNoise.Grind, 0.95f * near, pan); Shot(StripNoise.Bang1, 0.8f * near, pan, 0.7f); break; }
                    Shot(StripNoise.Clunk, 0.6f * near, pan);
                    Shot(StripNoise.Valve, 0.42f * near, pan);
                    if (g == Grade.Perfect || g == Grade.Good) Shot(StripNoise.Bang1 + Random.Range(0, 2), (g == Grade.Perfect ? 0.62f : 0.35f) * near, pan);
                    if (g == Grade.Perfect && mine) Shot(StripNoise.Perfect, 0.32f, pan * 0.6f, 1f, 0f);
                    break;
                }
                case Happening.Finish: if (m.What == 1) Shot(StripNoise.Chute, 0.7f * near, pan); break;
            }
        }

        // ---------------------------------------------------------------- what goes on all the time

        public void Update(Runner run, bool racing, float dt)
        {
            StripSounds.Collect();
            float fast = 0f, near = 0.25f;
            // Both engines sink into the background while the slip is read.
            quiet = Mathf.MoveTowards(quiet, run.Meet.Shown >= 0f ? 1f : 0f, dt * 0.8f);
            for (int p = 0; p < 2; p++)
            {
                ref var c = ref run.Meet.Cars[p];
                var e = engines[p];
                float loud = Hear(run, p, out float pan) * Master * (1f - 0.55f * quiet);
                bool pulls = racing && c.Gas > 0f && c.Cut <= 0f && c.Dead <= 0f && !c.Done && !(c.Shifting && c.From > 0);
                e.Load = Mathf.MoveTowards(e.Load, pulls ? 1f : 0f, dt * 26f);
                e.Revs = Mathf.Lerp(e.Revs, c.Revs, 1f - Mathf.Exp(-45f * dt));
                bool dead = !racing || c.Revs < 500f;
                float revs = Mathf.Lerp(EngineSound.Idle * 0.72f, EngineSound.Limit, Mathf.InverseLerp(Rules.Idle, Rules.Limit, e.Revs)), v = dead ? (racing ? 0f : 0.5f) * loud * 0.22f : loud * (0.26f + 0.16f * e.Revs / Rules.Limit) * (c.Dead > 0f && c.Moving ? 0.6f : 1f);
                // Every so often an idling racing engine nearly dies, and catches itself.
                if (c.Revs < Rules.Idle * 1.2f) revs *= 1f + 0.05f * Mathf.Sin(Time.time * 11f + p) + 0.04f * Mathf.Sin(Time.time * 17.3f);
                Blend(e.Pull, EngineSound.Revs, revs, v * Mathf.Sqrt(e.Load), pan);
                Blend(e.Coast, EngineSound.Coasting, revs, v * Mathf.Sqrt(1f - e.Load) * 0.7f, pan);
                e.Slide = Mathf.Lerp(e.Slide, c.Moving && !c.Done ? Mathf.Clamp01(c.Spin * 1.6f) : 0f, 1f - Mathf.Exp(-12f * dt));
                e.Squeal.Set(loud * e.Slide * 0.42f, 0.92f + 0.25f * c.Spin, pan);
                if (!Shown(p)) continue;
                fast = Mathf.Max(fast, Mathf.Clamp01(c.V / 80f));
                float s = c.S;
                near = Mathf.Max(near, Mathf.Max(1f - Mathf.Abs(s - 30f) / 120f, 1f - Mathf.Abs(s - Rules.Length) / 90f));
            }
            cheer = Mathf.MoveTowards(cheer, 0f, dt * 0.2f);
            wind.Set((0.03f + 0.42f * fast * fast) * Master, 0.75f + 0.6f * fast);
            crowd.Set(Mathf.Max(near, cheer) * 0.24f * Master);
        }

        /// <summary>Plays the two recordings on either side of the revs, sped up or down to meet at them.</summary>
        static void Blend(Loop[] loops, float[] at, float revs, float volume, float pan)
        {
            int k = 0;
            while (k < at.Length - 2 && revs > at[k + 1]) k++;
            float t = Mathf.Clamp01(Mathf.InverseLerp(Mathf.Log(at[k]), Mathf.Log(at[k + 1]), Mathf.Log(revs))) * Mathf.PI * 0.5f;
            for (int i = 0; i < loops.Length; i++) loops[i].Set(volume * (i == k ? Mathf.Cos(t) : i == k + 1 ? Mathf.Sin(t) : 0f), revs / at[i], pan);
        }
    }
}
