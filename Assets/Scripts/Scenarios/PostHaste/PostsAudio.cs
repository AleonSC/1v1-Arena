using Posts.Sim;
using UnityEngine;

namespace Posts
{
    /// <summary>What you hear. Each machine works it out for itself from what happens in the game. In slow motion everything sinks.</summary>
    public sealed class PostsAudio
    {
        readonly AudioSource[] once = new AudioSource[14];
        readonly float[] pitches = new float[14];
        readonly AudioSource lake, rise;
        readonly PostsMusic music;
        int next;
        float up, speed = 1f;
        bool came, dropped;

        public PostsAudio(GameObject host)
        {
            AudioSource New(bool loop) { var s = host.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; if (loop) s.volume = 0f; return s; }
            for (int i = 0; i < once.Length; i++) once[i] = New(false);
            lake = New(true);
            rise = New(false);
            music = new PostsMusic(host);
            PostsSounds.Prepare();
        }

        void Say(Noise what, float volume, float pitch = 1f, float side = 0f)
        {
            var clip = PostsSounds.Get(what);
            if (clip == null || volume * Sfx.Volume < 0.01f) return;
            var s = once[next];
            pitches[next] = pitch * Random.Range(0.96f, 1.04f);
            s.Stop();
            s.clip = clip; s.volume = Mathf.Clamp01(volume) * Sfx.Volume; s.pitch = pitches[next] * Mathf.Lerp(0.6f, 1f, speed); s.panStereo = side;
            s.Play();
            next = (next + 1) % once.Length;
        }

        /// <summary>Whoever looks over their own shoulder has themselves on the left, and the other one on the right.</summary>
        static float Side(int who) => GameManager.ViewportFor(who).HasValue ? -0.15f : 0.25f;

        /// <summary>How high each kind of blow sounds: on its way, the ting with its flash, and when it lands.</summary>
        static readonly float[] throws = { 1f, 1f, 1f, 1.22f, 0.84f, 1.1f, 0.85f, 1f }, glints = { 1.12f, 0.9f, 0.7f, 1.35f, 0.82f, 1f, 0.6f, 1f }, hits = { 1f, 1f, 1f, 1.14f, 0.9f, 1f, 0.86f, 1f };

        public void Happen(Game g, Sim.Event e)
        {
            var kind = Game.Kind(e.N);
            float side = Side(e.Who), other = Side(1 - e.Who), own = e.Who == 0 ? 0.97f : 1.05f;
            switch (e.Kind)
            {
                case Ev.Load: Say(Noise.Load, 0.5f, e.N == 1 ? 1.15f : 0.85f, side); break;
                case Ev.Throw:
                    if (kind == Blow.Catch) { Say(Noise.Load, 0.6f, 0.8f, side); break; }
                    Say(kind == Blow.Jab ? Noise.Jab : Stance.Leg(kind) ? Noise.Kick : Noise.Hook, kind == Blow.Jab ? 0.5f : 0.7f, own * throws[(int)kind], side);
                    Say(Noise.Glint, 0.32f, glints[(int)kind], side); // with the flash, and the same for a test jab
                    break;
                case Ev.Hit:
                    Say(kind == Blow.Jab ? Noise.Smack : Stance.Leg(kind) ? Noise.Thump : Noise.Crack, 0.95f, (e.M == 1 ? 0.88f : 1f) * hits[(int)kind], side);
                    if (kind == Blow.Superman || kind == Blow.Knee) Say(Noise.Smack, 0.6f, 0.8f, side);
                    if (e.M == 1) Say(Noise.Crack, 0.6f, 0.75f, side);
                    else if (e.M == 2) Say(Noise.Crack, 0.4f, 1.15f, side);
                    break;
                case Ev.Block:
                    if (e.M == (int)Went.Aimed) { Say(Noise.Bowl, 0.7f, own, side); Say(Noise.Wood, 0.6f, 1.2f, side); }
                    else Say(e.M == (int)Went.Wrong ? Noise.Late : Noise.Wood, e.M == (int)Went.Wrong ? 0.85f : 0.65f, kind == Blow.Kick ? 0.8f : 1f, side);
                    break;
                case Ev.Miss: Say(Noise.By, e.M == 1 ? 0.95f : 0.5f, kind == Blow.Jab ? 1.15f : 0.85f, other); if (e.M == 1) Say(Noise.Slow, 0.45f); break;
                case Ev.Grab: Say(Noise.Late, 0.5f, 1.25f, side); Say(Noise.Load, 0.7f, 0.7f, side); break;
                case Ev.Free: Say(Noise.Wood, 0.8f, 0.8f); Say(Noise.Sway, 0.6f, 1.2f); break;
                case Ev.Catch: Say(Noise.Wood, 0.8f, 1.1f, side); Say(Noise.Creak, 0.8f, 1.1f, side); break;
                case Ev.Dodge: Say(Noise.Sway, 0.4f, own, side); break;
                case Ev.Hop: Say(Noise.Hop, 0.6f, own, side); break;
                case Ev.Out: Say(Noise.Gong, 0.95f, 0.8f); Say(Noise.Creak, 0.7f, 0.8f, side); break;
                case Ev.Splash: Say(Noise.Splash, 1f, 1f, side); break;
                case Ev.Sudden: Say(Noise.Gong, 0.85f, 1.12f); break;
                case Ev.Won: Say(Noise.Roll, 0.6f); break;
            }
        }

