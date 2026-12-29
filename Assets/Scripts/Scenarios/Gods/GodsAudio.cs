using Gods.Sim;
using UnityEngine;

namespace Gods
{
    /// <summary>
    /// The sound of the hallway. Each machine makes its own from the game. Split screen has two pairs of ears and one pair of
    /// speakers, so each god is heard from their own side then.
    /// </summary>
    public sealed class GodsAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly GodsNoise noise;
            float now;

            public Loop(GameObject host, GodsNoise noise) { this.noise = noise; source = Source(host, true); }

            /// <summary>Gets there in a tenth of a second.</summary>
            public void Set(float volume, float pitch = 1f, float pan = 0f)
            {
                now = Time.timeScale > 0f ? Mathf.MoveTowards(now, volume, Time.deltaTime * 9f * Mathf.Max(0.12f, Mathf.Max(now, volume))) : volume;
                bool heard = now > 0.003f && (source.clip != null || (source.clip = GodsSounds.Get(noise)) != null);
                if (heard) { source.volume = Mathf.Clamp01(now); source.pitch = Mathf.Clamp(pitch, 0.05f, 3f); source.panStereo = Mathf.Clamp(pan, -1f, 1f); }
                if (heard == source.isPlaying) return;
                if (heard) source.Play(); else source.Pause();
            }
        }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop music, hall, phone, engine;
        readonly Loop[] bulb = new Loop[2], rain = new Loop[2], breath = new Loop[2], whisper = new Loop[2], babble = new Loop[2], falling = new Loop[2];
        readonly AudioSource[] shots = new AudioSource[20];
        readonly bool[] here = new bool[2];
        int nextShot;
        bool shared, dark, looked, sung;
        float lastCount = 99f, lastLeft = 999f;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public GodsAudio(GameObject host)
        {
            GodsSounds.Prepare();
            music = new Loop(host, GodsNoise.Music); hall = new Loop(host, GodsNoise.Hall); phone = new Loop(host, GodsNoise.Phone); engine = new Loop(host, GodsNoise.Engine);
            for (int p = 0; p < 2; p++)
            {
                bulb[p] = new Loop(host, GodsNoise.Bulb); rain[p] = new Loop(host, GodsNoise.Rain); breath[p] = new Loop(host, GodsNoise.Breath);
                whisper[p] = new Loop(host, GodsNoise.Whisper); babble[p] = new Loop(host, GodsNoise.Babble); falling[p] = new Loop(host, GodsNoise.Falling);
            }
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        // ---------------------------------------------------------------- hearing

        void Listen()
        {
            for (int p = 0; p < 2; p++) here[p] = GameManager.ViewportFor(p).HasValue;
            shared = here[0] && here[1];
        }

        /// <summary>How loud something close to this god is: what one does oneself is louder.</summary>
        float Near(int who) => shared || here[who] ? 1f : 0.6f;
        float Pan(int who) => shared ? who == 0 ? -0.45f : 0.45f : 0f;

        void Shot(GodsNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = GodsSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        /// <summary>Close to somebody, or to their planet.</summary>
        void By(int who, GodsNoise n, float volume, float pitch = 1f, float vary = 0.05f) => Shot(n, volume * Near(who), Pan(who), pitch, vary);
        /// <summary>Something only one of them hears.</summary>
        void Own(int who, GodsNoise n, float volume, float pitch = 1f) { if (here[who]) Shot(n, volume, Pan(who), pitch, 0f); }

        // ---------------------------------------------------------------- things that happen

        public void Happen(Creation c, GodsView view, Sim.Event e)
        {
            Listen();
            int who = Mathf.Clamp(e.Who, 0, 1), other = 1 - who;
            switch (e.Kind)
            {
                case Ev.Throw: By(who, GodsNoise.Throw, 0.6f); break;
                case Ev.Caught: By(who, GodsNoise.Catch, 0.85f); break;
                case Ev.Hit: By(other, GodsNoise.Boom, 0.9f, 1f, 0.08f); if (e.Power > 0.1f) By(other, GodsNoise.Scream, 0.5f, 1.05f); break;
                case Ev.Splash: By(other, GodsNoise.Splash, 0.65f); break;
                case Ev.Ice: By(other, GodsNoise.Ice, 0.7f); break;
                case Ev.Bad: By(other, GodsNoise.Bad, 0.6f, 1f, 0f); break;
                case Ev.Good: By(who, GodsNoise.Good, 0.55f, 1f, 0f); By(who, GodsNoise.Cheer, 0.35f); break;
                case Ev.Spread: By(who, GodsNoise.Bad, 0.25f, 1.5f); break;
                case Ev.Shards: By(who, GodsNoise.Shards, 0.5f); break;
                case Ev.Settle: By(who, GodsNoise.Settle, 0.3f, 1f, 0.12f); break;
                case Ev.Gone: By(who, GodsNoise.Gone, 0.4f, 1f, 0.1f); break;
                case Ev.Again: By(who, GodsNoise.Splash, 0.3f, 1.6f); By(who, GodsNoise.Settle, 0.5f, 0.8f); break;
                case Ev.Age: By(who, GodsNoise.Bell, 0.6f, e.N == 3 ? 1.122f : 1f, 0f); By(who, GodsNoise.Cheer, 0.45f); break;
                case Ev.Topple: By(who, GodsNoise.Fall, 0.75f); break;
                case Ev.Abort: By(who, GodsNoise.Fall, 0.85f); Shot(GodsNoise.Scream, 0.4f); break;
                case Ev.Ready: Shot(GodsNoise.Ready, 0.55f, 0f, 1f, 0f); By(who, GodsNoise.Cheer, 0.5f); break;
                case Ev.Launch: Shot(GodsNoise.Launch, 0.95f, 0f, 1f, 0f); break;
                case Ev.Deny: Own(who, GodsNoise.Deny, 0.4f); break;
                case Ev.TimeUp: Shot(GodsNoise.TimeUp, 0.8f, 0f, 1f, 0f); break;
            }
        }

        // ---------------------------------------------------------------- what goes on all the time

        public void Draw(Creation c, GodsView view, bool started, float dt)
        {
            GodsSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            Listen();
            bool on = started && !c.Over;
            for (int p = 0; p < 2; p++)
            {
                var g = c.G[p];
                float near = Near(p) * Master, pan = Pan(p);
                bulb[p].Set(on && g.Act == Act.Sun ? 0.30f * near : 0f, 1f + 0.05f * p, pan);
                rain[p].Set(on && g.Act == Act.Rain ? 0.42f * near : 0f, 1f, pan);
                breath[p].Set(on && g.Act == Act.Ice ? 0.60f * near : 0f, p == 0 ? 1f : 0.88f, pan);
                whisper[p].Set(on && (g.Act == Act.Good || g.Act == Act.Bad) ? 0.60f * near : 0f, g.Act == Act.Good ? 1.15f : 0.85f, pan);
                // One hears one's people better the longer one looks at them
                float talk = Mathf.Clamp01(g.Folk / 30f) * (g.On.Planet == p ? 1f : 0.45f);
                babble[p].Set(on && here[p] ? 0.24f * talk * Master : 0f, 1.25f, pan);
                float close = 0f;
                for (int k = 0; k < Creation.Rocks; k++) if (!c.R[k].Free && c.R[k].From != p) close = Mathf.Max(close, Mathf.Min(1f, c.R[k].Age / c.R[k].Flight));
                falling[p].Set(on && close > 0f ? (0.10f + 0.45f * close * close) * near : 0f, 1.5f - 0.7f * close, pan);
            }
            float count = 0f;
            for (int p = 0; p < 2; p++) if (c.G[p].Count > 0f && (count == 0f || c.G[p].Count < count)) count = c.G[p].Count;
            phone.Set(on && count > 0f ? 0.20f * Master : 0f);
            engine.Set(on && count > 0f && count < 3f ? 0.35f * (1f - count / 3f) * Master : c.Over && c.Launched && c.Since < 4.5f ? 0.5f * Mathf.Clamp01(1f - c.Since / 4.5f) * Master : 0f, 0.8f + 0.1f * Mathf.Max(0f, 3f - count));
            if (on && count > 0f && Mathf.CeilToInt(count) != Mathf.CeilToInt(lastCount)) Shot(GodsNoise.Tick, 0.7f, 0f, count < 3f ? 1.3f : 1f, 0f);
            lastCount = count;
            if (on && c.Left < 10f && Mathf.CeilToInt(c.Left) != Mathf.CeilToInt(lastLeft)) Shot(GodsNoise.Tick, 0.5f, 0f, 0.8f, 0f);
            lastLeft = c.Left;

            // The lights fail, and something has moved
            bool failing = view.Dip < 0.25f;
            if (failing && !dark && on) { Shot(GodsNoise.Flicker, 0.6f); if (Random.value < 0.6f) Shot(GodsNoise.Honk, 0.35f, 0f, 0.9f); }
            dark = failing;
            bool eye = c.Over && c.Since > GodsTour.Third;
            if (eye && !looked) Shot(GodsNoise.Look, 0.95f, 0f, 1f, 0f);
            looked = eye;

            bool song = c.Over && c.Since > 1.6f;
            if (song && !sung && c.Winner >= 0) Shot(here[c.Winner] ? GodsNoise.Won : GodsNoise.Lost, 0.55f, 0f, 1f, 0f);
            sung = song;

            hall.Set(0.22f * Master, 1f);
            float level = c.Over ? Mathf.Clamp01(1f - c.Since / 4f) : count > 0f ? 0.45f : 1f, tape = 1f;
            // The tape nearly stops when the lights do
            tape *= Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(view.Dip * 1.6f));
            if (c.Over) tape *= Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(c.Since / 4f));
            music.Set(0.36f * level * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused), tape);
        }
    }
}
