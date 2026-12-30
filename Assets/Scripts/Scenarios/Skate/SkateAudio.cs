using Skate.Sim;
using UnityEngine;

namespace Skate
{
    /// <summary>
    /// The sound of a race. The music has no tempo of its own: every push plays its next note, so a skater who keeps the rhythm hears
    /// a tune, with drums once it goes really well.
    /// </summary>
    public sealed class SkateAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly SkateNoise noise;
            float now;

            public Loop(GameObject host, SkateNoise noise) { this.noise = noise; source = Source(host, true); }

            public void Set(float volume, float pitch = 1f, float pan = 0f)
            {
                bool heard = volume > 0.003f && (source.clip != null || (source.clip = SkateSounds.Get(noise)) != null);
                if (heard) { source.volume = Mathf.Clamp01(volume); source.pitch = Mathf.Clamp(pitch, 0.05f, 3f); source.panStereo = pan; }
                if (heard == source.isPlaying) return;
                if (heard) source.Play(); else source.Pause();
            }

            /// <summary>Goes there bit by bit.</summary>
            public void Ease(float volume, float each) { now = Mathf.MoveTowards(now, volume, each); Set(now); }
        }

        // Semitones from the A above middle C: root, third, fifth and octave of each chord; and its bass, from the low A.
        internal static readonly int[][] notes = { new[] { -7, -4, 0, 5 }, new[] { -11, -7, -4, 1 }, new[] { -4, 0, 3, 8 }, new[] { -9, -5, -2, 3 } };
        internal static readonly int[] basses = { 5, 1, -4, 3 };
        internal static readonly int[] tune = { 0, 2, 1, 2, 3, 2, 1, 2 }, high = { 2, 3, 1, 3, 2, 3, 3, 1 };
        internal const int PerChord = 8;

        readonly Loop[] chords = new Loop[4], glide = new Loop[2];
        readonly Loop wind, crowd;
        readonly AudioSource[] shots = new AudioSource[24];
        readonly bool[] hat = new bool[2];
        int nextShot, turn, chord;
        float bed, duck, rattle = 4f;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public SkateAudio(GameObject host)
        {
            SkateSounds.Prepare();
            for (int i = 0; i < 4; i++) chords[i] = new Loop(host, SkateNoise.Chord1 + i);
            for (int i = 0; i < 2; i++) glide[i] = new Loop(host, SkateNoise.Glide);
            wind = new Loop(host, SkateNoise.Wind); crowd = new Loop(host, SkateNoise.Crowd);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        void Shot(SkateNoise n, float volume, float pan, float pitch = 1f, float vary = 0.05f)
        {
            var clip = SkateSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume);
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        void Note(SkateNoise n, int semitones, float volume, float pan) => Shot(n, volume * Sfx.MusicVolume * (1f - 0.6f * duck), pan, Mathf.Pow(2f, semitones / 12f), 0f);

        /// <summary>How loud somebody is, and from which side: at full for whoever plays here, by distance for the rival.</summary>
        static float Hear(Runner run, int who, out float pan)
        {
            pan = 0f;
            if (Shown(who) == 1) return 1f;
            Vector2 a = run.At(who), b = run.At(1 - who);
            float d = (a - b).magnitude;
            pan = Mathf.Clamp((a.y - b.y) / Mathf.Max(1f, d), -1f, 1f) * 0.6f;
            return 0.75f / (1f + d * d / 49f);
        }

        // ---------------------------------------------------------------- things that happen

        public void React(Runner run, Moment m)
        {
            float near = Hear(run, m.Who, out float pan) * Sfx.Volume;
            bool mine = GameManager.ViewportFor(m.Who).HasValue;
            ref var s = ref run.Race.S[m.Who];
            switch (m.Kind)
            {
                case Happening.Push:
                {
                    var g = (Grade)m.What;
                    bool well = g == Grade.Perfect || g == Grade.Good || g == Grade.Start;
                    Shot(SkateNoise.Carve1 + turn++ % 3, near * (well ? 0.5f : 0.3f) * (0.7f + 0.3f * Mathf.Clamp01(s.V / 10f)), pan + (m.Foot == 0 ? -0.18f : 0.18f), 0.86f + 0.02f * s.V);
                    if (!mine) break;
                    // The next note. Off the beat it comes out thin and low.
                    int step = Mathf.Max(0, s.Pushes - 1), at = step % PerChord;
                    chord = Mathf.Max(run.Race.S[0].Pushes * Shown(0), run.Race.S[1].Pushes * Shown(1), 1) - 1;
                    chord = chord / PerChord % 4;
                    var play = notes[chord];
                    Note(SkateNoise.Pluck, play[tune[at]] + (well ? 0 : -12), well ? 0.46f : 0.22f, pan * 0.7f);
                    if (at % 4 == 0) Note(SkateNoise.Bass, basses[chord] + (at == 4 ? 12 : 0), 0.5f, pan * 0.3f);
                    if (g == Grade.Perfect && s.Flow >= 2) Note(SkateNoise.Bell, play[high[at]], 0.10f + 0.022f * s.Flow, pan * 0.7f + (m.Foot == 0 ? -0.2f : 0.2f));
                    if (well && s.Flow >= 1) Note(m.Foot == 0 ? SkateNoise.Kick : SkateNoise.Snare, 0, 0.30f + 0.03f * s.Flow, pan * 0.4f);
                    hat[m.Who] = g == Grade.Perfect && s.Flow >= 4;
                    break;
                }
                case Happening.Burst:
                    Shot(SkateNoise.Burst, 0.95f * near, pan, 1f, 0.03f);
                    if (!mine) break;
                    // The whole chord at once, up high.
                    for (int i = 0; i < 4; i++) Note(SkateNoise.Bell, notes[chord][i] + 12, 0.16f, (i - 1.5f) * 0.3f);
                    Note(SkateNoise.Bass, basses[chord], 0.6f, 0f); Note(SkateNoise.Kick, 0, 0.6f, 0f);
                    break;
                case Happening.Wrong: Shot(SkateNoise.Scrape, 0.75f * near, pan); if (mine) duck = 1f; break;
                case Happening.Crack:
                    Shot(SkateNoise.Crack, 0.95f * near, pan, 1f, 0.03f); Shot(SkateNoise.Splash, 0.7f * near, pan);
                    if (mine) duck = 1f;
                    break;
                case Happening.Bump: Shot(SkateNoise.Bump, 0.8f * Mathf.Max(near, Hear(run, 1 - m.Who, out _) * Sfx.Volume), 0f); break;
                case Happening.Snow: Shot(SkateNoise.Snow, 0.7f * near, pan + Mathf.Sign(m.At.y) * 0.3f); break;
                case Happening.Finish:
                    if (run.Race.Winner != m.Who && run.Race.Winner >= 0) { Shot(SkateNoise.Cheer, 0.35f * Sfx.Volume, 0f, 1.05f); break; }
                    Shot(SkateNoise.Horn, 0.5f * Sfx.Volume, 0f, 1f, 0f); Shot(SkateNoise.Cheer, 0.9f * Sfx.Volume, 0f);
                    break;
            }
        }

        static int Shown(int p) => GameManager.ViewportFor(p).HasValue ? 1 : 0;

        // ---------------------------------------------------------------- what goes on all the time

        public void Update(Runner run, bool racing, float dt)
        {
            SkateSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            var race = run.Race;
            float fast = 0f, town = 0f;
            for (int p = 0; p < 2; p++)
            {
                ref var s = ref race.S[p];
                float near = Hear(run, p, out float pan) * Master, v = Mathf.Clamp01(s.V / Rules.Top);
                glide[p].Set(near * v * (0.10f + 0.16f * Mathf.Exp(-s.Since * 4f)) * (s.InSnow ? 2.2f : 1f), 0.8f + 0.35f * v, pan);
                if (Shown(p) == 0) continue;
                fast = Mathf.Max(fast, v);
                // People stand along the last half, thickest at the line.
                town = Mathf.Max(town, 0.12f + 0.45f * Mathf.InverseLerp(430f, 560f, s.S) + 0.43f * Mathf.InverseLerp(800f, 920f, s.S));
                // A sleigh bell half way to the next push, when it goes really well.
                if (hat[p] && s.Glide >= 0.5f) { hat[p] = false; if (Time.timeScale > 0f) Note(SkateNoise.Hat, 0, 0.22f, 0f); }
            }
            float decided = race.Winner >= 0 ? 1f : 0f;
            wind.Set((0.07f + 0.42f * Mathf.Min(1.5f, fast * fast)) * Master, 0.75f + 0.5f * fast);
            crowd.Set(Mathf.Max(town, 0.8f * decided) * 0.34f * Master);
            rattle -= dt * (town + decided);
            if (rattle < 0f && Time.timeScale > 0f) { rattle = Random.Range(1.6f, 5f); Shot(SkateNoise.Rattle, 0.16f * Sfx.Volume, Random.Range(-0.7f, 0.7f), Random.Range(0.85f, 1.2f)); }

            // The chord under the notes swells with speed.
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.9f);
            bed = Mathf.Lerp(bed, racing ? 0.16f + 0.22f * fast : 0.14f, 1f - Mathf.Exp(-1.5f * dt));
            float volume = bed * Sfx.MusicVolume * (1f - 0.6f * duck) * (Time.timeScale > 0f ? 1f : 0.4f);
            for (int i = 0; i < 4; i++) chords[i].Ease(i == chord ? volume : 0f, Time.unscaledDeltaTime * 0.5f);
        }
    }
}
