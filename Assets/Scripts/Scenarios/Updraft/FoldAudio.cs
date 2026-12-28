using Fold.Sim;
using UnityEngine;

namespace Fold
{
    /// <summary>What is heard up there. Each machine makes its own from what happens in its Game.</summary>
    public sealed class FoldAudio
    {
        sealed class Loop
        {
            public readonly AudioSource Source;
            readonly FoldNoise noise;

            public Loop(GameObject host, FoldNoise noise) { this.noise = noise; Source = Add(host, true); }
            public bool Ready => Source.clip != null || (Source.clip = FoldSounds.Get(noise)) != null;

            public void Set(float volume, float pitch = 1f, float pan = 0f)
            {
                bool heard = volume > 0.003f && Ready;
                if (heard) { Source.volume = Mathf.Clamp01(volume); Source.pitch = Mathf.Clamp(pitch, 0.05f, 3f); Source.panStereo = pan; }
                if (heard == Source.isPlaying) return;
                if (heard) Source.Play(); else Source.Pause();
            }
        }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop evening, soaring, wind, town;
        readonly Loop[] rush = new Loop[2], flutter = new Loop[2];
        readonly AudioSource[] shots = new AudioSource[14];
        readonly int viewer;
        int nextShot, vary;
        bool musicOn;
        float up, duck, gulls = 5f;

        static AudioSource Add(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public FoldAudio(GameObject host, int viewer)
        {
            this.viewer = viewer;
            FoldSounds.Prepare();
            evening = new Loop(host, FoldNoise.Evening); soaring = new Loop(host, FoldNoise.Soaring); wind = new Loop(host, FoldNoise.Wind); town = new Loop(host, FoldNoise.Town);
            for (int p = 0; p < 2; p++) { rush[p] = new Loop(host, FoldNoise.Rush); flutter[p] = new Loop(host, FoldNoise.Flutter); }
            for (int i = 0; i < shots.Length; i++) shots[i] = Add(host, false);
        }

        float Side(int p) => viewer >= 0 ? 0f : p == 0 ? -0.4f : 0.4f;

        void Shot(FoldNoise n, float volume, float pan = 0f, float pitch = 1f, float spread = 0.03f)
        {
            var clip = FoldSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-spread, spread));
            s.panStereo = pan;
            s.Play();
        }

        /// <summary>watched: whose plane is on this screen, or -1 for both.</summary>
        public void React(Game game, Moment m, int watched)
        {
            float pan = m.Who < 0 ? 0f : Side(m.Who), near = m.Who < 0 || watched < 0 || watched == m.Who ? 1f : 0.3f;
            switch (m.Kind)
            {
                case Happening.Moved: Shot(FoldNoise.Move, 0.28f * near, pan, 1f + 0.06f * m.What, 0f); break;
                case Happening.Changed: Shot(FoldNoise.Fold1 + vary++ % 3, 0.65f * near, pan, 1f, 0.08f); break;
                case Happening.Done: Shot(FoldNoise.Done, 0.5f, pan, m.Who == 0 ? 1f : 0.89f, 0f); break;
                case Happening.Undone: Shot(FoldNoise.Undone, 0.4f, pan, m.Who == 0 ? 1f : 0.89f, 0f); break;
                case Happening.Opened: if ((int)m.What == (int)Phase.Air) Shot(FoldNoise.Open, 0.75f, 0f, 1f, 0f); break;
                case Happening.Winding: Shot(FoldNoise.Draw, 0.35f * near, pan); break;
                case Happening.Thrown: Shot(FoldNoise.Throw, (0.4f + 0.45f * m.What) * near, pan, 0.85f + 0.3f * m.What); break;
                case Happening.Blown: Shot(FoldNoise.Gust, 0.75f * near, pan, 1f, 0.08f); break;
                case Happening.Breathless: if (near == 1f) Shot(FoldNoise.Empty, 0.4f, pan); break;
                case Happening.Bumped: Shot(FoldNoise.Bump, Mathf.Clamp01(0.45f + 0.06f * m.What) * near, pan); break;
                case Happening.Landed:
                    Shot(game.Planes[m.Who].Ground == Ground.Water ? FoldNoise.Splash : FoldNoise.Land, 0.7f * near, pan);
                    if (game.Score(m.Who).Mark > 0) { Shot(FoldNoise.Mark, 0.8f, pan, game.Score(m.Who).Ring ? 1.12f : 1f, 0f); duck = 0.7f; }
                    break;
                case Happening.Loop: case Happening.Roll: Shot(FoldNoise.Trick, 0.55f * near, pan, 1f, 0f); break;
                case Happening.Shave: Shot(FoldNoise.Shave, 0.6f * near, pan); break;
                case Happening.Counted: Shot((int)m.What == Score.Rows ? FoldNoise.Total : FoldNoise.Count, 0.7f, 0f, 1f + 0.06f * m.What, 0f); break;
                case Happening.Won: Shot(FoldNoise.Total, 0.6f); Shot(viewer >= 0 && m.Who != viewer ? FoldNoise.Lost : FoldNoise.Won, 0.85f, 0f, 1f, 0f); duck = 1f; break;
            }
        }

