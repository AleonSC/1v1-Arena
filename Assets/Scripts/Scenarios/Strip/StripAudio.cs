using Racing.Procedural;
using Strip.Sim;
using UnityEngine;

namespace Strip
{
    /// <summary>
    /// The song of the place they're in, and two engines under it. The band plays whatever happens; the guitar is the player's, and only heard while they hit
    /// the beat.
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

        /// <summary>
        /// Keeps the recordings of a run in step with its clock. What counts is when they're heard, which is a few hundredths of a
        /// second after they're mixed, so they are that much ahead.
        /// </summary>
        sealed class Song
        {
            readonly AudioSource band;
            readonly AudioSource[] guitar = new AudioSource[2];
            readonly float[] has = { 1f, 1f }, wants = { 1f, 1f };
            readonly float ahead;
            Chart chart;
            float off, since;
            bool on, level; // level: put right for the last time before the notes begin

            public Song(GameObject host)
            {
                band = Source(host, false);
                for (int p = 0; p < 2; p++) guitar[p] = Source(host, false);
                AudioSettings.GetDSPBufferSize(out int length, out int many);
                ahead = Mathf.Clamp((float)length * Mathf.Max(1, many - 1) / Mathf.Max(8000, AudioSettings.outputSampleRate), 0f, 0.12f) + 0.012f; // and a press is seen a frame late
            }

            /// <summary>Whether a player's guitar may be heard from now on.</summary>
            public void Hit(int player, bool hit) => wants[player] = hit ? 1f : 0.10f;

            public void Stop() { on = false; band.Stop(); foreach (var g in guitar) g.Stop(); }

            public void Update(Runner now, bool racing, float loud, float dt)
            {
                if (chart != now.Meet.Chart) { Stop(); chart = now.Meet.Chart; level = false; wants[0] = wants[1] = has[0] = has[1] = 1f; }
                bool goes = racing && Time.timeScale > 0f;
                if (!goes) { if (on) Stop(); return; }
                float at = now.Clock + ahead;
                // Online, the joiner's clock runs faster until the lights come, more than the song can follow unheard. So once it
                // has settled, and before there's anything to tap to, the song takes one small step to where it should be.
                bool settle = !level && !now.Calm;
                level |= settle;
                if (!on || Mathf.Abs(off) > (settle ? 0.015f : 0.05f))
                {
                    var clip = StripMusic.Get(chart, 0);
                    if (clip == null || at + 0.1f >= clip.length) { if (on && clip != null && !band.isPlaying) Stop(); return; }
                    Stop();
                    // All of them at the very same moment, a little later.
                    double when = AudioSettings.dspTime + 0.05;
                    band.clip = clip;
                    foreach (var g in guitar) g.clip = StripMusic.Get(chart, 1);
                    Go(band, at + 0.05f, when); foreach (var g in guitar) Go(g, at + 0.05f, when);
                    on = true; off = since = 0f;
                }
                since += dt;
                if (since > 0.3f && band.isPlaying)
                {
                    // The two clocks drift apart by a hair, and frames come and go. Nobody hears it catch up.
                    off = Mathf.Lerp(off, (float)band.timeSamples / StripMusic.Rate - at, 1f - Mathf.Exp(-5f * dt));
                    float pitch = 1f - Mathf.Clamp(off * 0.4f, -0.012f, 0.012f);
                    band.pitch = pitch; foreach (var g in guitar) g.pitch = pitch;
                }
                band.volume = loud * 0.75f;
                for (int p = 0; p < 2; p++)
                {
                    has[p] = Mathf.MoveTowards(has[p], now.Meet.Cars[p].Done ? 0.6f : wants[p], dt * (wants[p] > has[p] ? 40f : 9f));
                    guitar[p].volume = Shown(p) ? loud * has[p] * 0.72f : 0f;
                }
            }

            static void Go(AudioSource s, float at, double when) { s.pitch = 1f; s.timeSamples = (int)(Mathf.Max(0f, at) * StripMusic.Rate); s.PlayScheduled(when); }
        }

