using Chute.Sim;
using UnityEngine;

namespace Chute
{
    /// <summary>
    /// The sound of the drop. Each machine makes its own from the state. Split screen has two pairs of ears and one pair of speakers,
    /// so what only one of them hears comes from their own side.
    /// </summary>
    public sealed class ChuteAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly ChuteNoise noise;

            public Loop(GameObject host, ChuteNoise noise) { this.noise = noise; source = Source(host, true); }

            public void Set(float volume, float pitch = 1f, float pan = 0f)
            {
                bool heard = volume > 0.003f && (source.clip != null || (source.clip = ChuteSounds.Get(noise)) != null);
                if (heard) { source.volume = Mathf.Clamp01(volume); source.pitch = pitch; source.panStereo = pan; }
                if (heard == source.isPlaying) return;
                if (heard) source.Play(); else source.Pause();
            }
        }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop music, plane, field;
        readonly Loop[] wind = new Loop[2], flap = new Loop[2];
        readonly AudioSource[] shots = new AudioSource[20];
        int nextShot, turn, beeps;
        float duck, honk;
        bool late;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public ChuteAudio(GameObject host)
        {
            ChuteSounds.Prepare();
            music = new Loop(host, ChuteNoise.Music); plane = new Loop(host, ChuteNoise.Plane); field = new Loop(host, ChuteNoise.Field);
            for (int i = 0; i < 2; i++) { wind[i] = new Loop(host, ChuteNoise.Wind); flap[i] = new Loop(host, ChuteNoise.Flap); }
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        static bool Here(int who) => GameManager.ViewportFor(who).HasValue;
        /// <summary>Whose side of the screen it comes from.</summary>
        static float Side(int who) => Here(0) && Here(1) ? who == 0 ? -0.5f : 0.5f : 0f;

        void Shot(ChuteNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.04f)
        {
            var clip = ChuteSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        /// <summary>Something one of them does: the other hears it by how far away they are.</summary>
        void By(ChuteState s, int who, ChuteNoise n, float volume, float pitch = 1f)
        {
            if (Here(who)) { Shot(n, volume, Side(who), pitch); return; }
            float far = (s.Divers[0].At - s.Divers[1].At).magnitude;
            Shot(n, volume / (1f + far * far / 200f), 0f, pitch);
        }

        static readonly ChuteNoise[] Bangs = { ChuteNoise.Honk, ChuteNoise.Boing, ChuteNoise.Boing, ChuteNoise.Moo, ChuteNoise.Piano, ChuteNoise.Sofa, ChuteNoise.Bath };

        public void React(ChuteState s, Moment m)
        {
            int who = Mathf.Clamp(m.Who, 0, 1);
            float voice = who == 0 ? 1f : 1.15f;
            switch (m.Kind)
            {
                case Happening.Caught: By(s, who, ChuteNoise.Grab, 0.8f); By(s, who, ChuteNoise.Got, 0.6f); duck = 0.4f; break;
                case Happening.Lost: By(s, who, ChuteNoise.Lost, 0.7f); break;
                case Happening.Buckled: By(s, who, ChuteNoise.Buckle, 0.9f, 0.92f + 0.09f * m.What); if (m.What >= Rules.Buckles - 1) duck = 0.4f; break;
                case Happening.Unbuckled: By(s, who, ChuteNoise.Undone, 0.8f); break;
                case Happening.Lunged: By(s, who, ChuteNoise.Lunge, 0.65f); break;
                case Happening.Rolled: By(s, who, ChuteNoise.Roll, 0.7f); break;
                case Happening.Whiffed: By(s, who, ChuteNoise.Oof, 0.5f, voice * 1.1f); break;
                case Happening.Shoved: By(s, who, ChuteNoise.Thump, 0.8f); By(s, who, ChuteNoise.Oof, 0.7f, voice); break;
                case Happening.Grappled: By(s, who, ChuteNoise.Grab, 0.9f, 0.85f); By(s, who, ChuteNoise.Thump, 0.6f); duck = 0.5f; break;
                case Happening.Tugged: By(s, who, ChuteNoise.Tug, 0.5f, (0.92f + 0.05f * (turn++ % 4)) * voice); break;
                case Happening.Ripped: case Happening.KickedOff: By(s, who, m.Kind == Happening.Ripped ? ChuteNoise.Rip : ChuteNoise.Grab, 0.9f); By(s, 1 - who, ChuteNoise.Thump, 0.8f); By(s, 1 - who, ChuteNoise.Oof, 0.7f, who == 0 ? 1.15f : 1f); By(s, who, ChuteNoise.Got, 0.5f); break;
                case Happening.Hit: By(s, who, Bangs[Mathf.Clamp(m.What, 0, Bangs.Length - 1)], 1f); By(s, who, ChuteNoise.Thump, 0.6f, 0.9f); By(s, who, ChuteNoise.Oof, 0.6f, voice); duck = 0.4f; break;
                case Happening.Bounced: By(s, who, ChuteNoise.Boing, 0.9f); break;
                case Happening.Close: By(s, who, ChuteNoise.Whoosh, 0.7f); if (m.What == (int)Kind.Goose && honk <= 0f) { honk = 1f; By(s, who, ChuteNoise.Honk, 0.45f, 1.1f); } break;
                case Happening.Opened: Shot(ChuteNoise.Open, 1f, 0f, 1f, 0f); duck = 1f; break;
                case Happening.Landed: Shot(ChuteNoise.Splat, 1f, 0f, 1f, 0f); duck = 1f; if (s.Winner >= 0) Shot(ChuteNoise.Win, 0.7f, 0f, 1f, 0f); break;
            }
        }

        public void Update(ChuteState s, float dt)
        {
            ChuteSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.7f);
            honk = Mathf.MoveTowards(honk, 0f, dt * 0.5f);
            bool falling = s.Phase == Phase.Fall;
            float down = Mathf.Min(s.Divers[0].At.y, s.Divers[1].At.y);
            float play = s.Phase == Phase.Ready ? 0.35f : falling ? 1f : s.Phase == Phase.Open ? 0.5f : 0.25f;
            // It gets more pressing the closer they get to the ground.
            music.Set(play * 0.36f * (1f - 0.55f * duck) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused), falling && down < 1100f ? 1.06f : 1f);
            plane.Set((s.Phase == Phase.Ready ? 0.55f : falling ? 0.55f * Mathf.Clamp01(1f - s.PhaseTime / 1.4f) : 0f) * Master, falling ? 1f - 0.15f * Mathf.Clamp01(s.PhaseTime) : 1f);
            field.Set((s.Phase >= Phase.Land ? 0.5f : 0f) * Master);
            for (int p = 0; p < 2; p++)
            {
                var d = s.Divers[p];
                float fast = Mathf.Clamp01(-d.Going.y / 72f), mine = Here(p) ? Here(0) && Here(1) ? 0.6f : 1f : 0f;
                bool under = s.Winner == p && s.Phase >= Phase.Open;
                wind[p].Set((s.Phase == Phase.Ready ? 0.12f : falling || s.Phase == Phase.Open ? (0.10f + 0.42f * fast * fast) * (falling ? Mathf.Clamp01(s.PhaseTime * 1.5f + 0.2f) : 1f) : 0f) * mine * Master, 0.7f + 0.75f * fast, Side(p) * 0.8f);
                flap[p].Set((falling && s.Holder == p ? 0.22f : under && s.Phase == Phase.Open ? 0.35f : 0f) * mine * Master, 0.9f + 0.4f * fast, Side(p));
            }
            // The one who has it hears it coming.
            if (falling && down < 1100f)
            {
                int n = Mathf.FloorToInt((1100f - down) / (down < 650f ? 28f : 56f));
                if (n != beeps && late) Shot(ChuteNoise.Beep, 0.22f, 0f, down < 650f ? 1.25f : 1f, 0f);
                beeps = n; late = true;
            }
            else late = false;
        }
    }
}
