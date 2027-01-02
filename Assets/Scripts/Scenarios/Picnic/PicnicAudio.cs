using Picnic.Sim;
using UnityEngine;

namespace Picnic
{
    /// <summary>Plays what one hears on a lawn. Every machine makes its own sounds.</summary>
    public sealed class PicnicAudio
    {
        /// <summary>The same sound again sooner than this only makes noise.</summary>
        const float Apart = 0.04f, ShotsApart = 0.09f;

        readonly AudioSource[] shots = new AudioSource[14];
        readonly AudioSource birds;
        readonly float[] last = new float[(int)Snd.Count];
        readonly int who;
        int next;

        /// <param name="who">Who plays here, or -1.</param>
        public PicnicAudio(GameObject host, int who)
        {
            this.who = who;
            PicnicSounds.Prepare();
            AudioSource Add()
            {
                var s = host.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f;
                return s;
            }
            for (int i = 0; i < shots.Length; i++) shots[i] = Add();
            birds = Add();
            birds.loop = true; birds.volume = 0f;
        }

        public void Play(Snd n, float pan = 0f)
        {
            var clip = PicnicSounds.Get(n);
            float now = Time.unscaledTime;
            if (clip == null || now - last[(int)n] < (n == Snd.Salt || n == Snd.Ketchup ? ShotsApart : Apart)) return;
            last[(int)n] = now;
            var s = shots[next++ % shots.Length];
            s.clip = clip;
            s.volume = 0.6f * Sfx.Volume;
            s.pitch = n == Snd.Ketchup || n == Snd.Squash || n == Snd.Salt ? Random.Range(0.92f, 1.08f) : 1f;
            s.panStereo = pan;
            s.Play();
        }

        public void Happen(in Sim.Event e)
        {
            float pan = e.Side == 0 ? -0.35f : 0.35f;
            switch (e.Kind)
            {
                case Ev.Build: Play(Snd.Build, pan); break;
                case Ev.Gone: Play(Snd.Gone, pan); break;
                case Ev.Stronger: Play(Snd.Up, pan); break;
                case Ev.Shot:
                    switch ((Tool)e.What)
                    {
                        case Tool.Ketchup: Play(Snd.Ketchup, pan); break;
                        case Tool.Salt: Play(Snd.Salt, pan); break;
                        case Tool.Soda: Play(Snd.Soda, pan); break;
                        case Tool.Swatter: Play(Snd.Swatter, pan); break;
                    }
                    break;
                case Ev.Squash: Play(Snd.Squash, pan); break;
                case Ev.Grab: Play(Snd.Grab, pan); break;
                case Ev.Taken: Play(e.N == who ? Snd.Won : Snd.Taken, pan); break;
                case Ev.Back: Play(Snd.Back, pan); break;
                case Ev.Slap: Play(Snd.Slap, pan); break;
                case Ev.Pay: if (e.Side == who) Play(Snd.Pay); break;
                case Ev.Send: Play(Snd.Send, pan); break;
                case Ev.Knock: Play(Snd.Knock, pan); break;
                case Ev.Over: Play(Snd.Over); break;
            }
        }

        public void Update()
        {
            PicnicSounds.Collect();
            if (birds.clip == null && (birds.clip = PicnicSounds.Get(Snd.Birds)) != null) birds.Play();
            birds.volume = Mathf.MoveTowards(birds.volume, Time.timeScale > 0f ? 0.3f * Sfx.Volume : 0f, Time.unscaledDeltaTime);
        }
    }
}
