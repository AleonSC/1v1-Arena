using Bridge.Sim;
using UnityEngine;

namespace Bridge
{
    /// <summary>The sound of the bridge. Each machine makes its own, from what changes about its Deal.</summary>
    public sealed class BridgeAudio
    {
        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly AudioSource music, night;
        readonly AudioSource[] shots = new AudioSource[12];
        readonly int viewer;
        readonly int[] picks = new int[2], said = new int[2], steps = new int[2], thuds = new int[2];
        readonly bool[] ready = new bool[2];
        int nextShot, second;
        Stage stage;
        float since = -1f, loud, late;

        static AudioSource Add(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        /// <summary>viewer: whose machine this is, or less than 0.</summary>
        public BridgeAudio(GameObject host, int viewer)
        {
            this.viewer = viewer;
            BridgeSounds.Prepare();
            music = Add(host, true); night = Add(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Add(host, false);
        }

        void Shot(BridgeNoise n, float volume, float pan = 0f, float pitch = 1f, float spread = 0.03f)
        {
            var clip = BridgeSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-spread, spread));
            s.panStereo = pan;
            s.Play();
        }

        public void Update(Deal deal, float dt)
        {
            BridgeSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            float now = deal.Since;
            bool same = deal.Stage == stage;
            // Whether the clock has just gone past a moment of this stage.
            bool Past(float at) => now >= at && (!same || since < at) && now < at + 0.5f;

            for (int p = 0; p < 2; p++)
            {
                ref var s = ref deal.Sides[p];
                float pan = p == 0 ? -0.35f : 0.35f;
                // The same latch for a full case and an empty one: nobody learns anything from it.
                if (s.Picks != picks[p]) { picks[p] = s.Picks; Shot(BridgeNoise.Pick, viewer == p ? 0.6f : 0.5f, pan, 1f, 0f); }
                if (s.Said != said[p])
                {
                    if (s.Said > said[p]) Shot(Lines.IsPromise(s.Line) ? BridgeNoise.Promise : BridgeNoise.Doubt, 0.6f, pan, p == 0 ? 1f : 0.84f);
                    said[p] = s.Said;
                }
                if (s.Ready != ready[p]) { ready[p] = s.Ready; if (s.Ready) Shot(BridgeNoise.Ready, 0.55f, pan, 1f, 0f); }
                // Their steps, by how far they've come. Both of them, and never quite together.
                int foot = Mathf.FloorToInt((Scene.Far - Mathf.Abs(Scene.At(deal, p).x)) / 0.51f + 0.12f * p);
                if (foot != steps[p]) { steps[p] = foot; if (now > 0.05f) Shot(BridgeNoise.Step1 + (foot & 1) + p, 0.42f, pan * 2f, 1f, 0.08f); }
                int thud = Scene.Thuds(deal, p);
                if (thud != thuds[p]) { thuds[p] = thud; if (thud > 0) Shot(BridgeNoise.Step1 + (thud & 1) + p, 0.6f, pan, 0.82f, 0.06f); }
            }

            if (deal.Stage == Stage.Walk && Past(0.05f)) Shot(BridgeNoise.Horn, 0.75f, -0.4f, 1f, 0f);
            if (deal.Stage == Stage.Talk && deal.LastCall)
            {
                int left = Mathf.CeilToInt(deal.Left);
                if (left != second) { second = left; Shot(BridgeNoise.Tick, 0.75f, 0f, 1f + 0.06f * (3 - left), 0f); }
            }
            else second = 0;
            if (deal.Stage == Stage.Swap)
            {
                if (Past(Rules.MeetAt)) Shot(BridgeNoise.Pick, 0.4f, 0f, 0.8f); // both handles, grabbed
                if (Past(Rules.TradeAt)) Shot(BridgeNoise.Trade, 0.75f);
                if (Past(Rules.OpenAt - 1.35f)) Shot(BridgeNoise.Roll, 0.65f, 0f, 1f, 0f);
                if (deal.Open && Past(Rules.OpenAt))
                {
                    Shot(BridgeNoise.Open, 0.8f);
                    // Whoever listens hears their own luck.
                    Shot(deal.Trusted ? BridgeNoise.Gold : deal.Seller < 0 ? BridgeNoise.Nothing : viewer >= 0 && viewer != deal.Seller ? BridgeNoise.Sold : BridgeNoise.Laugh, 0.85f, 0f, 1f, 0f);
                    for (int p = 0; p < 2; p++) if (!deal.Sides[p].Full) Shot(BridgeNoise.Moth, 0.5f, p == 0 ? 0.35f : -0.35f);
                }
            }
            stage = deal.Stage; since = now;
            Loops(deal, dt);
        }

        void Loops(Deal deal, float dt)
        {
            bool running = Time.timeScale > 0f;
            if (night.clip == null) night.clip = BridgeSounds.Get(BridgeNoise.Night);
            if (night.clip != null)
            {
                night.volume = 0.42f * (running ? Sfx.Volume : 0f);
                if (!night.isPlaying) night.Play();
            }
            if (music.clip == null) music.clip = BridgeSounds.Get(BridgeNoise.Music);
            if (music.clip == null) return;
            if (!music.isPlaying) music.Play();
            // It holds its breath while the cases change hands.
            float want = deal.Stage == Stage.Walk ? 0.55f : deal.Stage == Stage.Talk ? 1f : deal.Since < Rules.BackAt ? 0.45f : 0f;
            loud = Mathf.MoveTowards(loud, want, dt * (want > loud ? 0.8f : 1.6f));
            late = Mathf.MoveTowards(late, deal.LastCall ? 1f : 0f, dt * 2f);
            music.volume = 0.42f * loud * Sfx.MusicVolume * (running ? 1f : MusicPaused);
            music.pitch = 1f + 0.06f * late;
        }
    }
}
