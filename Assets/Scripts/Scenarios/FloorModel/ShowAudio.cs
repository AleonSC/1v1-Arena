using System.Collections.Generic;
using Showroom.Sim;
using UnityEngine;

namespace Showroom
{
    /// <summary>
    /// Plays what happens, louder the closer it is to whoever hears it, and from the side it comes from: the guard finds the other one by
    /// ear as much as by eye. The music gets fuller the shorter the night is; when the flashlight comes near the furniture it steps back.
    /// </summary>
    public sealed class ShowAudio
    {
        readonly AudioSource bass, vibes, room;
        readonly List<AudioSource> voices = new List<AudioSource>();
        float walked, paced, music, high, last = -9f;
        bool lit, playing;

        public ShowAudio(GameObject on)
        {
            AudioSource Loop(float volume) { var s = on.AddComponent<AudioSource>(); s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f; s.volume = volume; return s; }
            bass = Loop(0f); vibes = Loop(0f); room = Loop(0f);
            for (int i = 0; i < 10; i++) { var s = Loop(1f); s.loop = false; voices.Add(s); }
            ShowSounds.Prepare();
        }

        public void Reset() { walked = paced = 0f; lit = false; }

        void Play(ShowNoise what, float volume, float pan = 0f, float pitch = 1f)
        {
            var clip = ShowSounds.Get(what);
            if (clip == null || volume < 0.01f) return;
            var free = voices[0];
            foreach (var v in voices) if (!v.isPlaying) { free = v; break; }
            free.Stop();
            free.clip = clip; free.volume = Mathf.Clamp01(volume) * Sfx.Volume; free.panStereo = Mathf.Clamp(pan, -0.9f, 0.9f); free.pitch = pitch;
            free.Play();
        }

        /// <summary>From somewhere in the store. far: how many metres it's heard.</summary>
        void Play(ShowNoise what, float volume, Vector2 at, ShowView view, float far, float pitch = 1f)
        {
            var ears = view.Guards ? view.GuardAt : view.HiderAt;
            var d = new Vector2(at.x - ears.x, at.y - ears.z);
            float near = Mathf.Clamp01(1f - d.magnitude / far), a = view.Yaw * Mathf.Deg2Rad;
            float side = d.magnitude < 0.4f ? 0f : (d.x * Mathf.Cos(a) - d.y * Mathf.Sin(a)) / d.magnitude;
            Play(what, volume * near * near, side * 0.8f, pitch);
        }

        public void Happen(Match g, ShowView view, in Sim.Event e, bool guard)
        {
            switch (e.Kind)
            {
                case Ev.Dark: Play(ShowNoise.Lights, 0.9f); break;
                case Ev.On: case Ev.Off: Play(ShowNoise.Click, 0.55f, g.Guard, view, 22f, e.Kind == Ev.On ? 1.06f : 0.94f); break;
                case Ev.Empty: Play(ShowNoise.Click, 0.7f, g.Guard, view, 22f, 0.6f); break;
                case Ev.Plug: if (guard) Play(ShowNoise.Charge, 0.35f); break;
                case Ev.Full: if (guard) Play(ShowNoise.Charge, 0.4f, 0f, 1.5f); break;
                case Ev.Wrong: Play(ShowNoise.Wrong, 0.7f); break;
                case Ev.Nothing: if (guard) Play(ShowNoise.Click, 0.25f, 0f, 0.5f); break;
                case Ev.Throw: if (!guard) Play(ShowNoise.Throw, 0.6f); break;
                case Ev.Thump: Play(ShowNoise.Thump, 1f, e.At, view, 32f); break;
                case Ev.Creak: Play(ShowNoise.Creak, 1f, e.At, view, 45f, 0.92f + 0.16f * Random.value); break;
                case Ev.Hurry: Play(ShowNoise.Click, 0.5f, 0f, e.N % 2 == 0 ? 0.8f : 0.7f); break;
                case Ev.Over: Play((guard ? g.Guards : 1 - g.Guards) == g.Winner ? ShowNoise.Won : ShowNoise.Lost, 0.6f); break;
            }
        }

        /// <summary>Once every picture.</summary>
        public void Update(Match g, ShowView view, bool open, bool guard)
        {
            ShowSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            float dt = Time.unscaledDeltaTime * 0.5f, master = Time.timeScale > 0f ? 1f : 0.4f;
            if (!playing && ShowSounds.Get(ShowNoise.Tiptoe) != null && ShowSounds.Get(ShowNoise.Vibes) != null)
            {
                bass.clip = ShowSounds.Get(ShowNoise.Tiptoe); vibes.clip = ShowSounds.Get(ShowNoise.Vibes);
                double at = AudioSettings.dspTime + 0.1; // both at the very same moment, and never again
                bass.PlayScheduled(at); vibes.PlayScheduled(at);
                playing = true;
            }
            music = Mathf.MoveTowards(music, g.Over ? 0f : !guard && g.Lit ? 0.16f : 0.42f, dt);
            high = Mathf.MoveTowards(high, g.Lights || g.Left < 60f ? 0.8f : 0f, dt);
            bass.volume = music * master * Sfx.MusicVolume; vibes.volume = music * high * master * Sfx.MusicVolume;
            if (room.clip == null && (room.clip = ShowSounds.Get(ShowNoise.Room)) != null) room.Play();
            room.volume = 0.2f * master * Sfx.Volume;
            if (!open || Time.timeScale <= 0f) return;

            // Steps: running furniture is heard far away, walking furniture only close by
            bool loudly = g.Speed > 2f;
            float step = loudly ? 0.62f : 0.36f;
            if (g.Walked < walked) walked = g.Walked;
            if (g.Walked - walked > step) { walked = g.Walked; Play(ShowNoise.Knock, guard ? loudly ? 1f : 0.5f : loudly ? 0.6f : 0.3f, g.At, view, loudly ? 16f : 4.5f, 0.9f + 0.25f * Random.value); }
            float stride = g.Pace > 3.2f ? 0.95f : 0.68f;
            if (g.Paced < paced) paced = g.Paced;
            if (g.Paced - paced > stride) { paced = g.Paced; Play(ShowNoise.Boot, guard ? 0.22f : 0.8f, g.Guard, view, 15f, 0.92f + 0.16f * Random.value); }

            if (!guard && !g.Over && g.Lit && !lit && Time.time - last > 1.2f) { last = Time.time; Play(ShowNoise.Seen, 0.5f); }
            lit = g.Lit;
        }
    }
}