        /// <summary>The music of the film: it follows the picture, stands still with it, and rings on after the cut. With that the drums begin.</summary>
        void Film(float at)
        {
            rise.volume = 0.85f * Sfx.MusicVolume;
            if (Time.timeScale <= 0f) { rise.Pause(); return; }
            rise.UnPause();
            if (at < 0f) return;
            if (at < PostsFilm.Cut - 0.05f)
            {
                var clip = PostsSounds.Get(Noise.Rise);
                if (clip == null) return;
                if (rise.clip == null) rise.clip = clip;
                if (!rise.isPlaying) { rise.Play(); rise.time = at; }
                else if (Mathf.Abs(rise.time - at) > 0.12f) rise.time = at;
            }
            // Skipped to the cut: on to what rings after it.
            else if (rise.isPlaying && rise.clip != null && at - rise.time > 0.4f)
            {
                if (at < rise.clip.length - 0.05f) rise.time = at; else rise.Stop();
            }
            if (!dropped && at > PostsFilm.Cut - 0.25f) dropped = music.Drop(Mathf.Max(0f, PostsFilm.Cut - at));
        }

        /// <summary>film: how far the one before the round is, or below 0.</summary>
        public void Draw(Game g, bool started, float film, float dt, float real)
        {
            Film(film);
            if (!came && started && PostsSounds.Get(Noise.Gong) != null) { came = true; if (g.Tick < 60) Say(Noise.Gong, 0.7f); }
            // How fast time goes, as heard. The joiner's own clock never slows down, so it goes by what it is shown
            if (real > 0f) speed = Mathf.MoveTowards(speed, Mathf.Clamp01(dt / Mathf.Max(real, 0.001f)), real * 6f);
            float least = Mathf.Min(g.F[0].Health, g.F[1].Health);
            music.Draw(g.Sudden || least <= 25f ? 1f : Mathf.InverseLerp(70f, 25f, least) * 0.8f, !started && film < PostsFilm.Cut || g.Over, film >= 0f && film < PostsFilm.Cut, speed, Mathf.Min(0.1f, Time.unscaledDeltaTime));
            for (int i = 0; i < once.Length; i++) if (once[i].isPlaying) once[i].pitch = pitches[i] * Mathf.Lerp(0.6f, 1f, speed);

            up = Mathf.MoveTowards(up, Time.timeScale <= 0f ? 0.3f : 1f, Time.unscaledDeltaTime * 2f);
            if (lake.clip == null) { lake.clip = PostsSounds.Get(Noise.Lake); if (lake.clip != null) lake.Play(); }
            lake.volume = up * Sfx.Volume * 0.30f;
            lake.pitch = Mathf.Lerp(0.7f, 1f, speed);
        }
    }
}
