using Fair.Sim;
using UnityEngine;
using Event = Fair.Sim.Event;

namespace Fair
{
    /// <summary>
    /// What you hear: a sound for whatever happens, people who'd rather be elsewhere, water, and the band. Each machine works it out for
    /// itself from the pictures it shows; with two of them, whoever is nearer to it hears it.
    /// </summary>
    public sealed class FairAudio
    {
        readonly AudioSource[] once = new AudioSource[16];
        readonly AudioSource panic, water;
        readonly FairMusic music;
        int next, told = 99;
        float up, drilled = FairShow.Ready;
        bool began, rose, rang, topped;

        public FairAudio(GameObject host)
        {
            AudioSource New(bool loop) { var s = host.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; if (loop) s.volume = 0f; return s; }
            for (int i = 0; i < once.Length; i++) once[i] = New(false);
            panic = New(true); water = New(true);
            music = new FairMusic(host);
            FairSounds.Prepare();
        }

        /// <summary>Everything from the start again.</summary>
        public void Reset(bool arrived) { began = arrived; rose = rang = topped = false; told = 99; }

        /// <summary>How loud something is where it is heard best, 0 to 1, and on which side: -1 to 1.</summary>
        static float Heard(Vector3 at, FairEye[] eyes, float reach, out float side)
        {
            float best = 0f;
            side = 0f;
            foreach (var e in eyes)
            {
                if (!e.On) continue;
                Vector3 to = at - e.Seen.Eye;
                float far = to.magnitude, loud = 1f / (1f + far / reach * (far / reach));
                if (loud <= best) continue;
                best = loud;
                side = e.Part.width < 0.9f ? (e.Part.x > 0f ? 0.4f : -0.4f) : 0.7f * Vector3.Dot(e.Seen.Turn * Vector3.right, to) / Mathf.Max(5f, far);
            }
            return best;
        }

        void Say(Noise what, float volume, float pitch = 1f, float side = 0f)
        {
            var clip = FairSounds.Get(what);
            if (clip == null || volume * Sfx.Volume < 0.01f) return;
            var s = once[next];
            next = (next + 1) % once.Length;
            s.Stop();
            s.clip = clip; s.volume = Mathf.Clamp01(volume) * Sfx.Volume; s.pitch = pitch; s.panStereo = side;
            s.Play();
        }

        public void Hear(Game g, Event e, FairEye[] eyes)
        {
            void Here(Noise what, float volume, float pitch = 1f, float reach = 12f) => Say(what, volume * Heard(e.At, eyes, reach, out float side), pitch * Random.Range(0.97f, 1.03f), side);
            // By whoever does it, not by where it ends up
            void By(Noise what, float volume, float pitch = 1f, float reach = 12f) => Say(what, volume * Heard(g.P[Mathf.Clamp(e.Who, 0, 1)].Pos + Vector3.up, eyes, reach, out float side), pitch * Random.Range(0.97f, 1.03f), side);
            float own = e.Who == 0 ? 0.95f : 1.07f;
            switch (e.Kind)
            {
                case Ev.Shot: By(Noise.Shot, 0.62f, own, 14f); break;
                case Ev.Click: By(Noise.Click, 0.6f, own); break;
                case Ev.Reload: By(Noise.Reload, 0.55f, own); break;
                case Ev.Loaded: By(Noise.Loaded, 0.5f, own); break;
                case Ev.Pop: Here(Noise.Pop, 0.8f, Random.Range(0.85f, 1.2f) * (e.N >= 30 ? 1.25f : 1f), 14f); if (e.N >= 30) Here(Noise.Tick, 0.5f, 1.5f, 14f); break;
                case Ev.Stray: if (g.At == 3) Here(Noise.Bonk, 0.7f, 1.5f, 24f); else Here(Noise.Pop, 0.8f, 0.9f, 24f); break;
                case Ev.Ghost: Here(Noise.Harp, 0.5f, 1.06f, 14f); break;
                case Ev.Hat: Here(Noise.Whistle, 0.75f, 1f, 16f); break;
                case Ev.Cup: Here(Noise.Clang, 0.55f + 0.05f * e.N / 10f, 1.15f - 0.02f * e.N / 10f, 14f); break;
                case Ev.Clown: Here(Noise.Squirt, 0.7f, 0.85f + 0.09f * g.Main[Mathf.Clamp(e.What, 0, 4)].N, 14f); break;
                case Ev.Burst: Here(Noise.Burst, 1f, 1f, 20f); break;
                case Ev.Hole: Here(Noise.Strike, 0.75f, e.N >= 50 ? 1.26f : e.N >= 30 ? 1.12f : 1f, 14f); break;
                case Ev.Swish: By(Noise.Swish, 0.9f); By(Noise.Strike, 0.55f, e.N >= 50 ? 1.26f : 1f); break;
                case Ev.Clunk: Here(Noise.Tick, 0.75f, 0.55f, 16f); break;
                case Ev.Jump: By(Noise.Hop, 0.4f, own); break;
                case Ev.Vault: By(Noise.Hop, 0.45f, 0.8f * own); break;
                case Ev.Land: By(Noise.Thud, 0.4f, own); break;
                case Ev.Dip: By(Noise.Thud, 0.35f, 0.8f); break;
                case Ev.Bounce: By(Noise.Boing, e.N > 0 ? 0.75f : 0.3f, e.N > 0 ? own : 1.25f * own); break;
                case Ev.Head: By(Noise.Bonk, 0.8f, own); By(Noise.Boing, 0.4f, 1.35f); break;
                case Ev.Bump: By(Noise.Slap, 0.7f, 0.9f); break;
                case Ev.Shove: By(Noise.Slap, 0.5f, 1.2f); break;
                case Ev.Shoved: By(Noise.Slap, 0.9f, own); break;
                case Ev.Caught: By(Noise.Scream, 0.5f, 1.1f); By(Noise.Whistle, 0.5f, 0.8f); break;
                case Ev.Splash: By(Noise.Splash, 0.6f, own); break;
                case Ev.Crash: By(Noise.Crash, 0.85f, own); break;
                case Ev.Ramp: By(Noise.Up, 0.5f, 0.8f * own); break;
                case Ev.Grab: By(Noise.Grab, 0.5f, own); break;
                case Ev.Knocked: By(Noise.Bonk, 0.9f, 0.8f); break;
                case Ev.Perched: By(Noise.Card, 0.4f, own); break;
                case Ev.Off: By(Noise.Fall, 0.6f, own); break;
                case Ev.Flat: By(Noise.Flat, 0.95f, own); break;
                case Ev.Arrive: if (e.N > 0 && e.What < 5) Say(Noise.Hurry, 0.32f); break;
                case Ev.Wave: Here(Noise.Clang, 0.4f, 1.35f, 16f); break;
                case Ev.Cleared: Say(Noise.Card, 0.6f); Say(e.N == 0 ? Noise.Scream : e.N == 2 ? Noise.Splash : Noise.Crash, 0.8f, e.N == 2 ? 0.7f : 0.9f); told = 99; break;
                case Ev.Hurry: Say(Noise.Hurry, 0.75f); break;
                case Ev.Sudden: Say(Noise.Card, 0.8f, 0.84f); break;
                case Ev.Pad: By(Noise.Thud, 0.9f, 0.7f); break;
                case Ev.Over: Say(Noise.End, 0.9f); Say(Noise.Cheer, 0.6f); break;
            }
        }

