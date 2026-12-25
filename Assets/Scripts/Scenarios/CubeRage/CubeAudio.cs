using Cubes.Sim;
using UnityEngine;

namespace Cubes
{
    /// <summary>The sound of the classroom. Each machine makes its own from what happens on its Table.</summary>
    public sealed class CubeAudio
    {
        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly AudioSource think, rush, room;
        readonly AudioSource[] shots = new AudioSource[16];
        readonly int viewer;
        int nextShot, vary;
        bool musicOn, raised;
        float calm, close, duck, lastLand;

        static AudioSource Add(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        /// <summary>viewer: whose machine this is, or -1 if both play on it.</summary>
        public CubeAudio(GameObject host, int viewer)
        {
            this.viewer = viewer;
            CubeSounds.Prepare();
            think = Add(host, true); rush = Add(host, true); room = Add(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Add(host, false);
        }

        /// <summary>How loud something on somebody's side is for whoever listens: the other one sits across the table.</summary>
        float Near(int p) => viewer < 0 ? 0.85f : viewer == p ? 1f : 0.4f;
        float Pan(int p) => viewer < 0 ? p == 0 ? -0.35f : 0.35f : 0f;

        void Shot(CubeNoise n, float volume, float pan = 0f, float pitch = 1f, float spread = 0.03f)
        {
            var clip = CubeSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-spread, spread));
            s.panStereo = pan;
            s.Play();
        }

        public void React(Table table, Moment m)
        {
            int p = Mathf.Max(0, m.Who);
            float near = Near(p), pan = Pan(p);
            switch (m.Kind)
            {
                case Happening.Lifted: Shot(CubeNoise.Whoosh, 0.6f * near, pan); break;
                case Happening.Smashed: Shot(CubeNoise.Smash, near, pan); Shot(CubeNoise.Splinters, 0.5f * near, pan); duck = 1f; break;
                case Happening.Landed:
                    // Twenty of them come down at once: not all have to be heard.
                    if (Time.unscaledTime - lastLand < 0.035f) break;
                    lastLand = Time.unscaledTime;
                    Shot(CubeNoise.Land1 + vary++ % 3, 0.38f * near, pan, 1f, 0.12f);
                    break;
                case Happening.Took: Shot(CubeNoise.Take, 0.5f * near, pan); break;
                case Happening.Put: Shot(CubeNoise.Put, 0.5f * near, pan); break;
                case Happening.Pulled: Shot(CubeNoise.Take, 0.5f * near, pan, 0.8f); break;
                // The further they are, the higher it rings.
                case Happening.Fitted: Shot(CubeNoise.Snap, 0.8f * near, pan, 1f + 0.03f * table.Sides[p].Right, 0f); break;
                case Happening.Loose: Shot(CubeNoise.Clack, 0.65f * near, pan); break;
                // Whoever it is meant for hears it best.
                case Happening.FistUp: Shot(CubeNoise.Fist, viewer == p ? 0.5f : 0.95f, pan, 1f, 0f); break;
                case Happening.Braced: Shot(CubeNoise.Brace, 0.7f * near, pan); break;
                case Happening.Thump: Shot(CubeNoise.Thump, 1f, pan * 0.5f); Shot(CubeNoise.Rattle, 0.5f, -pan * 0.5f); duck = Mathf.Max(duck, 0.6f); break;
                case Happening.Held: Shot(CubeNoise.Held, 0.6f * near, pan, 1f, 0f); break;
                case Happening.Shaken: Shot(CubeNoise.Shaken, 0.6f, pan); break;
                case Happening.Charged: Shot(CubeNoise.Charged, 0.45f * near, pan, 1f, 0f); break;
                case Happening.Close: Shot(CubeNoise.Close, 0.65f, pan, 1f, 0f); break;
                case Happening.Won: Shot(viewer >= 0 && m.Who != viewer ? CubeNoise.Lost : CubeNoise.Won, 0.85f, 0f, 1f, 0f); duck = 1f; break;
                case Happening.Time: Shot(CubeNoise.Time, 0.7f, 0f, 1f, 0f); duck = 1f; break;
            }
        }

        /// <summary>hands: of whoever plays on this machine. live: the round is about to begin or has.</summary>
        public void Update(Table table, CubeView view, Pointer[] hands, bool live, float dt)
        {
            CubeSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;

            for (int p = 0; p < 2; p++)
            {
                if (view.Desks[p].Clicked() && live) Shot(CubeNoise.Click1 + vary++ % 3, 0.5f * Near(p), Pan(p), 1f, 0.06f);
                var h = hands[p];
                if (h == null) continue;
                if (h.Turned) Shot(CubeNoise.Turn, 0.45f, Pan(p));
                if (h.Spun) Shot(CubeNoise.Spin, 0.45f, Pan(p));
                if (h.Refused) Shot(CubeNoise.Refuse, 0.4f, Pan(p));
            }

            bool running = Time.timeScale > 0f;
            if (room.clip == null) room.clip = CubeSounds.Get(CubeNoise.Class);
            if (room.clip != null)
            {
                // Before the smash there's nothing to hear but the clock.
                room.volume = (table.Phase == Phase.Smash ? 0.5f : 0.12f) * (running ? Sfx.Volume : 0f);
                if (!room.isPlaying) room.Play();
            }
            Music(table, live, dt);
        }

        void Music(Table table, bool live, float dt)
        {
            if (!musicOn)
            {
                think.clip = CubeSounds.Get(CubeNoise.Think); rush.clip = CubeSounds.Get(CubeNoise.Rush);
                if (think.clip == null || rush.clip == null) return;
                musicOn = true;
            }
            // It comes in with the smash, not before.
            if (!raised && live && table.Phase == Phase.Build)
            {
                raised = true;
                double when = AudioSettings.dspTime + 0.05;
                think.PlayScheduled(when); rush.PlayScheduled(when);
            }
            if (!raised) return;
            int most = Mathf.Max(table.Sides[0].Right, table.Sides[1].Right);
            bool on = table.Phase == Phase.Build, hot = on && (most >= 10 || table.TimeLeft < 45f || table.Threatened(0) || table.Threatened(1));
            calm = Mathf.MoveTowards(calm, on ? 1f : 0.35f, dt * 1.2f);
            close = Mathf.MoveTowards(close, hot ? 1f : 0f, dt * (hot ? 1.4f : 0.6f));
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.9f);
            float v = 0.38f * calm * (1f - 0.65f * duck) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            think.volume = v * 1.25f;
            rush.volume = v * close * 0.75f;
        }
    }
}
