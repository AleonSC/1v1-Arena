using Tapes.Sim;
using UnityEngine;

namespace Tapes
{
    /// <summary>What whoever sits here hears: what TapesView says there is to hear, the hiss of the tape, and a boombox somewhere in the yard.</summary>
    public sealed class TapesAudio
    {
        readonly AudioSource music, hiss;
        readonly AudioSource[] shots = new AudioSource[14];
        readonly TapesView view;
        int next;
        float duck, band;

        public TapesAudio(TapesView view)
        {
            this.view = view;
            TapesSounds.Prepare();
            music = Source(true); hiss = Source(true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(false);
        }

        AudioSource Source(bool loop)
        {
            var s = view.Camera.gameObject.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        static float Loud(Snd n)
        {
            switch (n)
            {
                case Snd.Step: return 0.20f;
                case Snd.Jump: return 0.28f;
                case Snd.Land: return 0.45f;
                case Snd.Beep: case Snd.Go: case Snd.Tick: return 0.5f;
                case Snd.Bail: case Snd.Letter: return 0.85f;
                case Snd.Win: case Snd.Lose: case Snd.Clean: return 0.7f;
                default: return 0.5f;
            }
        }
        static float Vary(Snd n) => n == Snd.Step ? 0.14f : n >= Snd.Jump && n <= Snd.Flip ? 0.06f : 0f;

        void Shot(Snd n, float volume, float pan)
        {
            var clip = n < Snd.Count ? TapesSounds.Get(n) : null;
            if (clip == null || volume < 0.01f || Time.timeScale <= 0f) return;
            if (n == Snd.Bail || n == Snd.Letter || n == Snd.Win || n == Snd.Lose) duck = 1f;
            var s = shots[next++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume * Loud(n) * Sfx.Volume);
            s.pitch = 1f + Random.Range(-Vary(n), Vary(n));
            s.panStereo = Mathf.Clamp(pan, -0.85f, 0.85f);
            s.Play();
        }

        /// <param name="open">It has begun.</param>
        public void Update(Match g, bool open)
        {
            foreach (var (what, loud, pan) in view.Heard) Shot(what, loud, pan);
            view.Heard.Clear();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            if (music.clip == null && (music.clip = TapesSounds.Get(Snd.Music)) != null) music.Play();
            if (hiss.clip == null && (hiss.clip = TapesSounds.Get(Snd.Hiss)) != null) hiss.Play();
            float dt = Time.unscaledDeltaTime;
            bool copy = g.Phase == Phase.Copy, wind = copy && g.T < -Rules.Ready;
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.8f);
            band = Mathf.MoveTowards(band, g.Over ? 0.08f : !open ? 0.16f : g.Phase == Phase.Record || copy ? 0.24f : 0.14f, dt * 0.25f);
            music.volume = band * Sfx.MusicVolume * (1f - 0.55f * duck) * (Time.timeScale > 0f ? 1f : 0.4f);
            // The boombox plays the tape that is on: a worn one drags
            float want = wind ? 1.7f : copy ? 1f - 0.02f * g.Wear + 0.012f * g.Wear * Mathf.Sin(Time.unscaledTime * 2.3f) : 1f;
            music.pitch = Mathf.MoveTowards(music.pitch, want, dt * 2.5f);
            hiss.volume = (copy ? 0.03f + 0.05f * g.Wear : 0.015f) * Sfx.Volume * (Time.timeScale > 0f ? 1f : 0f);
        }
    }
}
