using Push.Sim;
using UnityEngine;

namespace Push
{
    /// <summary>
    /// What you hear. Coins against coins are far too many to be heard one by one: the pile says how hard it is being knocked about
    /// and how much of it slides, and that picks the sounds. The rest comes from what happens.
    /// </summary>
    public sealed class PushAudio
    {
        readonly AudioSource[] once = new AudioSource[18];
        readonly AudioSource slide, hum, roll, room;
        readonly PushMusic music;
        int next;
        float clink, bonk, dings, speed = 1f, wait;
        bool came, over;
        Noise won;

        public float Beat => music.Beat;

        public PushAudio(GameObject host)
        {
            AudioSource New(bool loop) { var s = host.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; if (loop) s.volume = 0f; return s; }
            for (int i = 0; i < once.Length; i++) once[i] = New(false);
            slide = New(true); hum = New(true); roll = New(true); room = New(true);
            music = new PushMusic(host);
            PushSounds.Prepare();
        }

        /// <summary>On which side something at this end is heard: with both players at one screen, on their half of it.</summary>
        static float Side(int who, float x)
        {
            var part = GameManager.ViewportFor(who);
            if (part.HasValue && part.Value.width < 0.9f) return who == 0 ? -0.4f : 0.4f;
            bool blue = GameManager.ViewportFor(1).HasValue && !GameManager.ViewportFor(0).HasValue;
            return Mathf.Clamp(x / Rules.HalfWide, -1f, 1f) * (blue ? -0.6f : 0.6f);
        }

        void Say(Noise what, float volume, float pitch = 1f, float side = 0f)
        {
            var clip = PushSounds.Get(what);
            if (clip == null || volume * Sfx.Volume < 0.01f) return;
            var s = once[next];
            next = (next + 1) % once.Length;
            s.Stop();
            s.clip = clip; s.volume = Mathf.Clamp01(volume) * Sfx.Volume; s.pitch = pitch * Mathf.Lerp(0.6f, 1f, speed); s.panStereo = side;
            s.Play();
        }

        public void Happen(Scene s, Sim.Event e)
        {
            int who = Mathf.Clamp(e.Who, 0, 1);
            float side = Side(who, e.At.x), own = who == 0 ? 1f : 1.06f;
            // Only for the one it is about, on whichever screen they have
            void Tell(Noise what, float volume, float pitch = 1f) { if (GameManager.ViewportFor(who).HasValue) Say(what, volume, pitch, side); }
            switch (e.Kind)
            {
                case Ev.Shot: Say(Noise.Shot, GameManager.ViewportFor(who).HasValue ? 0.42f : 0.20f, Random.Range(0.94f, 1.08f) * own, side); break;
                case Ev.Ram: Say(Noise.Ram, 0.8f, own, side); break;
                case Ev.Thud:
                    bool blocked = s.Sides[1 - who].GateUp > 0.4f && Mathf.Abs(s.Sides[1 - who].GateZ - e.At.z) < 2.2f;
                    Say(blocked ? Noise.Block : Noise.Thud, blocked ? 0.95f : 0.8f, own, side);
                    break;
                case Ev.Clang: Say(Noise.Clang, 1f, own, side * 0.5f); break;
                case Ev.Gate: Say(Noise.Gate, 0.85f, own, side); break;
                case Ev.Smash: Say(Noise.Smash, 1f, own, side); break;
                case Ev.Magnet: Say(Noise.Magnet, 0.7f, own, side); break;
                case Ev.Tilt: Say(Noise.Tilt, 0.85f, own, side); break;
                case Ev.Big: Say(Noise.Shot, 0.9f, 0.45f, side); Say(Noise.Thud, 0.6f, 1.25f, side); break;
                case Ev.Flat: Say(Noise.Flat, 0.8f, 1f, Side(who, e.At.x)); break;
                case Ev.Empty: case Ev.NotYet: Tell(Noise.No, 0.5f, e.Kind == Ev.Empty ? 0.8f : 1f); break;
                case Ev.Rush: Say(Noise.Rush, 0.85f); break;
                case Ev.Edge: Say(Noise.Edge, 0.6f); break;
                case Ev.Won:
                    if (Mathf.Abs(e.At.z) > Rules.HalfLong - 1f) Say(Noise.Fall, 1f);
                    else Say(Noise.Clang, 0.7f);
                    break;
            }
        }

