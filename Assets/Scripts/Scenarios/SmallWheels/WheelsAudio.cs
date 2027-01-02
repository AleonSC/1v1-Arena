using UnityEngine;
using Wheels.Sim;

namespace Wheels
{
    /// <summary>The sound of it: small wheels on wood, a spray can, and a radio in the corner.</summary>
    public sealed class WheelsAudio
    {
        readonly AudioSource[] roll = new AudioSource[2], grind = new AudioSource[2], shots = new AudioSource[16];
        readonly AudioSource music;
        int next;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public WheelsAudio(GameObject host)
        {
            WheelsSounds.Prepare();
            for (int i = 0; i < 2; i++) { roll[i] = Source(host, true); grind[i] = Source(host, true); }
            music = Source(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        /// <summary>How loud somebody is, and from which side: in full for whoever the camera is with, by distance for the other.</summary>
        static float Hear(WheelsView view, int who, out float pan)
        {
            pan = 0f;
            if (who == view.Watched) return 1f;
            var d = view.Hands[who].At - view.Camera.transform.position;
            pan = Mathf.Clamp(Vector3.Dot(d.normalized, view.Camera.transform.right), -1f, 1f) * 0.6f;
            return 0.7f / (1f + d.sqrMagnitude / 110f);
        }

        static void Loop(AudioSource s, WheelsNoise n, float volume, float pitch, float pan)
        {
            if (s.clip == null && (s.clip = WheelsSounds.Get(n)) == null) return;
            s.volume = Mathf.Lerp(s.volume, volume, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            s.pitch = pitch; s.panStereo = pan;
            bool heard = volume > 0.002f || s.volume > 0.004f;
            if (heard && !s.isPlaying) s.Play(); else if (!heard && s.isPlaying) s.Pause();
        }

        void Shot(WheelsNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = WheelsSounds.Get(n);
            if (clip == null || volume < 0.01f || Time.timeScale <= 0f) return;
            var s = shots[next++ % shots.Length];
            s.clip = clip; s.volume = Mathf.Clamp01(volume * Sfx.Volume); s.pitch = pitch * (1f + Random.Range(-vary, vary)); s.panStereo = pan;
            s.Play();
        }

        public void Happen(Game g, WheelsView view, in Moment m)
        {
            float near = Hear(view, m.Who, out float pan);
            bool mine = m.Who == view.Watched;
            switch (m.What)
            {
                case What.Push: Shot(WheelsNoise.Push, 0.35f * near, pan); break;
                case What.Hop: Shot(WheelsNoise.Pop, 0.6f * near, pan); break;
                case What.Launch: if (m.Much > 0.8f) Shot(WheelsNoise.Pop, 0.25f * near, pan, 0.8f); break;
                case What.Land: Shot(WheelsNoise.Land, Mathf.Clamp(0.3f + m.Much * 0.3f, 0.3f, 0.85f) * near, pan); break;
                case What.Sloppy: Shot(WheelsNoise.Land, 0.7f * near, pan, 0.75f); break;
                case What.Kick: Shot(WheelsNoise.Flip, 0.45f * near, pan); break;
                case What.Shove: Shot(WheelsNoise.Shove, 0.45f * near, pan); break;
                case What.Spin: case What.Grab: Shot(WheelsNoise.Spin, 0.35f * near, pan); break;
                case What.Grind: case What.Off: Shot(WheelsNoise.Clack, 0.5f * near, pan); break;
                case What.Tag: Shot(WheelsNoise.Spray, 0.5f * Mathf.Max(near, 0.3f), pan); break;
                case What.Bank: if (mine) Shot(WheelsNoise.Bank, 0.4f, 0f, 1f, 0f); break;
                case What.Crash: Shot(WheelsNoise.Crash, 0.85f * near, pan); break;
                case What.Lost: Shot(WheelsNoise.Fall, 0.5f * near, pan, 1f, 0f); break;
                case What.Knock: Shot(WheelsNoise.Knock, 0.8f); break;
                case What.Bounce: Shot(WheelsNoise.Knock, 0.45f, 0f, 1.4f); break;
                case What.Finish: Shot(WheelsNoise.Home, mine ? 0.55f : 0.3f, 0f, mine ? 1f : 0.79f, 0f); break;
                case What.Time: Shot(WheelsNoise.Time, 0.5f, 0f, 1f, 0f); break;
            }
        }

        public void Update(Game g, WheelsView view, bool open)
        {
            WheelsSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            float on = Time.timeScale > 0f ? Sfx.Volume : 0f;
            for (int p = 0; p < 2; p++)
            {
                ref var r = ref g.R[p];
                float near = Hear(view, p, out float pan), v = Mathf.Clamp01(r.Speed / Rules.Sprint);
                Loop(roll[p], WheelsNoise.Roll, open && r.State == State.Ride ? on * near * 0.4f * v : 0f, 0.6f + 0.6f * v, pan);
                Loop(grind[p], WheelsNoise.Grind, r.State == State.Grind ? on * near * 0.4f : 0f, 0.9f + 0.02f * r.Speed, pan);
            }
            Loop(music, WheelsNoise.Music, Sfx.MusicVolume * (open ? 0.32f : 0.2f) * (Time.timeScale > 0f ? 1f : 0.4f), 1f, 0f);
        }
    }
}