        /// <summary>live: the round is about to begin or has.</summary>
        public void Update(Game game, bool live, int watched, float dt)
        {
            FoldSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;

            float master = Time.timeScale > 0f ? Sfx.Volume : 0f, hard = game.Wind.Speed / Rules.Breeze;
            float high = 1f;
            bool air = game.Phase == Phase.Air;
            for (int p = 0; p < 2; p++)
            {
                ref var plane = ref game.Planes[p];
                bool flies = air && plane.State == State.Fly, here = watched < 0 || watched == p;
                float through = flies ? (plane.Body.Vel - game.Wind.Feel(plane.Body.At, game.WindTime, false).Move).magnitude : 0f, turns = plane.Body.Spin.magnitude;
                rush[p].Set(flies && here ? Mathf.Clamp01(through / 42f) * 0.5f * master : 0f, 0.65f + through / 46f, Side(p));
                flutter[p].Set(flies && here ? Mathf.Clamp01((turns - 2.5f) / 9f + plane.Body.Bent * 0.25f * Mathf.Clamp01(through / 20f)) * 0.45f * master : 0f, 0.8f + Mathf.Min(1f, turns / 14f), Side(p));
                if (flies && here) high = Mathf.Min(high, plane.Body.At.y / Rules.Floor);
            }
            wind.Set((0.10f + 0.20f * hard) * Mathf.Lerp(0.5f, 1f, high) * master, 0.85f + 0.3f * hard);
            town.Set(Mathf.Lerp(0.34f, 0.10f, high) * master);
            gulls -= dt;
            if (gulls < 0f && live) { gulls = Random.Range(7f, 15f); Shot(FoldNoise.Gulls, Random.Range(0.10f, 0.22f), Random.Range(-0.7f, 0.7f), Random.Range(0.9f, 1.1f)); }
            Music(game, dt);
        }

        void Music(Game game, float dt)
        {
            if (!musicOn && evening.Ready && soaring.Ready)
            {
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                evening.Source.PlayScheduled(when); soaring.Source.PlayScheduled(when);
            }
            if (!musicOn) return;
            bool flying = game.Phase == Phase.Air && (game.Thrown(0) || game.Thrown(1));
            up = Mathf.MoveTowards(up, flying ? 1f : game.Phase == Phase.Tally ? 0.45f : 0f, dt * 0.55f);
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.5f);
            float v = 0.42f * (1f - 0.7f * duck) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            evening.Source.volume = v * Mathf.Lerp(0.9f, 0.7f, up);
            soaring.Source.volume = v * up * 0.95f;
        }
    }
}
