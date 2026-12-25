using Quiz.Sim;
using UnityEngine;

namespace Quiz
{
    /// <summary>
    /// The sound of the show. Each machine makes its own from the state. What one of the two does comes from the side they stand on.
    /// </summary>
    public sealed class QuizAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly QuizNoise noise;

            public Loop(GameObject host, QuizNoise noise) { this.noise = noise; source = Source(host, true); }

            public void Set(float volume, float pitch = 1f)
            {
                bool heard = volume > 0.003f && (source.clip != null || (source.clip = QuizSounds.Get(noise)) != null);
                if (heard) { source.volume = Mathf.Clamp01(volume); source.pitch = pitch; }
                if (heard == source.isPlaying) return;
                if (heard) source.Play(); else source.Pause();
            }
        }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop music, think, goo, crowd;
        readonly AudioSource[] shots = new AudioSource[20];
        readonly int[] dials = new int[2];
        readonly float[] clicked = new float[2];
        int nextShot, letter = -1, answers, seconds, round = -1;
        float band, clock, said, duck, before;
        Phase phase = Phase.Ready;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public QuizAudio(GameObject host)
        {
            QuizSounds.Prepare();
            music = new Loop(host, QuizNoise.Music); think = new Loop(host, QuizNoise.Think); goo = new Loop(host, QuizNoise.Goo); crowd = new Loop(host, QuizNoise.Crowd);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        static float Pan(int who) => who == 0 ? -0.4f : who == 1 ? 0.4f : 0f;

        void Shot(QuizNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.03f)
        {
            var clip = QuizSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        public void Plip(float side) => Shot(QuizNoise.Plip, 0.5f, side * 0.4f, 1f, 0.12f);
        public void Splash(float side) { Shot(QuizNoise.Splash, 1f, side * 0.3f, 1f, 0f); Shot(QuizNoise.Laugh, 0.75f); duck = 1f; }

        public void React(QuizState s, Moment m)
        {
            float pan = Pan(m.Who);
            switch (m.Kind)
            {
                case Happening.Card: Shot(QuizNoise.Card, 0.7f, 0f, 1f, 0f); break;
                case Happening.Buzzed: Shot(m.Who == 0 ? QuizNoise.Buzz : QuizNoise.Buzz2, 0.5f, pan, 1f, 0f); break;
                case Happening.Dared: Shot(QuizNoise.Dare, 0.95f, 0f, 1f, 0f); Shot(QuizNoise.Ooh, 0.7f); break;
                case Happening.Picked: Shot(QuizNoise.Pick, 0.7f, pan, m.Who == 0 ? 1f : 1.12f, 0f); break;
                case Happening.Everyone: Shot(QuizNoise.Huh, 0.36f, 0f, 1f, 0f); break;
                case Happening.Right: Shot(QuizNoise.Right, 0.8f, pan * 0.5f, 1f, 0f); Shot(QuizNoise.Clap, 0.6f); break;
                case Happening.Wrong: Shot(QuizNoise.Wrong, 0.42f, pan * 0.5f, 1f, 0f); if (s.Turn >= 0) Shot(QuizNoise.Ooh, 0.5f, 0f, 0.9f); break;
                case Happening.Bolt: Shot(QuizNoise.Bolt, 0.85f, pan, 1.12f - 0.04f * (Rules.Bolts - m.What)); break;
                case Happening.Bullseye: Shot(QuizNoise.Screw, 0.7f, pan); Shot(QuizNoise.Bell, 0.7f, pan, 1f, 0f); Shot(QuizNoise.Cheer, 0.6f); break;
                case Happening.DeadHeat: Shot(QuizNoise.Huh, 0.4f, 0f, 1f, 0f); break;
                case Happening.Mercy: Shot(QuizNoise.Huh, 0.4f, 0f, 0.9f, 0f); Shot(QuizNoise.Laugh, 0.5f); break;
                case Happening.Drop: Shot(QuizNoise.Creak, 0.9f, pan, 1f, 0f); Shot(QuizNoise.Gasp, 0.7f); break;
            }
        }

        static readonly QuizNoise[] Vowels = { QuizNoise.Ba, QuizNoise.Bo, QuizNoise.Bi, QuizNoise.Bu, QuizNoise.Be, QuizNoise.Bop };

        public void Update(QuizState s, float dt)
        {
            QuizSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            clock += dt;
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.5f);
            bool begun = s.Phase != phase || s.Round != round;
            if (begun) before = 0f;
            if (begun && s.Phase == Phase.Drums) Shot(QuizNoise.Roll, 0.8f, 0f, 1f, 0f);
            if (begun && s.Phase == Phase.Card) { letter = -1; answers = 0; }
            if (begun) seconds = 99;

            bool tense = s.Phase == Phase.Answer || s.Phase == Phase.Dared || s.Phase == Phase.Everyone || s.Phase == Phase.Dial;
            float want = s.Phase switch { Phase.Ready => 0.8f, Phase.Card => 1f, Phase.Ask => 0.42f, Phase.Drums => 0f, Phase.Reveal => 0.35f, Phase.Fall => s.Time > QuizView.Splash + 0.6f ? 1f : 0f, Phase.Done => 1f, _ => 0f };
            band = Mathf.MoveTowards(band, want, dt * (want < band ? 5f : 1.6f));
            music.Set(band * 0.40f * (1f - 0.6f * duck) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused));
            think.Set((tense ? 0.55f : 0f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused), tense && s.Left >= 0f && s.Left < 0.35f ? 1.12f : 1f);
            goo.Set(0.16f * Master);
            crowd.Set((s.Phase == Phase.Drums ? 0.04f : 0.14f) * Master);

            Talk(s, dt);
            // The answers turn up one by one.
            if (s.Phase == Phase.Ask && s.Q.Sort != Sort.Number)
            {
                int out_ = 0, all = s.Q.Sort == Sort.Truth ? 1 : 4;
                while (out_ < all && s.Clock >= QuizSim.Turns(s.Q, out_)) out_++;
                if (out_ > answers) Shot(QuizNoise.Pop, 0.45f, 0f, 0.9f + 0.09f * out_, 0f);
                answers = out_;
            }
            // Not much time left.
            if (tense)
            {
                int left = Mathf.CeilToInt(QuizSim.Limit(s.Phase) - s.Time);
                if (left < seconds && left <= 3 && left > 0) Shot(QuizNoise.Tick, 0.6f, 0f, left == 1 ? 1.3f : 1f, 0f);
                seconds = left;
            }
            for (int p = 0; p < 2; p++)
            {
                int reads = QuizSim.Reads(s.Dials[p]);
                if (s.Phase == Phase.Dial && reads != dials[p] && clock > clicked[p]) { clicked[p] = clock + 0.045f; Shot(QuizNoise.Dial, 0.40f, Pan(p), (p == 0 ? 0.92f : 1.08f) + 0.35f * Mathf.InverseLerp(s.Q.Low, s.Q.High, s.Dials[p])); }
                dials[p] = reads;
            }
            if (s.Phase == Phase.Fall && s.Winner >= 0)
            {
                float pan = Pan(1 - s.Winner);
                bool Passed(float at) => before < at && s.Time >= at && s.Time < at + 0.5f;
                if (Passed(QuizView.Latch - 0.17f)) Shot(QuizNoise.Latch, 1f, pan, 1f, 0f);
                if (Passed(QuizView.Latch + QuizView.Hang - 0.06f)) Shot(QuizNoise.Whistle, 0.5f, pan, 1f, 0f);
                if (Passed(QuizView.Splash + 0.45f)) { Shot(QuizNoise.Cheer, 0.85f, 0f, 1f, 0f); Shot(QuizNoise.Win, 0.7f, 0f, 1f, 0f); }
            }
            before = s.Time;
            phase = s.Phase; round = s.Round;
        }

        /// <summary>The host reads it out, in a way: a syllable for every few letters.</summary>
        void Talk(QuizState s, float dt)
        {
            if (!QuizView.Speaks(s) || Time.timeScale <= 0f || clock < said) return;
            int n = s.Phase == Phase.Ask ? QuizSim.Shown(s.Q, s.Clock) : Mathf.FloorToInt(s.Time * 30f) + 7 * s.Round;
            char c = 'a';
            float up = 1f;
            if (s.Phase == Phase.Ask)
            {
                if (n == letter || n <= 0 || n > s.Q.Ask.Length) return;
                c = char.ToLowerInvariant(s.Q.Ask[n - 1]);
                if (!char.IsLetterOrDigit(c)) return; // a breath
                if (s.Q.Ask.EndsWith("?")) up = 1f + 0.35f * Mathf.Clamp01((n - s.Q.Ask.Length + 12f) / 12f); // it's a question, after all
            }
            else c = (char)('a' + n * 7 % 26);
            letter = n;
            said = clock + 0.085f + 0.05f * ((c * 7) % 3) / 2f;
            Shot(Vowels[c % Vowels.Length], 0.42f, 0f, up * (1f + 0.05f * ((c * 13) % 5 - 2)), 0.02f);
        }
    }
}
