using UnityEngine;
using Wire.Sim;

namespace Wire
{
    /// <summary>The sound of the fight. Each machine makes its own from the state. On one screen, what a player does is heard on their side of it.</summary>
    public sealed class WireAudio
    {
        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly AudioSource strings, drums, air, gale;
        readonly AudioSource[] creaks = new AudioSource[2], shots = new AudioSource[14];
        int nextShot, turn;
        bool musicOn;
        float tense, duck, lastClock = 99f, creak0, creak1;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public WireAudio(GameObject host)
        {
            WireSounds.Prepare();
            strings = Source(host, true); drums = Source(host, true); air = Source(host, true); gale = Source(host, true);
            for (int i = 0; i < 2; i++) creaks[i] = Source(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        static bool Shared => GameManager.ViewportFor(0).HasValue && GameManager.ViewportFor(1).HasValue;
        /// <summary>From which side a player is heard, and how loud: their own things are closest.</summary>
        static float Side(int who) => Shared ? (who == 0 ? -0.4f : 0.4f) : 0f;
        static float Near(int who) => Shared || GameManager.ViewportFor(who).HasValue ? 1f : 0.7f;

        void Shot(WireNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = WireSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        /// <summary>One of several that are the same thing.</summary>
        WireNoise Any(WireNoise first, int count) => first + turn++ % count;

        public void React(WireState s, Moment m)
        {
            float pan = Side(m.Who), near = Near(m.Who);
            switch (m.Kind)
            {
                case Happening.Step: Shot(Any(WireNoise.Step1, 3), 0.26f * near, pan, 1f, 0.08f); break;
                case Happening.Swing: Shot(Any(WireNoise.Swing1, 2), 0.5f * near, pan); break;
                case Happening.Hit:
                    Shot(Any(WireNoise.Hit1, 2), 0.9f, pan * 0.6f);
                    Shot(Any(WireNoise.Grunt1, 2), 0.5f * near, pan, m.Who == 0 ? 1f : 1.12f);
                    duck = Mathf.Max(duck, 0.4f);
                    break;
                case Happening.Clash: Shot(Any(WireNoise.Clash1, 2), 0.95f); duck = Mathf.Max(duck, 0.3f); break;
                case Happening.Block: Shot(Any(WireNoise.Clash1, 2), 0.9f, pan * 0.6f, 0.8f); duck = Mathf.Max(duck, 0.25f); break; // the same bamboo, held tight
                case Happening.Fall: Shot(WireNoise.Yell, 0.75f * near, pan, m.Who == 0 ? 0.94f : 1.08f, 0.02f); Shot(WireNoise.Gong, 0.5f, 0f, 1f, 0f); duck = 1f; break;
                case Happening.TimeUp: Shot(WireNoise.Gong, 0.75f, 0f, 1f, 0f); duck = 1f; break;
            }
        }

        public void Splash(int who) => Shot(WireNoise.Splash, 0.7f * Near(who), Side(who));

        /// <summary>Keeps a loop going as loud as this, once it's there.</summary>
        static void Keep(AudioSource s, WireNoise n, float volume, float pitch = 1f, float pan = 0f)
        {
            if (s.clip == null && (s.clip = WireSounds.Get(n)) == null) return;
            bool heard = volume > 0.003f;
            s.volume = Mathf.Clamp01(volume); s.pitch = pitch; s.panStereo = pan;
            if (heard == s.isPlaying) return;
            if (heard) s.Play(); else s.Pause();
        }

        public void Update(WireState s, WireRope rope, float dt)
        {
            WireSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            bool still = s.Pace <= 0f;
            float master = Time.timeScale > 0f ? Sfx.Volume : 0f, strong = Mathf.Clamp01(Mathf.Abs(s.Wind) / Rules.Gale);
            Keep(air, WireNoise.Air, 0.22f * master);
            Keep(gale, WireNoise.Gale, Mathf.Clamp01(strong * 1.3f - 0.04f) * 0.55f * master, 0.85f + 0.4f * strong);
            for (int i = 0; i < 2; i++)
            {
                var w = s.Walkers[i];
                float want = still || !w.Up ? 0f : Mathf.Clamp01(Mathf.Abs(w.Lean) / 34f) * 0.35f + Mathf.Clamp01(rope.Moving(i) * 0.5f) * 0.12f, k = 1f - Mathf.Exp(-9f * dt);
                float loud = i == 0 ? creak0 = Mathf.Lerp(creak0, want, k) : creak1 = Mathf.Lerp(creak1, want, k);
                Keep(creaks[i], WireNoise.Creaking, loud * Near(i) * master, 0.8f + 0.45f * Mathf.Clamp01(Mathf.Abs(w.Lean) / 40f), Side(i));
            }
            if (s.Clock < 10f && !still && s.Outcome == 0 && Mathf.CeilToInt(s.Clock) != Mathf.CeilToInt(lastClock)) Shot(WireNoise.Tick, 0.6f, 0f, s.Clock < 4f ? 1.25f : 1f, 0f);
            lastClock = s.Clock;
            Music(s, dt);
        }

        /// <summary>Both parts run together; how close the two are, and how close to falling, decides how much is heard of the drums.</summary>
        void Music(WireState s, float dt)
        {
            if (!musicOn)
            {
                if ((strings.clip = WireSounds.Get(WireNoise.Strings)) == null || (drums.clip = WireSounds.Get(WireNoise.Drums)) == null) return;
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                strings.PlayScheduled(when); drums.PlayScheduled(when);
            }
            float worst = Mathf.Max(s.Walkers[0].Up ? Mathf.Abs(s.Walkers[0].Lean) : 0f, s.Walkers[1].Up ? Mathf.Abs(s.Walkers[1].Lean) : 0f) / Rules.FallAt;
            float want = s.Outcome != 0 || s.Pace <= 0f ? 0f : Mathf.Clamp01(Mathf.InverseLerp(4.5f, 2f, s.Gap) * 0.75f + worst * 0.5f + (s.Clock < 25f ? 0.4f : 0f));
            tense = Mathf.MoveTowards(tense, want, dt * (want > tense ? 1f : 0.25f));
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.8f);
            float v = 0.4f * (1f - 0.6f * duck) * (s.Outcome != 0 ? 0.5f : 1f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            strings.volume = v;
            drums.volume = v * tense;
        }
    }
}
