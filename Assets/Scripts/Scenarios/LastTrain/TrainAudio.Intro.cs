using System;
using System.Threading;
using UnityEngine;

namespace Train
{
    // The intro's sound, and nothing else while that plays.
    public sealed partial class TrainAudio
    {
        const float Loud = 0.75f;

        AudioSource introMusic, introSounds;
        volatile TrainIntroSound mixed;
        float introAt = -1f, stopped;
        bool mixing;
        volatile bool left;

        /// <summary>Has it made in the background: call it well before the intro.</summary>
        public void PrepareIntro()
        {
            if (mixing) return;
            mixing = true;
            introMusic = Source(guitar.gameObject, false); introSounds = Source(guitar.gameObject, false);
            if (Application.platform == RuntimePlatform.WebGLPlayer) Mix(); // has no threads
            else new Thread(Mix) { IsBackground = true, Name = "Last Train's intro", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        void Mix()
        {
            try { var made = TrainIntroSound.Make(); if (!left) mixed = made; }
            catch (Exception e) { Debug.LogException(e); }
        }

        static AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length / 2, 2, TrainIntroSound.Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Keeps both halves in step with the picture, and stops them while it stands still.</summary>
        public void Intro(float at)
        {
            TrainSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            foreach (var s in new[] { guitar, drums, rails, wind, roar }) s.volume = 0f;
            var mix = mixed;
            if (mix == null || introMusic == null) return;
            if (introMusic.clip == null) { introMusic.clip = Clip("Intro music", mix.Music); introSounds.clip = Clip("Intro sounds", mix.Sounds); }
            stopped = at > introAt + 1e-4f ? 0f : stopped + Time.unscaledDeltaTime;
            introAt = at;
            introMusic.volume = Loud * Sfx.MusicVolume; introSounds.volume = Loud * Sfx.Volume;
            bool still = Time.timeScale <= 0f || stopped > 0.15f;
            Follow(introMusic, at, still); Follow(introSounds, at, still);
        }

        static void Follow(AudioSource s, float at, bool still)
        {
            if (still || at >= s.clip.length - 0.05f) { if (s.isPlaying) s.Pause(); return; }
            if (!s.isPlaying) { s.time = at; s.Play(); }
            else if (Mathf.Abs(s.time - at) > 0.2f) s.time = at;
        }

        public void LeaveIntro()
        {
            left = true;
            foreach (var s in new[] { introMusic, introSounds })
            {
                if (s == null) continue;
                if (s.clip != null) UnityEngine.Object.Destroy(s.clip);
                UnityEngine.Object.Destroy(s);
            }
            introMusic = introSounds = null; mixed = null;
        }
    }
}