        /// <summary>The nth coin in a row that fell into somebody's tray: a step up each time.</summary>
        public void Caught(int who, int n)
        {
            if (!GameManager.ViewportFor(who).HasValue || dings > 0f) return;
            dings = 0.045f;
            int[] scale = { 0, 2, 4, 7, 9 };
            int k = Mathf.Min(n, 15) - 1;
            Say(Noise.Tray, 0.45f, Mathf.Pow(2f, (scale[k % 5] + 12 * (k / 5)) / 24f), Side(who, 0f));
        }

        public void Draw(Scene s, bool started, float dt)
        {
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            if (!came && PushSounds.Get(Noise.Come) != null) { came = true; if (!started) Say(Noise.Come, 0.7f); }
            // How fast time goes, as heard
            speed = Mathf.MoveTowards(speed, real > 0f ? Mathf.Clamp01(dt / Mathf.Max(real, 0.001f)) : 1f, real * 5f);
            bool still = Time.timeScale <= 0f;
            if (still) for (int i = 0; i < once.Length; i++) if (once[i].isPlaying) once[i].volume = Mathf.MoveTowards(once[i].volume, 0f, real);
            music.Draw(s.Rushed, !started || s.Over, speed, real);
            if (s.Over && !over && s.Winner >= 0)
            {
                over = true;
                bool lost = GameManager.ViewportFor(1 - s.Winner).HasValue && !GameManager.ViewportFor(s.Winner).HasValue;
                won = lost ? Noise.Lose : Noise.Win; wait = 1.3f;
            }
            if (!s.Over) over = false;
            if (wait > 0f && (wait -= real) <= 0f) Say(won, 0.8f);

            dings -= dt; clink -= dt; bonk -= dt;
            if (!still && s.Clink > 5f && clink <= 0f)
            {
                float hard = Mathf.Clamp01(Mathf.Sqrt(s.Clink / 260f));
                clink = Mathf.Lerp(0.09f, 0.032f, hard) * Random.Range(0.7f, 1.4f);
                Say(Noise.Clink1 + Random.Range(0, 4), 0.10f + 0.42f * hard, Random.Range(0.86f, 1.16f), Random.Range(-0.4f, 0.4f));
            }
            if (!still && s.Hit > 9f && bonk <= 0f) { bonk = 0.16f; Say(Noise.Bonk, Mathf.Clamp01(s.Hit / 40f) * 0.7f, Random.Range(0.95f, 1.08f)); }

            bool pulls = false, rolls = false;
            for (int p = 0; p < 2; p++) if (s.Sides[p].Magnet >= 0f && !s.Over) pulls = true;
            for (int i = 1; i < s.Count; i++) if (s.What[i] == Scene.Is.Big && s.Speed[i] > 3f) rolls = true;
            float up = still ? 0f : Sfx.Volume;
            Loop(slide, Noise.Slide, up * Mathf.Clamp01((s.Slide - 15f) / 550f) * 0.55f, Mathf.Lerp(0.55f, 1f, speed) * Mathf.Lerp(0.85f, 1.12f, Mathf.Clamp01(s.Slide / 700f)), real);
            Loop(hum, Noise.Hum, up * (pulls ? 0.5f : 0f), Mathf.Lerp(0.6f, 1f, speed), real);
            Loop(roll, Noise.Roll, up * (rolls ? 0.7f : 0f), Mathf.Lerp(0.6f, 1f, speed), real);
            Loop(room, Noise.Room, up * 0.16f, 1f, real);
        }

        static void Loop(AudioSource s, Noise what, float volume, float pitch, float dt)
        {
            if (s.clip == null)
            {
                s.clip = PushSounds.Get(what);
                if (s.clip == null) return;
                s.Play();
            }
            s.volume = Mathf.MoveTowards(s.volume, volume, dt * 5f);
            s.pitch = pitch;
        }
    }
}
