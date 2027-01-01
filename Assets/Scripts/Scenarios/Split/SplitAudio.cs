using UnityEngine;

namespace Split
{
    /// <summary>Plays what the picture asks for. Every machine makes its own sounds.</summary>
    public sealed class SplitAudio
    {
        readonly AudioSource[] shots = new AudioSource[14];
        readonly AudioSource hearth;
        readonly float[] last = new float[(int)Snd.Count];
        int next;

        public SplitAudio(GameObject host)
        {
            SplitSounds.Prepare();
            AudioSource Add()
            {
                var s = host.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f;
                return s;
            }
            for (int i = 0; i < shots.Length; i++) shots[i] = Add();
            hearth = Add();
            hearth.loop = true;
        }

        static float Loud(Snd n) => n switch
        {
            Snd.Step => 0.16f, Snd.Whiff => 0.24f, Snd.Squeak => 0.22f, Snd.Creak => 0.26f, Snd.Tok => 0.28f, Snd.Scream => 0.32f, Snd.Stomp => 0.36f, Snd.Coin => 0.38f,
            Snd.Hit => 0.65f, Snd.Win => 0.65f, Snd.Roar => 0.8f, Snd.Boom => 1f, _ => 0.45f,
        };

        public void Play(Snd n, float high)
        {
            var clip = SplitSounds.Get(n);
            if (clip == null || Time.unscaledTime - last[(int)n] < 0.03f) return;
            last[(int)n] = Time.unscaledTime;
            var s = shots[next++ % shots.Length];
            s.clip = clip;
            s.volume = Loud(n) * Sfx.Volume;
            s.pitch = high;
            s.Play();
        }

        public void Update(bool inside)
        {
            if (hearth.clip == null) hearth.clip = SplitSounds.Get(Snd.Hearth);
            if (hearth.clip == null) return;
            float to = inside && Time.timeScale > 0f ? 0.22f * Sfx.Volume : 0f;
            hearth.volume = Mathf.MoveTowards(hearth.volume, to, Time.unscaledDeltaTime * 0.5f);
            if (hearth.volume > 0.001f && !hearth.isPlaying) hearth.Play();
            else if (hearth.volume <= 0.001f && hearth.isPlaying) hearth.Pause();
        }
    }
}
