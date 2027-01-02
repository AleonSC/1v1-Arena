using Watch.Sim;
using UnityEngine;

namespace Watch
{
    /// <summary>
    /// Everything that can be heard by whoever plays here. With their head down it's all they have: each of its steps comes from where it stands, and
    /// the nearer that is, the louder and the clearer. There is no music: one has to listen.
    /// </summary>
    public sealed class WatchAudio
    {
        readonly AudioSource hum, deep, stare;
        readonly AudioSource[] shots = new AudioSource[16];
        readonly int me;
        int next;
        float tick, beat;
        float since;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        /// <param name="who">Who listens here, or -1 for somebody who only watches: they hear what player 1 does.</param>
        public WatchAudio(GameObject host, int who)
        {
            me = Mathf.Max(0, who);
            WatchSounds.Prepare();
            hum = Source(host, true); deep = Source(host, true); stare = Source(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        public void Reset() { tick = beat = since = 0f; }

        void Shot(WatchNoise which, float volume, float pan = 0f, float vary = 0.04f)
        {
            var clip = WatchSounds.Get(which);
            if (clip == null || volume < 0.005f || Time.timeScale <= 0f) return;
            var s = shots[next++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume * Sfx.Volume);
            s.pitch = 1f + Random.Range(-vary, vary);
            s.panStereo = Mathf.Clamp(pan, -0.9f, 0.9f);
            s.Play();
        }

        /// <summary>A step of its, this far away from whoever listens.</summary>
        void Foot(int away, float much = 1f)
        {
            float near = 1f - away / (Rules.Far + 1f), loud = (0.1f + 0.95f * Mathf.Pow(near, 1.7f)) * much, pan = Side(away);
            float here = Mathf.Clamp01((near - 0.55f) / 0.35f), far = Mathf.Clamp01((0.6f - near) / 0.4f);
            Shot(WatchNoise.StepHere, loud * here, pan, 0.08f);
            Shot(WatchNoise.StepFar, loud * far, pan, 0.08f);
            Shot(WatchNoise.StepNear, loud * (1f - Mathf.Max(here, far)), pan, 0.08f);
        }

        static float Side(int away) { var w = WatchView.Way(away); return Mathf.Atan2(w.x, w.y) * 2.4f - 0.05f; }

        public void Happen(Match g, in Watch.Sim.Event e)
        {
            bool mine = e.Who == me;
            int away = g.Away(me);
            switch (e.Kind)
            {
                case Ev.Step: Foot(me == 0 ? e.N : Rules.Far - e.N); break;
                case Ev.Down: case Ev.Up: if (mine) Shot(WatchNoise.Cloth, 0.7f); break;
                case Ev.Pin: Shot(WatchNoise.Pin, mine ? 0.8f : 0.14f, mine ? 0f : -0.75f); break;
                case Ev.Slip: Shot(WatchNoise.Slip, mine ? 0.7f : 0.08f, mine ? 0f : -0.75f); break;
                // Only for whoever stares it down. The other one has to work it out from its steps
                case Ev.Turn: if (e.N == 1 && !mine) Shot(WatchNoise.Creak, 0.35f + 0.5f * (1f - away / (float)Rules.Far), Side(away)); break;
                case Ev.Dark: case Ev.Light: Shot(WatchNoise.Zap, 0.5f, 0.3f); break;
                case Ev.Over:
                    since = 0f;
                    if ((End)e.N == End.Out) Shot(WatchNoise.Open, mine ? 0.9f : 0.35f, mine ? 0f : -0.7f);
                    else if (e.Who >= 0) { if (mine) Shot(WatchNoise.Caught, 0.6f, -0.7f); else Shot(WatchNoise.Grab, 0.95f, 0f, 0f); }
                    break;
            }
        }

        static void Loop(AudioSource s, WatchNoise which, float volume, float pitch, float quick, float dt)
        {
            if (s.clip == null && (s.clip = WatchSounds.Get(which)) != null) s.Play();
            s.volume = Mathf.Lerp(s.volume, Time.timeScale > 0f ? volume * Sfx.Volume : 0f, 1f - Mathf.Exp(-quick * Time.unscaledDeltaTime));
            s.pitch = Mathf.Lerp(s.pitch, pitch, 1f - Mathf.Exp(-quick * Time.unscaledDeltaTime));
        }

        /// <param name="open">It has begun.</param>
        public void Update(Match g, WatchView view, bool open, float dt)
        {
            WatchSounds.Collect();
            bool over = view.Fate != Fate.None;
            float near = g.After == me && !over ? Mathf.Max(0f, 1f - g.Away(me) / 11f) : 0f, stared = g.Stared(me);
            Loop(hum, WatchNoise.Hum, g.Dark > 0f && !over || view.Fate == Fate.Dark ? 0f : 0.03f, 1f, 30f, dt);
            Loop(deep, WatchNoise.Deep, 0.06f + near * 0.34f, 1f + near * 0.19f, 4f, dt);
            Loop(stare, WatchNoise.Stare, open && !over && g.After == me && g.Sees(me) ? 0.02f + stared * 0.09f : 0f, 1f + stared * 0.5f, 18f, dt);
            if (open && !over)
            {
                var p = g.P[me];
                if (p.Head >= 1f && p.Held.Down && (tick -= dt) < 0f) { tick = Random.Range(0.07f, 0.23f); Shot(Random.value < 0.5f ? WatchNoise.Work : WatchNoise.Work2, 0.28f + 0.3f * p.Pin, 0.15f, 0.15f); }
                if (near > 0.35f && (beat -= dt) < 0f) { beat = 1f - near * 0.45f; Shot(WatchNoise.Heart, near * 0.9f, 0f, 0f); }
                return;
            }
            if (!over) return;
            bool At(float s) => since < s && view.Since >= s;
            if (At(view.Fate == Fate.Out ? 0.9f : view.Fate == Fate.Left ? 0.8f : view.Fate == Fate.Grabbed ? 1.7f : view.Fate == Fate.Rid ? 1f : 0.5f)) Shot(view.Fate == Fate.Out || view.Fate == Fate.Rid ? WatchNoise.Win : WatchNoise.Lose, 0.8f, 0f, 0f);
            if (view.Fate == Fate.Left) { if (At(1.5f)) Alone(6); if (At(2.3f)) Alone(3); if (At(3.1f)) Alone(1); }
            since = view.Since;
        }

        void Alone(int away) { Shot(WatchNoise.Zap, 0.5f, 0.3f); Foot(away, 0.9f); }
    }
}
