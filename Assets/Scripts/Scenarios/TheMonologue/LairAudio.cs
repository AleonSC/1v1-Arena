using Lair.Sim;
using UnityEngine;

namespace Lair
{
    /// <summary>The sound of the lair. Each machine makes its own from the state.</summary>
    public sealed class LairAudio
    {
        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly AudioSource sneak, action, organ, hum, klaxon, burning, lift, voice;
        readonly AudioSource[] shots = new AudioSource[16];
        int nextShot, turn, said = -1, sentence = -1, spoke;
        bool musicOn, triumphed;
        float busy, talks, duck, stride, coolAt = 9f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public LairAudio(GameObject host)
        {
            LairSounds.Prepare();
            sneak = Source(host, true); action = Source(host, true); organ = Source(host, true);
            hum = Source(host, true); klaxon = Source(host, true); burning = Source(host, true); lift = Source(host, false); voice = Source(host, false);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        void Shot(LairNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = LairSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        /// <summary>One of several that are the same thing.</summary>
        LairNoise Any(LairNoise first, int count) => first + turn++ % count;

        /// <summary>From which side it comes, for something at x in the building.</summary>
        static float Side(float x) => Mathf.Clamp(x / 22f, -0.6f, 0.6f);

        /// <summary>How much of what happens down there is heard: up on his stage, the villain only gets the rumour of it.</summary>
        static float Near(LairState s)
        {
            if (GameManager.ViewportFor(s.HeroIs).HasValue || s.Hero.Floor == Plan.Floors - 1) return 1f;
            return s.Villain.Talking ? 0.3f : 0.7f;
        }

        public void Boom(float big) { Shot(Any(LairNoise.Explosion1, 2), 0.55f + 0.25f * big, Random.Range(-0.4f, 0.4f), 1.15f - 0.15f * big, 0.1f); duck = Mathf.Max(duck, 0.4f); }

        public void React(LairState s, Moment m)
        {
            float pan = Side(m.X), near = Near(s);
            switch (m.Kind)
            {
                case Happening.Jump: Shot(LairNoise.Jump, 0.4f * near, pan); break;
                case Happening.Slide: Shot(LairNoise.Slide, 0.5f * near, pan); break;
                case Happening.Land: Shot(m.What == 1 ? LairNoise.Thud : LairNoise.Land, (m.What == 1 ? 0.95f : 0.4f) * near, pan); break;
                case Happening.Swing: Shot(LairNoise.Swing, 0.45f * near, pan); break;
                case Happening.Knock: Shot(Any(LairNoise.Punch1, 2), 0.9f * near, pan); Shot(LairNoise.Ouch, 0.4f * near, pan, 0.8f, 0.1f); break;
                case Happening.Pick: Shot(LairNoise.Click, 0.35f, 0f, 0.9f + 0.1f * m.What); break;
                case Happening.Spring:
                    Shot(LairNoise.Lever, 0.6f);
                    if (Plan.Kind(m.What) == Trap.Laser) Shot(LairNoise.Warming, 0.55f * near, pan, 1f, 0f);
                    else if (Plan.Kind(m.What) == Trap.Henchmen) Shot(LairNoise.Door, 0.6f * near, pan);
                    break;
                case Happening.Strike:
                    var kind = Plan.Kind(m.What);
                    if (kind == Trap.Press) { Shot(LairNoise.Drop, near, pan, 1f, 0.02f); duck = Mathf.Max(duck, 0.35f); }
                    else if (kind == Trap.Laser) Shot(LairNoise.Beam, 0.75f * near, pan);
                    else if (kind == Trap.Sharks) Shot(LairNoise.Lid, 0.7f * near, pan);
                    else if (kind == Trap.Trapdoor) Shot(LairNoise.Trapdoor, 0.8f * near, pan);
                    break;
                case Happening.Caught:
                    var by = (Trap)m.What;
                    if (by == Trap.Sharks) { Shot(LairNoise.Splash, 0.9f * near, pan); Shot(LairNoise.Chomp, 0.8f * near, pan); Shot(LairNoise.Yell, 0.55f * near, pan, 1.15f); }
                    else if (by == Trap.Trapdoor) Shot(LairNoise.Yell, 0.65f * near, pan);
                    else Shot(LairNoise.Ouch, 0.7f * near, pan, by == Trap.Laser ? 1.35f : 1f);
                    break;
                case Happening.Quip:
                    Shot(LairNoise.Scratch, 0.6f, 0f, 1f, 0f); Shot(LairNoise.Sting, 0.75f, 0f, 1f, 0f); Shot(LairNoise.Meow, 0.25f, 0.4f);
                    coolAt = 0f; spoke = 0; duck = 1f;
                    break;
                case Happening.Shot: Shot(Any(LairNoise.Shot1, 2), 0.4f * near, pan); break;
                case Happening.Bash: Shot(m.What == 1 ? LairNoise.Bash : LairNoise.Swing, 0.7f * near, pan); break;
                case Happening.Tube:
                    Shot(LairNoise.Tube, 0.45f * near, pan);
                    if ((lift.clip = LairSounds.Get(LairNoise.Lift)) != null) lift.Play();
                    break;
                case Happening.Stopped:
                    if (m.What == 1) { Shot(LairNoise.Triumph, 0.8f, 0f, 1f, 0f); triumphed = true; }
                    else Shot(LairNoise.Button, 0.95f, 0f, 1f, 0f);
                    duck = 1f;
                    break;
                case Happening.Fired: Shot(LairNoise.Lever, 0.8f); duck = 1f; break;
            }
        }

        /// <summary>Keeps a loop going as loud as this, once it's there.</summary>
        static void Keep(AudioSource s, LairNoise n, float volume, float pitch = 1f, float pan = 0f)
        {
            if (s.clip == null && (s.clip = LairSounds.Get(n)) == null) return;
            bool heard = volume > 0.003f;
            s.volume = Mathf.Clamp01(volume); s.pitch = pitch; s.panStereo = pan;
            if (heard == s.isPlaying) return;
            if (heard) s.Play(); else s.Pause();
        }

        void Say(LairNoise n, float volume, float pitch, float pan = 0f)
        {
            var clip = LairSounds.Get(n);
            if (clip == null) return;
            voice.clip = clip; voice.volume = Mathf.Clamp01(volume) * Sfx.Volume; voice.pitch = pitch; voice.panStereo = pan;
            voice.Play();
        }

        public void Update(LairState s, float dt)
        {
            LairSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            bool still = s.Pace <= 0f;
            float master = Time.timeScale > 0f ? Sfx.Volume : 0f, step = still ? 0f : dt, near = Near(s);
            Keep(hum, LairNoise.Hum, 0.2f * master);

            bool alarm = false;
            for (int k = 0; k < Plan.PerFloor; k++) alarm |= s.Traps[s.Hero.Floor * Plan.PerFloor + k].Phase == Phase.Warn;
            Keep(klaxon, LairNoise.Klaxon, still ? 0f : s.Outcome == 1 && !s.Late && s.Over < 4f ? 0.2f * master : alarm && s.Outcome == 0 ? 0.16f * near * master : 0f);
            Keep(burning, LairNoise.Burning, s.Hero.Doing == Doing.Hot && !still ? 0.55f * near * master : 0f, 1f, Side(s.Hero.X));
            lift.volume = s.Hero.Doing == Doing.Tube && s.Outcome == 0 ? 0.42f * near * Sfx.MusicVolume : Mathf.MoveTowards(lift.volume, 0f, dt * 2f);

            // His feet, by how far he has run.
            if (s.Hero.Doing == Doing.Free && s.Hero.Grounded && s.Outcome == 0) stride += Mathf.Abs(s.Hero.Speed) * step; else stride = 0.6f;
            if (stride > 1.15f) { stride = 0f; Shot(Any(LairNoise.Step1, 3), 0.24f * near, Side(s.Hero.X), 1f, 0.08f); }

            Speak(s, step);
            Ends(s);
            Music(s, dt);
        }

        /// <summary>A noise for every syllable. It means nothing, but one can tell how he feels about it.</summary>
        void Speak(LairState s, float dt)
        {
            coolAt += dt;
            if (coolAt < 0.95f)
            {
                // The hero, an octave lower than anybody needs to be.
                if (coolAt > 0.36f + spoke * 0.13f && spoke < 5) { Say(LairNoise.Say1 + (spoke * 3 + turn) % 8, 0.75f, 0.60f - 0.018f * spoke); spoke++; }
                return;
            }
            var v = s.Villain;
            if (dt <= 0f || s.Outcome != 0 || !v.Talking || v.Talk < Rules.Lead || v.Lost > 0f) { said = -1; return; }
            if (v.Sentence != sentence) { sentence = v.Sentence; said = -1; }
            int now = Mathf.FloorToInt(LairView.Syllables(s));
            if (now == said || v.Into > s.Line.Long * 0.93f) return; // and a breath
            said = now;
            bool own = GameManager.ViewportFor(1 - s.HeroIs).HasValue;
            float loud = own ? 0.62f : 0.4f; // the hero has him over the speakers
            var mood = s.Line.Mood;
            if (mood == Mood.Cackle && v.Into > 0.7f) { Say(now % 2 == 0 ? LairNoise.Ha1 : LairNoise.Ha2, loud * 1.1f, 1.12f - 0.05f * (now % 5)); return; }
            // The same words always sound the same: the dice are the sentence.
            int dice = (v.Speech * 7 + v.Sentence * 13 + now * 5 + now * now * 3) % 8;
            float tune = 0.05f * Mathf.Sin(now * 1.9f + v.Sentence), pitch = 1f;
            switch (mood)
            {
                case Mood.Grand: pitch = 1.06f + 0.02f * (now % 6); loud *= 1.15f; break;
                case Mood.Fist: pitch = 1.14f; loud *= 1.2f; tune *= 1.6f; break;
                case Mood.Point: pitch = 1.08f; break;
                case Mood.Scheme: pitch = 0.88f; loud *= 0.8f; break;
            }
            Say(LairNoise.Say1 + dice, loud, pitch + tune);
        }

        void Ends(LairState s)
        {
            if (s.Outcome == 1 && !triumphed && s.Over > LairEye.Cut2) { triumphed = true; Shot(LairNoise.Triumph, 0.75f, 0f, 1f, 0f); }
            if (s.Outcome == 2 && !triumphed && s.Over > LairEye.Shot2 - 0.35f) { triumphed = true; Shot(LairNoise.Fire, 0.9f, 0f, 1f, 0f); }
            if (s.Outcome == 2 && s.Over < 1.1f)
            {
                int now = Mathf.FloorToInt(s.Over * 6.5f);
                if (now != said) { said = now; Say(now % 2 == 0 ? LairNoise.Ha1 : LairNoise.Ha2, 0.8f, 1.15f - 0.04f * now); }
            }
        }

        /// <summary>All three parts run together, so that they stay in time; what goes on decides who is heard.</summary>
        void Music(LairState s, float dt)
        {
            if (!musicOn)
            {
                if ((sneak.clip = LairSounds.Get(LairNoise.Sneak)) == null || (action.clip = LairSounds.Get(LairNoise.Action)) == null || (organ.clip = LairSounds.Get(LairNoise.Organ)) == null) return;
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                sneak.PlayScheduled(when); action.PlayScheduled(when); organ.PlayScheduled(when);
            }
            bool going = s.Outcome == 0 && s.Pace > 0f, trouble = false;
            for (int k = 0; k < Plan.PerFloor; k++) { var p = s.Traps[s.Hero.Floor * Plan.PerFloor + k].Phase; trouble |= p == Phase.Warn || p == Phase.Strike; }
            float want = !going ? 0f : trouble ? 1f : s.Hero.Floor == Plan.Floors - 1 || s.Charge > 0.75f ? 0.9f : 0.3f;
            busy = Mathf.MoveTowards(busy, want, dt * (want > busy ? 2.5f : 0.35f));
            talks = Mathf.MoveTowards(talks, going && s.Villain.Talking ? 1f : 0f, dt * 3f);
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.9f);
            float tube = s.Hero.Doing == Doing.Tube && s.Outcome == 0 && GameManager.ViewportFor(s.HeroIs).HasValue ? 0.25f : 1f;
            float v = 0.36f * (1f - 0.8f * duck) * tube * (s.Outcome != 0 ? 0.35f : 1f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            sneak.volume = v;
            action.volume = v * busy * (1f - 0.35f * talks);
            organ.volume = v * 0.8f * talks;
        }
    }
}
