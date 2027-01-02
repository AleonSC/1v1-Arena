using Hang.Sim;
using UnityEngine;

namespace Hang
{
    /// <summary>The sound of the night: rain, wind in the ears, lines, blows, and a trio in a cellar somewhere.</summary>
    public sealed class HangAudio
    {
        readonly AudioSource rain, wind;
        readonly AudioSource[] music = new AudioSource[2], shots = new AudioSource[14];
        readonly int who;
        int nextShot;
        float duck, horn;
        bool playing;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        /// <param name="who">Who listens here, or -1 for somebody who only watches.</param>
        public HangAudio(GameObject host, int who)
        {
            this.who = who;
            HangSounds.Prepare();
            rain = Source(host, true); wind = Source(host, true);
            for (int i = 0; i < 2; i++) music[i] = Source(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        public void Reset() => duck = 0f;

        void Shot(HangNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = HangSounds.Get(n);
            if (clip == null || volume < 0.01f || Time.timeScale <= 0f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume * Sfx.Volume);
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = Mathf.Clamp(pan, -0.8f, 0.8f);
            s.Play();
        }

        public void Happen(Chase g, in Moment m)
        {
            int me = Mathf.Max(who, 0);
            bool mine = who < 0 || m.Who == who;
            var off = m.At - g.P[me].At;
            float near = mine ? 1f : 0.6f / (1f + off.magnitude * 0.03f), pan = off.x * 0.04f;
            switch (m.Kind)
            {
                case Ev.Throw: Shot(HangNoise.Throw, 0.55f * near, pan, m.Who == 0 ? 1.08f : 0.94f); break;
                case Ev.Let: Shot(HangNoise.Swish, 0.3f * near, pan, 1.15f); break;
                case Ev.Snap: Shot(HangNoise.Snap, 0.8f * near, pan); break;
                case Ev.Wind: Shot(HangNoise.Swish, 0.6f * near, pan, 0.85f); break;
                case Ev.Shoot: Shot(HangNoise.Whip, 0.7f * near, pan); break;
                case Ev.Dodge: Shot(HangNoise.Swish, 0.5f * near, pan, 1.3f); break;
                case Ev.Hit: Shot(HangNoise.Kick, 0.95f, pan * 0.5f); duck = 0.7f; break;
                case Ev.Yank: Shot(HangNoise.Tug, 0.85f, pan * 0.5f); duck = 0.4f; break;
                case Ev.Read: Shot(HangNoise.Slow, 0.8f, 0f, 1f, 0f); duck = 1f; break;
                case Ev.Wall: Shot(HangNoise.Wall, 0.45f * near, pan); break;
                case Ev.Fall: Shot(HangNoise.Crash, 0.95f, pan * 0.5f, 1f, 0f); Shot(HangNoise.Sting, 0.8f, 0f, 1f, 0f); duck = 1.6f; break;
            }
        }

        /// <param name="open">It has begun. ready: or is about to.</param>
        public void Update(Chase g, bool ready, bool open)
        {
            HangSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            float master = Time.timeScale > 0f ? Sfx.Volume : 0f, dt = Time.unscaledDeltaTime, k = 1f - Mathf.Exp(-5f * dt);
            float fast = open && !g.Over ? Mathf.Clamp01((g.P[Mathf.Max(who, 0)].Speed.magnitude - 18f) / 22f) : 0f;
            if (rain.clip == null && (rain.clip = HangSounds.Get(HangNoise.Rain)) != null) rain.Play();
            if (wind.clip == null && (wind.clip = HangSounds.Get(HangNoise.Wind)) != null) wind.Play();
            rain.volume = Mathf.Lerp(rain.volume, master * 0.26f, k);
            wind.volume = Mathf.Lerp(wind.volume, ready ? master * (0.05f + 0.34f * fast) : 0f, k);
            wind.pitch = Mathf.Lerp(wind.pitch, (0.8f + 0.55f * fast) * (g.Pace > 0f ? Mathf.Lerp(0.6f, 1f, g.Pace) : 0.6f), k);

            if (!playing)
            {
                for (int i = 0; i < 2; i++) if (music[i].clip == null && (music[i].clip = HangSounds.Get(HangNoise.Bass + i)) == null) return;
                double at = AudioSettings.dspTime + 0.1; // both at the very same moment, and never again
                foreach (var m in music) m.PlayScheduled(at);
                playing = true;
            }
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.8f);
            horn = Mathf.MoveTowards(horn, open && !g.Over ? 0.30f : 0f, dt * 0.3f);
            float all = Sfx.MusicVolume * (1f - 0.6f * Mathf.Clamp01(duck)) * (Time.timeScale > 0f ? 1f : 0.4f);
            music[0].volume = 0.42f * all; music[1].volume = horn * all;
        }
    }
}
