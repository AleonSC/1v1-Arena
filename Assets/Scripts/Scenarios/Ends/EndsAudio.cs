using Ends.Sim;
using UnityEngine;

namespace Ends
{
    /// <summary>
    /// The sound of the station. Each machine makes its own from the game. Split screen has two pairs of ears and one pair of
    /// speakers, so how far away and from which side a thing is heard is worked out here.
    /// </summary>
    public sealed class EndsAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly EndsNoise noise;

            public Loop(GameObject host, EndsNoise noise) { this.noise = noise; source = Source(host, true); }

            public void Set(float volume, float pitch = 1f, float pan = 0f)
            {
                bool heard = volume > 0.003f && (source.clip != null || (source.clip = EndsSounds.Get(noise)) != null);
                if (heard) { source.volume = Mathf.Clamp01(volume); source.pitch = Mathf.Clamp(pitch, 0.05f, 3f); source.panStereo = pan; }
                if (heard == source.isPlaying) return;
                if (heard) source.Play(); else source.Pause();
            }
        }

        struct Hearer { public int Who; public Vector3 At, Right; public float Side; }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly Loop music, hum, engine, horn;
        readonly Loop[] strap = new Loop[2], air = new Loop[2];
        readonly AudioSource[] shots = new AudioSource[20];
        readonly Hearer[] ears = new Hearer[2];
        readonly Vector3[] headWas = new Vector3[2];
        int earCount, nextShot, turn;
        float duck, quick, lastTick = 999f;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public EndsAudio(GameObject host)
        {
            EndsSounds.Prepare();
            music = new Loop(host, EndsNoise.Music); hum = new Loop(host, EndsNoise.Hum); engine = new Loop(host, EndsNoise.Engine); horn = new Loop(host, EndsNoise.Horn);
            for (int p = 0; p < 2; p++) { strap[p] = new Loop(host, EndsNoise.Ratchet); air[p] = new Loop(host, EndsNoise.Air); }
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        // ---------------------------------------------------------------- hearing

        /// <summary>How loud something is, and from which side, for whoever hears it best. In another room it's fainter.</summary>
        float Hear(Vector3 at, float reach, out float pan)
        {
            float best = 0f;
            pan = 0f;
            for (int i = 0; i < earCount; i++)
            {
                var to = at - ears[i].At;
                float d = Mathf.Max(0f, to.magnitude - 0.8f), v = 1f / (1f + d * d / (reach * reach));
                if (Station.In(at) != Station.In(ears[i].At)) v *= 0.45f;
                if (v <= best) continue;
                best = v;
                pan = Mathf.Clamp(Vector3.Dot(to.normalized, ears[i].Right) * 0.7f * Mathf.Clamp01(d) + ears[i].Side, -1f, 1f);
            }
            return best;
        }

        void Shot(EndsNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = EndsSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        void At(EndsNoise n, Vector3 at, float volume, float reach = 3f, float pitch = 1f, float vary = 0.05f) => Shot(n, volume * Hear(at, reach, out float pan), pan, pitch, vary);

        /// <summary>Something only one of them hears: straight to their own ears.</summary>
        void Own(int who, EndsNoise n, float volume, float pitch = 1f)
        {
            for (int i = 0; i < earCount; i++) if (ears[i].Who == who) Shot(n, volume, ears[i].Side, pitch, 0f);
        }

        void Listen(EndsView view)
        {
            earCount = 0;
            bool shared = GameManager.ViewportFor(0).HasValue && GameManager.ViewportFor(1).HasValue;
            for (int p = 0; p < 2; p++)
                if (GameManager.ViewportFor(p).HasValue)
                {
                    var eye = view.Eye(p).transform;
                    ears[earCount++] = new Hearer { Who = p, At = eye.position, Right = eye.right, Side = shared ? (p == 0 ? -0.4f : 0.4f) : 0f };
                }
        }

        // ---------------------------------------------------------------- things that happen

        /// <summary>How deep things sound: a bag, an item, a plug.</summary>
        static float Voice(Kind k) => k == Kind.Bag ? 0.62f : k == Kind.Plug ? 1.35f : 1f;

        public void Happen(Cleanup c, EndsView view, Sim.Event e)
        {
            Listen(view);
            int who = Mathf.Clamp(e.Who, 0, 1);
            Kind kind = e.Kind == Ev.Take || e.Kind == Ev.Place || e.Kind == Ev.Tight || e.Kind == Ev.Undone || e.Kind == Ev.Bounce || e.Kind == Ev.Loose || e.Kind == Ev.Throw ? c.T[Mathf.Clamp(e.N, 0, Station.Things - 1)].Kind : Kind.Item;
            float deep = Voice(kind);
            switch (e.Kind)
            {
                case Ev.Take: At(EndsNoise.Take, e.At, 0.5f, 2.5f, deep); break;
                case Ev.Place: At(kind == Kind.Plug ? EndsNoise.Plug : EndsNoise.Place, e.At, 0.65f, 3f, kind == Kind.Bag ? 0.7f : 1f); break;
                case Ev.Tight: At(EndsNoise.Buckle, e.At, 0.75f, 3.5f); Own(who, EndsNoise.Good, 0.28f); break;
                case Ev.Undone: At(EndsNoise.Rip, e.At, 0.7f, 4f); break;
                case Ev.Deny: Own(who, EndsNoise.Deny, 0.35f); break;
                case Ev.Throw: At(EndsNoise.Throw, e.At, 0.55f, 3f, kind == Kind.Bag ? 0.7f : 1f); break;
                case Ev.Shove: At(EndsNoise.Throw, e.At, 0.5f, 3f, 1.2f); if (e.N == 1) At(EndsNoise.Thump, e.At, 0.8f, 4f, 1.1f); break;
                case Ev.Kick: At(EndsNoise.Kick, e.At, 0.55f, 3f, who == 0 ? 1f : 1.08f); break;
                case Ev.Grab: At(EndsNoise.Grab, e.At, 0.35f, 2.5f); break;
                case Ev.Dazed: At(EndsNoise.Thump, e.At, 0.85f, 4f); At(EndsNoise.Oof, e.At, 0.6f, 4f, who == 0 ? 1f : 1.12f); break;
                case Ev.Bounce: At(EndsNoise.Knock1 + turn++ % 3, e.At, 0.55f * Mathf.Clamp01((e.Power - 0.8f) / 4f), 3.5f, deep, 0.12f); break;
                case Ev.Loose: At(EndsNoise.Rip, e.At, 0.35f, 3f, 1.25f * deep, 0.1f); break;
                case Ev.Alarm: Own(who, EndsNoise.Alarm, 0.6f); break;
                case Ev.Burn: Shot(EndsNoise.Ignite, 0.9f, 0f, 1f, 0f); duck = 1f; break;
                case Ev.TimeUp: Shot(EndsNoise.TimeUp, 0.8f, 0f, 1f, 0f); break;
                case Ev.Room: Shot(EndsNoise.Radio, 0.45f, 0f, e.N % 2 == 0 ? 1f : 0.98f, 0f); break;
                case Ev.Stamp:
                    Shot(EndsNoise.Stamp, 0.75f);
                    Shot(e.Power > 0.5f ? EndsNoise.Right : EndsNoise.Wrong, 0.5f, who == 0 ? -0.35f : 0.35f, who == 0 ? 1f : 1.122f, 0f);
                    break;
                case Ev.Verdict:
                    if (e.N < 0) { Shot(EndsNoise.Lost, 0.6f, 0f, 1f, 0f); break; }
                    if (earCount == 1) Own(ears[0].Who, ears[0].Who == e.N ? EndsNoise.Won : EndsNoise.Lost, 0.75f); else Shot(EndsNoise.Won, 0.75f, 0f, 1f, 0f);
                    break;
            }
        }

        // ---------------------------------------------------------------- what goes on all the time

        public void Draw(Cleanup c, EndsView view, EndsEye[] eyes, bool started, float dt)
        {
            EndsSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            Listen(view);
            float shake = view.Shake, warn = c.Over ? 0f : c.Warning;
            hum.Set(0.16f * Master);
            engine.Set(0.9f * shake * shake * Master, 0.85f + 0.2f * shake);
            horn.Set(warn > 0f ? 0.32f * Master : 0f);
            for (int p = 0; p < 2; p++)
            {
                var me = c.C[p];
                Vector3 at = me.Pos, head = eyes[p].Camera.transform.position;
                float fast = dt > 0f && started && !c.Over ? Mathf.Min(9f, (head - headWas[p]).magnitude / dt) : 0f, near = Hear(at, 3f, out float pan);
                headWas[p] = head;
                strap[p].Set(me.Busy && !c.Over ? 0.5f * near * Master : 0f, me.Work == Work.Undo ? 0.72f : 0.95f + 0.35f * Mathf.Clamp01(me.Done / c.Needs(me)), pan);
                air[p].Set(0.28f * Mathf.InverseLerp(1.2f, 5.5f, fast) * near * Master, 0.7f + 0.08f * fast, pan);
            }
            if (!c.Over && started && c.Left < 10f && Mathf.CeilToInt(c.Left) != Mathf.CeilToInt(lastTick)) Shot(EndsNoise.Tick, 0.5f, 0f, c.Left < 4f ? 1.25f : 1f, 0f);
            lastTick = c.Left;

            duck = Mathf.MoveTowards(duck, warn > 0f ? 0.45f : 0f, dt * 0.6f);
            quick = Mathf.MoveTowards(quick, !c.Over && c.Left < 30f ? 1f : 0f, dt * 0.4f);
            float level = c.Over ? c.Since >= c.Report.Verdict ? 0.1f : 0.45f : 1f;
            music.Set(0.34f * (1f - 0.6f * duck) * level * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused), 1f + 0.12f * quick);
        }
    }
}
