using Rabbit.Sim;
using UnityEngine;

namespace Rabbit
{
    /// <summary>
    /// The sound of falling: the wind, a watch, whatever goes past, and a waltz from a music box. All of it hurries, the deeper it gets.
    /// </summary>
    public sealed class RabbitAudio
    {
        readonly AudioSource wind;
        readonly AudioSource[] music = new AudioSource[2], shots = new AudioSource[12];
        readonly int who;
        int nextShot, passed, ticks;
        float beat, duck, band;
        bool playing;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        /// <param name="who">Who listens here, or -1 for somebody who only watches.</param>
        public RabbitAudio(GameObject host, int who)
        {
            this.who = who;
            RabbitSounds.Prepare();
            wind = Source(host, true);
            for (int i = 0; i < 2; i++) music[i] = Source(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        public void Reset() { passed = -1; beat = duck = 0f; }

        void Shot(RabbitNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = RabbitSounds.Get(n);
            if (clip == null || volume < 0.01f || Time.timeScale <= 0f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume * Sfx.Volume);
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = Mathf.Clamp(pan, -0.8f, 0.8f);
            s.Play();
        }

        public void Happen(Tumble f, in Moment m)
        {
            bool mine = who < 0 || m.Who == who;
            float pan = who < 0 ? m.At.x * 0.05f : (m.At.x - f.P[who].At.x) * 0.06f;
            switch (m.Kind)
            {
                case Happening.Hit: Shot(RabbitNoise.Crash, mine ? 0.95f : 0.45f, pan, mine ? 1f : 1.1f); if (mine) duck = 1f; break;
                case Happening.Bump: Shot(RabbitNoise.Bump, Mathf.Clamp01(0.35f + m.What * 0.025f), pan); break;
                case Happening.Out: Shot(RabbitNoise.Slide, 0.7f, pan, 1f, 0f); Shot(RabbitNoise.Chime, 0.6f, 0f, 1f, 0f); duck = 1f; break;
            }
        }

        /// <param name="open">It has begun. ready: or is about to.</param>
        public void Update(Tumble f, bool ready, bool open, float dt)
        {
            RabbitSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            float hard = Rules.Hard(f.Depth), master = Time.timeScale > 0f ? Sfx.Volume : 0f;
            if (wind.clip == null && (wind.clip = RabbitSounds.Get(RabbitNoise.Wind)) != null) wind.Play();
            wind.volume = Mathf.Lerp(wind.volume, ready ? master * (0.14f + 0.30f * hard) : 0f, 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime));
            wind.pitch = 0.85f + 0.55f * hard;

            if (open)
            {
                // Something has gone past: louder, the nearer it was
                int me = Mathf.Max(who, 0);
                for (int i = 0; i < f.Count; i++)
                {
                    ref var w = ref f.Walls[i];
                    if (w.Number <= passed || w.Depth > f.Depth) continue;
                    passed = w.Number;
                    float room = f.P[me].Hearts > 0 ? w.Room(f.P[me].At, f.Time) : 3f;
                    Shot(RabbitNoise.Pass, Mathf.Lerp(0.62f, 0.26f, (room - 0.5f) / 2.5f), 0f, 0.85f + 0.5f * hard, 0.08f);
                }
                // The watch: twice a second at the top, and it runs away with him
                if (!f.Over && (beat += dt * (2f + 3f * hard)) >= 1f) { beat -= 1f; Shot((ticks++ & 1) == 0 ? RabbitNoise.Tick : RabbitNoise.Tock, 0.22f, who == 0 ? 0.25f : 0f, 1f, 0f); }
            }
            Music(f, open, hard);
        }

        void Music(Tumble f, bool open, float hard)
        {
            if (!playing)
            {
                for (int i = 0; i < 2; i++) if (music[i].clip == null && (music[i].clip = RabbitSounds.Get(RabbitNoise.Box + i)) == null) return;
                double at = AudioSettings.dspTime + 0.1; // both at the very same moment, and never again
                foreach (var m in music) m.PlayScheduled(at);
                playing = true;
            }
            duck = Mathf.MoveTowards(duck, 0f, Time.unscaledDeltaTime * 0.8f);
            band = Mathf.MoveTowards(band, open && !f.Over ? 0.40f : 0f, Time.unscaledDeltaTime * 0.3f);
            float all = Sfx.MusicVolume * (1f - 0.55f * duck) * (Time.timeScale > 0f ? 1f : 0.4f), hurry = open ? 1f + 0.22f * hard : 1f;
            for (int i = 0; i < 2; i++) { music[i].volume = (i == 0 ? 0.36f : band) * all; music[i].pitch = Mathf.MoveTowards(music[i].pitch, hurry, Time.unscaledDeltaTime * 0.2f); }
        }
    }
}