        readonly Engine[] engines = new Engine[2];
        readonly Loop wind, crowd;
        readonly AudioSource[] shots = new AudioSource[20];
        readonly Song song;
        Chart recorded;
        int nextShot, beat;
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
            song = new Song(host);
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
            pan = 0f;
            if (Shown(who)) return 1f;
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
                case Happening.Amber: Shot(StripNoise.Amber, 0.32f, 0f, 1f, 0f); return;
                case Happening.Green: Shot(StripNoise.Green, 0.4f, 0f, 1f, 0f); return;
                case Happening.Won: case Happening.Match:
                    Shot(StripNoise.Cheer, m.Who < 2 ? 0.75f : 0.3f); cheer = 1f;
                    if (m.Who < 2) for (int i = 0; i < (m.Kind == Happening.Match ? 4 : 2); i++) Shot(StripNoise.Boom, 0.42f - 0.05f * i, Random.Range(-0.6f, 0.6f), Random.Range(0.8f, 1.1f));
                    return;
            }
            float near = Hear(run, m.Who, out float pan);
            bool mine = Shown(m.Who);
            var g = (Grade)m.What;
            switch (m.Kind)
            {
                case Happening.Launch: song.Hit(m.Who, g != Grade.Late); Gear(g, mine, near, pan); break;
                case Happening.Foul: song.Hit(m.Who, false); Shot(StripNoise.Foul, mine ? 0.55f : 0.25f, pan, 1f, 0f); break;
                case Happening.Tap:
                    song.Hit(m.Who, g == Grade.Perfect || g == Grade.Good);
                    if (g == Grade.Perfect) Shot(StripNoise.Bang2, 0.20f * near, pan, 0.8f);
                    else if (g == Grade.Good) Shot(StripNoise.Bang2, 0.12f * near, pan, 0.7f);
                    else if (g == Grade.Stray && mine) Shot(StripNoise.Clunk, 0.42f, pan, 1.7f); // a dull knock
                    break;
                case Happening.Shift:
                    song.Hit(m.Who, g == Grade.Perfect || g == Grade.Good);
                    if (g == Grade.Early) Shot(StripNoise.Grind, 0.75f * near, pan, 1.2f); else Gear(g, mine, near, pan);
                    break;
                case Happening.Finish: if (m.What == 1) Shot(StripNoise.Chute, 0.7f * near, pan); break;
            }
        }

        void Gear(Grade g, bool mine, float near, float pan)
        {
            Shot(StripNoise.Clunk, 0.6f * near, pan);
            Shot(StripNoise.Valve, 0.36f * near, pan);
            if (g != Grade.Late) Shot(StripNoise.Bang1, (g == Grade.Perfect ? 0.6f : 0.32f) * near, pan);
            if (g == Grade.Perfect && mine) Shot(StripNoise.Perfect, 0.26f, pan * 0.6f, 1f, 0f);
        }

        // ---------------------------------------------------------------- what goes on all the time

        public void Update(Runner run, bool racing, float dt)
        {
            StripSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            // This run's song and the next one's. The joiner knows neither before the host has said which places it'll be.
            if (run.Meet.Seed != 0 && recorded != run.Meet.Chart)
            {
                recorded = run.Meet.Chart;
                StripMusic.Only(recorded, Next(run.Meet));
                StripMusic.Record(recorded); StripMusic.Record(Next(run.Meet));
            }
            float fast = 0f, near = 0.25f;
            // Both engines sink into the background while the slip is read.
            quiet = Mathf.MoveTowards(quiet, run.Meet.Shown >= 0f ? 1f : 0f, dt * 0.8f);
            song.Update(run, racing, Sfx.MusicVolume * 0.62f * (1f - 0.6f * quiet), dt);
            if (run.Meet.Shown > 1f && run.Meet.Champion < 0) StripMusic.Get(Next(run.Meet), 0); // has it ready before it's needed
            // Without the music there is still a beat to go by.
            bool still = Sfx.MusicVolume < 0.01f;
            int now = Mathf.FloorToInt(run.Now / run.Meet.Chart.Beat);
            if (now != beat && still && racing && run.Meet.Shown < 0f) Shot(StripNoise.Amber, now % 4 == 0 ? 0.24f : 0.14f, 0f, now % 4 == 0 ? 1f : 0.75f, 0f);
            beat = now;
            for (int p = 0; p < 2; p++)
            {
                ref var c = ref run.Meet.Cars[p];
                var e = engines[p];
                float loud = Hear(run, p, out float pan) * Master * (1f - 0.55f * quiet) * (still ? 1f : 0.62f);
                bool pulls = racing && c.Cut <= 0f && c.Dead <= 0f && !c.Done && (c.Moving ? !c.Over(run.Meet.Chart) : c.Blip > 0.2f);
                e.Load = Mathf.MoveTowards(e.Load, pulls ? 1f : 0f, dt * 26f);
                e.Revs = Mathf.Lerp(e.Revs, c.Revs, 1f - Mathf.Exp(-45f * dt));
                bool dead = !racing || c.Revs < 500f;
                float revs = Mathf.Lerp(EngineSound.Idle * 0.72f, EngineSound.Limit, Mathf.InverseLerp(Rules.Idle, Rules.Limit, e.Revs)), v = dead ? (racing ? 0f : 0.5f) * loud * 0.22f : loud * (0.26f + 0.16f * e.Revs / Rules.Limit) * (c.Dead > 0f && c.Moving ? 0.6f : 1f);
                // Every so often an idling racing engine nearly dies, and catches itself.
                if (c.Revs < Rules.Idle * 1.2f) revs *= 1f + 0.05f * Mathf.Sin(Time.time * 11f + p) + 0.04f * Mathf.Sin(Time.time * 17.3f);
                Blend(e.Pull, EngineSound.Revs, revs, v * Mathf.Sqrt(e.Load), pan);
                Blend(e.Coast, EngineSound.Coasting, revs, v * Mathf.Sqrt(1f - e.Load) * 0.7f, pan);
                e.Slide = Mathf.Lerp(e.Slide, StripRacer.Slip(c), 1f - Mathf.Exp(-12f * dt));
                e.Squeal.Set(loud * e.Slide * 0.42f, 0.92f + 0.25f * e.Slide, pan);
                if (!Shown(p)) continue;
                fast = Mathf.Max(fast, Mathf.Clamp01(c.V / 80f));
                float s = c.S;
                near = Mathf.Max(near, Mathf.Max(1f - Mathf.Abs(s - 30f) / 150f, 1f - Mathf.Abs(s - Rules.Length) / 150f));
            }
            cheer = Mathf.MoveTowards(cheer, 0f, dt * 0.2f);
            wind.Set((0.03f + 0.42f * fast * fast) * Master, 0.75f + 0.6f * fast);
            crowd.Set(Mathf.Max(near, cheer) * 0.24f * Master);
        }

        static Chart Next(Meet meet) => Chart.Of(meet.Run + 1, Tour.At(meet.Seed, meet.Run + 1));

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