        /// <summary>Once every picture. open: they've been let loose.</summary>
        public void Draw(Game g, FairEye[] eyes, bool open, float drill)
        {
            // Before it starts: the darts go, and the guns come out. One after the other, red on the left
            for (int i = 0; i < 2; i++)
            {
                bool Now(float at) => drilled < at + i * FairShow.Late && drill >= at + i * FairShow.Late;
                if (Now(FairShow.Toss)) Say(Noise.Hop, 0.45f, i == 0 ? 0.95f : 1.07f, i == 0 ? -0.3f : 0.3f);
                if (Now(FairShow.Drawn)) Say(Noise.Loaded, 0.55f, i == 0 ? 0.95f : 1.07f, i == 0 ? -0.3f : 0.3f);
            }
            drilled = drill;
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            bool paused = Time.timeScale <= 0f;
            if (open && !began) { began = true; Say(Noise.Scream, 0.55f); }

            // The hammer is one long joke, and has to be on time
            if (g.Struck < 0f) rose = rang = topped = false;
            else
            {
                if (!rose) { rose = true; if (g.Struck < 0.3f) Say(Noise.Up, 0.85f); }
                if (!rang && g.Struck > FairShow.Rise) { rang = true; if (g.Struck < 1f) { Say(Noise.Ding, 1f); Say(Noise.Cheer, 0.8f, 1.05f); } }
                if (!topped && g.Struck > FairShow.Rise + 1.2f) { topped = true; Say(Noise.Card, 0.8f, 1.12f); }
            }
            // The last few seconds at a stop
            float left = g.Hard ? g.Bell : g.Sudden ? 99f : g.Left;
            int second = left < 0f || g.Over || g.Struck >= 0f ? 99 : Mathf.CeilToInt(left);
            if (second <= 5 && second > 0 && second < told) Say(Noise.Tick, 0.7f, second % 2 == 0 ? 1f : 0.84f);
            told = second;

            float how = g.Hard ? Mathf.Clamp01(g.At * 0.34f) : g.Hurry || g.Sudden ? 1f : g.Left < 40f ? 0.5f : 0f;
            float fast = g.Hard ? 1f + 0.035f * g.At : g.Sudden ? 1.16f : g.Hurry ? 1.10f : 1f;
            bool quiet = g.Over || g.Struck >= 0f;
            music.Draw(open && !quiet, quiet, how, fast, real);

            up = Mathf.MoveTowards(up, paused ? 0f : 1f, real * 3f);
            float fear = !open || quiet ? 0f : !g.Hard ? 0.10f : g.At == 1 ? 0.42f : g.At == 2 ? 0.26f : g.At == 0 ? 0.12f : 0.14f;
            Loop(panic, Noise.Panic, up * Sfx.Volume * fear, 1f, real);
            bool wet = false;
            for (int i = 0; i < 2; i++) if (eyes[i].On && g.P[i].Act == Act.Ride) wet = true;
            Loop(water, Noise.Water, up * Sfx.Volume * (wet ? 0.42f : g.At == 3 ? 0.12f : 0f), 1f, real);
            if (paused) foreach (var s in once) if (s.isPlaying) s.volume = Mathf.MoveTowards(s.volume, 0f, real);
        }

        static void Loop(AudioSource s, Noise what, float volume, float pitch, float dt)
        {
            if (s.clip == null)
            {
                s.clip = FairSounds.Get(what);
                if (s.clip == null) return;
                s.Play();
            }
            s.volume = Mathf.MoveTowards(s.volume, volume, dt * 1.5f);
            s.pitch = pitch;
        }
    }
}
