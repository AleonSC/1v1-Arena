using Spy.Sim;
using UnityEngine;

namespace Spy
{
    /// <summary>What is to be heard. Each machine makes its own from what changes in the game. On split screen each side has its own speaker.</summary>
    public sealed class SpyAudio
    {
        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly AudioSource music;
        readonly AudioSource[] shots = new AudioSource[10];
        int next;
        float duck;
        bool ringing;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public SpyAudio(GameObject host)
        {
            SpySounds.Prepare();
            music = Source(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        static bool Shared => GameManager.ViewportFor(0).HasValue && GameManager.ViewportFor(1).HasValue;
        static float Side(int player) => Shared ? player == 0 ? -0.35f : 0.35f : 0f;

        void Shot(SpyNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.03f)
        {
            var clip = SpySounds.Get(n);
            if (clip == null) return;
            var s = shots[next++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        /// <summary>A card is turned over: a little higher each time.</summary>
        public void Turn(int nth) => Shot(SpyNoise.Card, 0.6f, 0f, 1f + 0.035f * nth);
        public void Tap(int player) => Shot(SpyNoise.Tap, 0.5f, Side(player));

        /// <summary>The nth of whoever found it. Somebody else's sounds like one.</summary>
        public void Found(int player, int nth)
        {
            bool own = GameManager.ViewportFor(player).HasValue;
            Shot(SpyNoise.Stamp, 0.9f, Side(player));
            Shot(own ? SpyNoise.Found : SpyNoise.Taken, own ? 0.75f : 0.65f, Side(player), own ? Mathf.Pow(2f, (nth - 1) * 2f / 12f) : 1f, 0f);
            duck = 0.6f;
        }

        public void Wrong(int player) { if (GameManager.ViewportFor(player).HasValue) Shot(SpyNoise.Blot, 0.8f, Side(player)); }

        public void Tick(Hunt hunt, bool open, float dt)
        {
            SpySounds.Collect();
            if (music.clip == null) music.clip = SpySounds.Get(SpyNoise.Music);
            if (music.clip != null && !music.isPlaying) music.Play();
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.8f);
            float loud = (open ? 0.42f : 0.30f) * (1f - 0.55f * duck) * (Time.timeScale > 0f ? 1f : MusicPaused);
            music.volume = loud * Sfx.MusicVolume;
            music.pitch = Mathf.MoveTowards(music.pitch, hunt.Sudden || hunt.TimeLeft < 20f && open ? 1.12f : 1f, Time.unscaledDeltaTime * 0.1f);

            bool now = open && hunt.Hinted >= 0;
            if (now && !ringing) Shot(SpyNoise.Ring, 0.6f, 0f, 1f, 0f);
            ringing = now;
        }
    }
}
