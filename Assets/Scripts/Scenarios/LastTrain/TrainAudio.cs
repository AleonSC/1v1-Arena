using Train.Sim;
using UnityEngine;

namespace Train
{
    /// <summary>The sound of the ride and the fight. Each machine makes its own from the state. On one screen, what a player does is heard on their side of it.</summary>
    public sealed class TrainAudio
    {
        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly AudioSource guitar, drums, rails, wind, roar;
        readonly AudioSource[] shots = new AudioSource[16];
        int nextShot, turn, stepped;
        bool musicOn, called;
        float tense, duck, lastLeft = 99f, lastClock = 99f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public TrainAudio(GameObject host)
        {
            TrainSounds.Prepare();
            guitar = Source(host, true); drums = Source(host, true); rails = Source(host, true); wind = Source(host, true); roar = Source(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        static float Side(int who) => who == 0 ? -0.35f : 0.35f;
        /// <summary>Whether what somebody does while they plan may be heard here: on one screen, or by whoever does it.</summary>
        static bool Mine(int who) => GameManager.LocalPlayer < 0 || GameManager.LocalPlayer == who;

        void Shot(TrainNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = TrainSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        /// <summary>One of two that are the same thing.</summary>
        TrainNoise Any(TrainNoise first) => first + turn++ % 2;

        public void React(TrainState s, Moment m)
        {
            float pan = Side(m.Who), voice = m.Who == 0 ? 0.96f : 1.08f;
            switch (m.Kind)
            {
                case Happening.Pick: if (Mine(m.Who)) Shot(TrainNoise.Card, 0.55f, pan); break;
                case Happening.Locked: Shot(TrainNoise.Lock, Mine(m.Who) ? 0.6f : 0.35f, pan, 1f, 0f); break;
                case Happening.Refused: if (Mine(m.Who)) Shot(TrainNoise.No, 0.5f, pan, 1f, 0f); break;
                case Happening.Show: Shot(TrainNoise.Sting, 0.7f, 0f, 1f, 0f); break;
                case Happening.Beat: Shot(TrainNoise.Card, 0.5f, 0f, 0.85f); break;
                case Happening.Shot:
                    Shot(Any(TrainNoise.Shot1), 0.95f, pan * 0.7f);
                    if (s.Showing) { var b = s.Beats[s.Beat(out _)]; if (!b.Met && b.Hurt(1 - m.Who) == Hurt.None) Shot(TrainNoise.Zip, 0.55f, -pan); }
                    duck = Mathf.Max(duck, 0.6f);
                    break;
                case Happening.Met: Shot(TrainNoise.Ping, 0.8f); break;
                case Happening.Click: Shot(TrainNoise.Click, 0.75f, pan); break;
                case Happening.Load: Shot(TrainNoise.Load, 0.6f, pan); break;
                case Happening.Drop: Shot(TrainNoise.Knee, 0.5f, pan); break;
                case Happening.Hop: case Happening.Step: Shot(Any(TrainNoise.Step1), 0.45f, pan); if (m.Kind == Happening.Step) Shot(TrainNoise.Slide, 0.4f, pan, 0.95f); break;
                case Happening.Land: Shot(TrainNoise.Knee, s.Stage == Stage.Shift ? 0.75f : 0.45f, pan); break;
                case Happening.Leap: Shot(Any(TrainNoise.Step1), 0.5f, pan); break;
                case Happening.Clash: Shot(TrainNoise.Clash, 0.9f); duck = Mathf.Max(duck, 0.4f); break;
                case Happening.Hurt:
                    if ((Hurt)m.What == Hurt.Kicked) Shot(Any(TrainNoise.Boot1), 0.95f, pan * 0.6f);
                    else if ((Hurt)m.What == Hurt.Struck) Shot(TrainNoise.Crack, 0.9f, pan * 0.6f);
                    Shot(Any(TrainNoise.Grunt1), 0.6f, pan, voice);
                    duck = Mathf.Max(duck, 0.5f);
                    break;
                case Happening.Uncouple: Shot(TrainNoise.Clank, 0.9f, 0f, 1f, 0f); Shot(TrainNoise.Whistle, 0.4f, 0.2f, 1f, 0f); break;
                case Happening.NextHit: Shot(TrainNoise.Whistle, 0.5f, 0.2f, 0.94f, 0f); break;
                case Happening.Over: if (s.Board.Hearts(m.Who) <= 0) Shot(TrainNoise.Yell, 0.7f, pan, voice, 0.02f); Shot(TrainNoise.Sting, 0.8f, 0f, 0.75f, 0f); duck = 1f; break;
            }
        }

        /// <summary>Keeps a loop going as loud as this, once it's there.</summary>
        static void Keep(AudioSource s, TrainNoise n, float volume, float pitch = 1f)
        {
            if (s.clip == null && (s.clip = TrainSounds.Get(n)) == null) return;
            bool heard = volume > 0.003f;
            s.volume = Mathf.Clamp01(volume); s.pitch = pitch;
            if (heard == s.isPlaying) return;
            if (heard) s.Play(); else s.Pause();
        }

        /// <summary>dark: how far they are in the tunnel, 0 to 1.</summary>
        public void Update(TrainState s, float dark, float dt)
        {
            TrainSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            bool still = s.Pace <= 0f;
            float master = Time.timeScale > 0f ? Sfx.Volume : 0f, slow = Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(Time.timeScale));
            Keep(rails, TrainNoise.Rails, 0.30f * master, slow);
            Keep(wind, TrainNoise.Wind, 0.16f * (1f - 0.7f * dark) * master, slow);
            Keep(roar, TrainNoise.Roar, 0.55f * dark * master, slow);

            // The engine calls out before every tunnel.
            float until = s.UntilTunnel;
            if (until > 4f) called = false;
            else if (until > 0f && until < 1.6f && !called && !still) { called = true; Shot(TrainNoise.Whistle, 0.45f, 0.25f, 1f, 0.01f); }

            // Their steps as they run on to the next carriage.
            if (s.Stage == Stage.Shift && !still)
            {
                int step = Mathf.FloorToInt(s.Since * 5.4f);
                if (step != stepped && s.Since > 0.5f && s.Since < 2.9f) Shot(Any(TrainNoise.Step1), 0.32f, Side(step % 2));
                stepped = step;
            }

            // Three, two, one.
            float left = s.Stage == Stage.Plan ? s.PlanTime - s.Since : 99f;
            int me = GameManager.LocalPlayer;
            bool waiting = me < 0 ? s.Picked[0] < Rules.Beats || s.Picked[1] < Rules.Beats : s.Picked[me] < Rules.Beats;
            if (left < 3f && left > 0f && waiting && !still && Mathf.CeilToInt(left) != Mathf.CeilToInt(lastLeft)) Shot(TrainNoise.Tick, 0.7f, 0f, left < 1f ? 1.3f : 1f, 0f);
            lastLeft = left;
            if (s.Clock < 10f && !still && s.Outcome == 0 && s.Clock > 0f && Mathf.CeilToInt(s.Clock) != Mathf.CeilToInt(lastClock)) Shot(TrainNoise.Tick, 0.4f, 0f, 0.8f, 0f);
            lastClock = s.Clock;
            Music(s, dt);
        }

        /// <summary>Both parts run together; the drums come in when a turn plays out.</summary>
        void Music(TrainState s, float dt)
        {
            if (!musicOn)
            {
                if ((guitar.clip = TrainSounds.Get(TrainNoise.Guitar)) == null || (drums.clip = TrainSounds.Get(TrainNoise.Drums)) == null) return;
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                guitar.PlayScheduled(when); drums.PlayScheduled(when);
            }
            float want = s.Outcome != 0 || s.Pace <= 0f ? 0f : s.Stage != Stage.Plan ? 1f : s.NextHit || s.Clock < 25f ? 0.6f : 0.25f;
            tense = Mathf.MoveTowards(tense, want, dt * (want > tense ? 2.5f : 0.6f));
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.8f);
            float v = 0.42f * (1f - 0.6f * duck) * (s.Outcome != 0 ? 0.5f : 1f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            guitar.volume = v;
            drums.volume = v * tense * 0.9f;
        }
    }
}
