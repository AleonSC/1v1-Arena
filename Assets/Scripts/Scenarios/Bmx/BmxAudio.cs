using Bmx.Sim;
using UnityEngine;

namespace Bmx
{
    /// <summary>The sound of it: tyres on wood, the crowd, and a band. With two at one machine each bike is heard from its own side.</summary>
    public sealed class BmxAudio
    {
        readonly AudioSource[] roll = new AudioSource[2], grind = new AudioSource[2], shots = new AudioSource[18];
        readonly AudioSource wind, crowd, music;
        int next;
        float excited, calm = 1f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public BmxAudio(GameObject host)
        {
            BmxSounds.Prepare();
            for (int i = 0; i < 2; i++) { roll[i] = Source(host, true); grind[i] = Source(host, true); }
            wind = Source(host, true); crowd = Source(host, true); music = Source(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        static bool Shown(int p) => GameManager.ViewportFor(p).HasValue;

        /// <summary>How loud a rider is, and from which side: in full for whoever plays here, by distance for the rival.</summary>
        static float Hear(Game g, int who, out float pan)
        {
            pan = Shown(0) && Shown(1) ? who == 0 ? -0.45f : 0.45f : 0f;
            if (Shown(who)) return 1f;
            var d = g.R[who].Pos - g.R[1 - who].Pos;
            return 0.8f / (1f + d.sqrMagnitude / 90f);
        }

        static void Loop(AudioSource s, BmxNoise n, float volume, float pitch, float pan, float dt)
        {
            if (s.clip == null && (s.clip = BmxSounds.Get(n)) == null) return;
            s.volume = Mathf.Lerp(s.volume, volume, 1f - Mathf.Exp(-12f * dt));
            s.pitch = pitch; s.panStereo = pan;
            bool heard = volume > 0.002f || s.volume > 0.004f;
            if (heard && !s.isPlaying) s.Play(); else if (!heard && s.isPlaying) s.Pause();
        }

        void Shot(BmxNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = BmxSounds.Get(n);
            if (clip == null || volume < 0.01f || Time.timeScale <= 0f) return;
            var s = shots[next++ % shots.Length];
            s.clip = clip; s.volume = Mathf.Clamp01(volume * Sfx.Volume); s.pitch = pitch * (1f + Random.Range(-vary, vary)); s.panStereo = pan;
            s.Play();
        }

        public void Happen(Game g, in Moment m)
        {
            float near = Hear(g, m.Who, out float pan);
            bool mine = Shown(m.Who);
            switch (m.What)
            {
                case Happening.Hop: Shot(BmxNoise.Hop, 0.5f * near, pan); break;
                case Happening.Launch: if (m.Much > 90) Shot(BmxNoise.Whoosh, 0.35f * near, pan, 0.8f); break;
                case Happening.Land: case Happening.Sloppy: Shot(BmxNoise.Land, Mathf.Clamp(m.Much / 170f, 0.2f, 0.9f) * near, pan, 1.1f - 0.1f * Mathf.Min(2f, m.Much / 100f)); break;
                case Happening.Bars: Shot(BmxNoise.Whoosh, 0.4f * near, pan, 1.5f); Shot(BmxNoise.Tick, 0.3f * near, pan); break;
                case Happening.Whip: Shot(BmxNoise.Whoosh, 0.6f * near, pan, 1.1f); break;
                case Happening.Super: Shot(BmxNoise.Whoosh, 0.35f * near, pan, 0.7f); break;
                case Happening.Trick: if (mine) Shot(BmxNoise.Point, 0.34f, pan, 1f + 0.12f * Mathf.Min(7, g.R[m.Who].Times), 0f); if (m.Gold && mine) Shot(BmxNoise.Gold, 0.3f, pan, 1.2f, 0f); break;
                case Happening.Grind: Shot(BmxNoise.Clang, 0.6f * near, pan); break;
                case Happening.Off: Shot(BmxNoise.Clang, 0.3f * near, pan, 1.2f); break;
                case Happening.Bank:
                    Shot(BmxNoise.Bank, mine ? 0.55f : 0.22f, pan, 1f, 0f);
                    if (m.Much >= 1800) { excited = Mathf.Max(excited, Mathf.Clamp01(m.Much / 5000f)); Shot(BmxNoise.Cheer, 0.25f + 0.5f * Mathf.Clamp01(m.Much / 6000f)); }
                    break;
                case Happening.Crash: Shot(BmxNoise.Crash, 0.85f * near, pan); Shot(BmxNoise.Ooh, 0.5f); break;
                case Happening.Knock: Shot(BmxNoise.Clang, 0.8f, 0f, 0.7f); Shot(BmxNoise.Cheer, 0.5f); break;
                case Happening.Bounce: Shot(BmxNoise.Clang, 0.4f, 0f, 0.9f); break;
                case Happening.Hot: Shot(BmxNoise.Gold, 0.5f, 0f, 1f, 0f); break;
                case Happening.Time: Shot(BmxNoise.Horn, 0.6f, 0f, 1f, 0f); break;
            }
        }

        /// <summary>stage: 0 while the rules are read, 1 once it is about to begin, 2 once it has.</summary>
        public void Update(Game g, int stage, float dt)
        {
            BmxSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            float on = Time.timeScale > 0f ? Sfx.Volume : 0f, real = Time.unscaledDeltaTime, air = 0f;
            for (int p = 0; p < 2; p++)
            {
                ref var r = ref g.R[p];
                float near = Hear(g, p, out float pan), v = Mathf.Clamp01(r.Speed / Rules.Sprint);
                Loop(roll[p], BmxNoise.Roll, stage == 2 && r.State == State.Ride ? on * near * 0.42f * v : 0f, 0.6f + 0.55f * v, pan, real);
                Loop(grind[p], BmxNoise.Grind, r.State == State.Grind ? on * near * 0.5f : 0f, 0.9f + 0.02f * r.Speed, pan, real);
                if (Shown(p) && r.State == State.Air) air = Mathf.Max(air, Mathf.Clamp01((r.Pos.y - 2f) / 6f));
            }
            excited = Mathf.MoveTowards(excited, 0f, real * 0.25f);
            Loop(wind, BmxNoise.Wind, on * 0.4f * air, 1f + 0.3f * air, 0f, real);
            Loop(crowd, BmxNoise.Crowd, on * (0.10f + 0.26f * excited), 1f, 0f, real);
            // High up the band sounds far away
            calm = Mathf.Lerp(calm, 1f - 0.5f * air, 1f - Mathf.Exp(-5f * real));
            Loop(music, BmxNoise.Music, Sfx.MusicVolume * (stage == 2 ? 0.36f * calm : 0.2f) * (Time.timeScale > 0f ? 1f : 0.4f), 1f, 0f, real);
        }
    }
}
