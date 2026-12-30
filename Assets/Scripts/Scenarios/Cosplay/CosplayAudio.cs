using Cosplay.Sim;
using UnityEngine;

namespace Cosplay
{
    /// <summary>What is to be heard. Each machine makes its own from what changes in the game.</summary>
    public sealed class CosplayAudio
    {
        const float Paused = 0.4f; // the hall goes on, quieter, while the game is paused

        readonly AudioSource music, crowd;
        readonly AudioSource[] shots = new AudioSource[8];
        int next, called = -1, dinged = 10;
        float duck, stepped;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public CosplayAudio(GameObject host)
        {
            CosplaySounds.Prepare();
            music = Source(host, true); crowd = Source(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        void Shot(CosplayNoise n, float volume, float pitch = 1f, float vary = 0.02f)
        {
            var clip = CosplaySounds.Get(n);
            if (clip == null) return;
            var s = shots[next++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.Play();
        }

        /// <summary>The phone here took a photo.</summary>
        public void Snapped(Photo what)
        {
            Shot(CosplayNoise.Shutter, 0.8f);
            if (what == Photo.Wrong) Shot(CosplayNoise.Wrong, 0.6f, 1f, 0f);
        }

        /// <summary>Somebody on the list was photographed: the nth of whoever did it.</summary>
        public void Found(bool here, int nth)
        {
            Shot(here ? CosplayNoise.Found : CosplayNoise.Taken, here ? 0.75f : 0.6f, here ? Mathf.Pow(2f, (nth - 1) * 2f / 12f) : 1f, 0f);
            duck = 0.7f;
        }

        /// <summary>The zoom has moved on by a notch.</summary>
        public void Zoomed(float zoom) { if (Time.unscaledTime - stepped < 0.04f) return; stepped = Time.unscaledTime; Shot(CosplayNoise.Tick, 0.22f, 0.8f + 0.05f * zoom); }

        /// <summary>Somebody came into the middle of the picture.</summary>
        public void Focused() => Shot(CosplayNoise.Focus, 0.16f, 1f, 0f);

        public void Tick(Shoot shoot, bool open, float dt)
        {
            CosplaySounds.Collect();
            if (music.clip == null) music.clip = CosplaySounds.Get(CosplayNoise.Music);
            if (crowd.clip == null) crowd.clip = CosplaySounds.Get(CosplayNoise.Crowd);
            if (music.clip != null && !music.isPlaying) music.Play();
            if (crowd.clip != null && !crowd.isPlaying) crowd.Play();
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.7f);
            float still = Time.timeScale > 0f ? 1f : Paused;
            music.volume = (open ? 0.34f : 0.26f) * (1f - 0.5f * duck) * still * Sfx.MusicVolume;
            crowd.volume = 0.42f * (1f + 0.3f * duck) * still * Sfx.Volume;
            music.pitch = Mathf.MoveTowards(music.pitch, shoot.Sudden || shoot.TimeLeft < 20f && open ? 1.10f : 1f, Time.unscaledDeltaTime * 0.1f);

            int now = open ? shoot.Called : -1;
            if (now >= 0 && called < 0) { Shot(CosplayNoise.Chime, 0.55f, 1f, 0f); duck = 0.8f; }
            called = now;
            int left = Mathf.CeilToInt(shoot.TimeLeft);
            if (open && !shoot.Over && left < dinged && left > 0 && left <= 5) Shot(CosplayNoise.Focus, 0.4f, 0.75f, 0f);
            dinged = left;
        }
    }
}
