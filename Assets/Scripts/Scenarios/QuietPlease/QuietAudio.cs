using Quiet.Sim;
using UnityEngine;

namespace Quiet
{
    /// <summary>Everything that can be heard, from where it is, by whoever plays here. There is no music: one has to listen.</summary>
    public sealed class QuietAudio
    {
        readonly AudioSource room;
        readonly AudioSource[] shots = new AudioSource[20];
        readonly int who;
        int nextShot, typed, strikes;
        float heart, stung, strike;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        /// <param name="who">Who listens here, or -1 for somebody who only watches.</param>
        public QuietAudio(GameObject host, int who)
        {
            this.who = who;
            QuietSounds.Prepare();
            room = Source(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        public void Reset() { heart = stung = 0f; strikes = 0; }

        void Shot(int which, float volume, float pan = 0f, float vary = 0.04f)
        {
            var clip = QuietSounds.Get(which);
            if (clip == null || volume < 0.01f || Time.timeScale <= 0f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume * Sfx.Volume);
            s.pitch = 1f + Random.Range(-vary, vary);
            s.panStereo = Mathf.Clamp(pan, -0.9f, 0.9f);
            s.Play();
        }

        public void Happen(Match g, in Quiet.Sim.Event e, QuietView view)
        {
            var me = g.P[Mathf.Max(who, 0)];
            switch (e.Kind)
            {
                case Ev.Noise:
                    if (e.What == Snd.Here && who >= 0 && e.Who != who) return;
                    var off = e.At - me.At;
                    float far = off.magnitude, side = Mathf.Sin((Hall.Turn(off) - view.Yaw) * Mathf.Deg2Rad) * Mathf.Min(1f, far / 2.5f);
                    float loud = Mathf.Min(1f, (e.Loud / 9f + 0.15f) * 1.1f / (1f + Mathf.Pow(far / 4.2f, 1.6f)));
                    Shot((int)e.What, e.What == Snd.Here ? loud * 1.3f : loud, side, Sounds.Thrown(e.What) ? 0.01f : 0.05f);
                    break;
                case Ev.Heard:
                    if ((e.N & 1) != 0 && e.Who == who && who >= 0 && stung <= 0f) { stung = 5f; Shot((int)QuietNoise.Sting, 0.45f, 0f, 0f); }
                    break;
                case Ev.Over:
                    if (e.N == 1) { strikes = 3; strike = 0f; }
                    else if (e.Who == who || who < 0) Shot((int)Snd.Ding, 0.6f, 0f, 0f);
                    else Shot((int)QuietNoise.Sting, 0.5f, 0f, 0f);
                    break;
            }
        }

        /// <param name="open">It has begun.</param>
        public void Update(Match g, QuietHud hud, bool open)
        {
            QuietSounds.Collect();
            float dt = Time.deltaTime;
            if (room.clip == null && (room.clip = QuietSounds.Get((int)QuietNoise.Room)) != null) room.Play();
            room.volume = Mathf.Lerp(room.volume, (Time.timeScale > 0f ? Sfx.Volume : 0f) * 0.22f, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));
            stung -= dt; heart -= dt;
            if (strikes > 0 && (strike -= dt) <= 0f) { strikes--; strike = 1.1f; Shot((int)QuietNoise.Dong, 0.85f, 0f, 0f); }
            if (typed != hud.Typed) { typed = hud.Typed; if (typed % 2 == 0) Shot((int)QuietNoise.Type, 0.16f, 0.5f, 0.12f); }
            if (!open || g.Over || who < 0) return;
            float near = (g.Her.At - g.P[who].At).magnitude;
            if (near < 6f && g.P[who].Out <= 0f && heart <= 0f) { heart = 0.45f + near * 0.11f; Shot((int)QuietNoise.Heart, 0.8f * (1f - near / 6.5f), 0f, 0f); }
        }
    }
}
