using Sector.Sim;
using UnityEngine;

namespace Sector
{
    /// <summary>The song, which keeps to the legs of whoever plays here, and everything else one hears.</summary>
    public sealed class SectorAudio
    {
        readonly AudioSource rain, buzz;
        readonly AudioSource[] shots = new AudioSource[14];
        readonly SectorTape tape;
        readonly int who, eyes;
        int nextShot, counted = -99;
        bool was;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        /// <param name="who">Who listens here, or -1 for somebody who only watches: they hear what Player 1 does.</param>
        public SectorAudio(GameObject host, int who)
        {
            this.who = who; eyes = Mathf.Max(0, who);
            SectorSounds.Prepare();
            rain = Source(host, true); buzz = Source(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
            var own = new GameObject("Song"); own.transform.SetParent(host.transform, false); // what it plays is made by a script, and that takes a sound's whole object
            tape = own.AddComponent<SectorTape>();
        }

        public void Reset() { counted = -99; was = false; }

        void Shot(SectorNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.03f)
        {
            var clip = SectorSounds.Get(n);
            if (clip == null || volume < 0.01f || Time.timeScale <= 0f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume * Sfx.Volume);
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = Mathf.Clamp(pan, -0.8f, 0.8f);
            s.Play();
        }

        public void Happen(Match g, in Moment m)
        {
            if (m.Kind == Ev.Win) { Shot(m.Who == eyes ? SectorNoise.Win : SectorNoise.Drop, 0.7f, 0f, 1f, 0f); return; }
            if (m.Who != eyes) // from across the street
            {
                float far = 1f / (1f + Mathf.Abs(g.P[0].At - g.P[1].At) * 0.06f);
                if (m.Kind == Ev.Shot) Shot(SectorNoise.Shot, 0.13f * far, 0.5f, 0.86f); else if (m.Kind == Ev.Fire) Shot(SectorNoise.Fire, 0.22f * far, 0.5f, 0.9f);
                else if (m.Kind == Ev.Zap) Shot(SectorNoise.Zap, 0.25f * far, 0.5f, 0.9f); else if (m.Kind == Ev.Stun) Shot(SectorNoise.Stun, 0.35f * far, 0.5f, 0.92f);
                return;
            }
            switch (m.Kind)
            {
                case Ev.Shot: Shot(SectorNoise.Shot, m.Quality == 3 ? 0.62f : 0.48f, 0f, m.Quality == 3 ? 1f : 0.93f); Shot(SectorNoise.Burst, 0.22f + 0.08f * m.Quality); break;
                case Ev.Dry: Shot(SectorNoise.Dry, 0.5f); break;
                case Ev.Pull: if (m.Quality > 0) Shot(SectorNoise.Pull, 0.45f, 0f, 0.8f + 0.12f * m.Quality, 0f); else Shot(SectorNoise.Dry, 0.45f); break;
                case Ev.Fire: Shot(SectorNoise.Fire, 0.9f, 0f, 1f, 0f); if (m.Much > 5) Shot(SectorNoise.Burst, m.Much >= 9 ? 0.6f : 0.35f, 0f, 0.8f); break;
                case Ev.Load: if (m.Quality > 0) Shot(SectorNoise.Cell, m.Quality == 3 ? 0.75f : 0.6f, 0f, 0.86f + 0.05f * m.Much, 0f); else Shot(SectorNoise.Drop, 0.6f); break;
                case Ev.Shut: Shot(SectorNoise.Shut, 0.75f, 0f, 1f, 0f); break;
                case Ev.Zap: Shot(SectorNoise.Zap, 0.85f); tape.Sag(); break;
                case Ev.Stun: Shot(SectorNoise.Zap, 0.7f); Shot(SectorNoise.Stun, 0.9f, 0f, 1f, 0f); tape.Halt(); break;
            }
        }

        /// <param name="blend">How far it is from the step before to the latest, 0 to 1.</param>
        /// <param name="pace">How fast time goes here.</param>
        public void Update(Match g, SectorView view, float blend, bool open, float pace)
        {
            SectorSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            float time = Time.timeScale * pace, master = Time.timeScale > 0f ? Sfx.Volume : 0f, k = 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime);
            ref var me = ref g.P[eyes];
            if (rain.clip == null && (rain.clip = SectorSounds.Get(SectorNoise.Rain)) != null) rain.Play();
            if (buzz.clip == null && (buzz.clip = SectorSounds.Get(SectorNoise.Buzz)) != null) buzz.Play();
            rain.volume = Mathf.Lerp(rain.volume, master * (open ? 0.07f : 0.16f), k);
            float near = me.Phase == Phase.Run && open ? view.Threat : 0f; // the angry one that is next: louder and higher the closer it is
            buzz.volume = Mathf.Lerp(buzz.volume, master * 0.3f * near, k * 1.6f); buzz.pitch = 0.85f + 0.6f * near;

            float spb = Match.Spb(me), beat = me.Beat - (1f - blend) * Rules.Dt / spb;
            bool counting = me.Phase == Phase.Run && me.Held && beat < me.Until - 0.01f;
            int whole = Mathf.FloorToInt(beat + 0.02f);
            if (counting && open && !me.Down && whole != counted) { Shot(SectorNoise.Tick, 0.55f, 0f, whole == Mathf.FloorToInt(me.Until) - 4 ? 1.33f : 1f, 0f); counted = whole; }
            if (!counting) counted = -99;

            bool on = open && time > 0f && !me.Down && !counting && !(me.Phase == Phase.Run && beat < 0f);
            float bright = me.Phase == Phase.Run ? Mathf.Clamp((me.Speed - Rules.Slow) / 0.2f, 0.25f, 1f) : 1f, loud = 0.95f * Sfx.MusicVolume;
            if (on || was) tape.Say(Song.Second(Song.Beat(me.Phase, me.Leg, beat)), 60f / Song.Tempo / spb * time, bright, loud, on);
            was = on;
        }
    }

    /// <summary>Plays the recording: see Reel. What is heard is made on the sound's own thread.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class SectorTape : MonoBehaviour
    {
        AudioSource source;
        AudioClip song;
        volatile Reel reel;
        double clock, late;
        int rate;
        bool simple;

        void Awake()
        {
            rate = AudioSettings.outputSampleRate;
            AudioSettings.GetDSPBufferSize(out int buffer, out int many);
            late = (double)buffer * many / rate; // until what is made now is heard
            simple = Application.platform == RuntimePlatform.WebGLPlayer; // a browser has no thread for this: there it just plays, a little faster or slower
            source = GetComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = 0f; source.dopplerLevel = 0f; source.priority = 0; source.loop = !simple;
            song = Resources.Load<AudioClip>("DoubleTime/Sector7Loop");
            if (song == null) { enabled = false; return; }
            song.LoadAudioData();
            if (simple) { source.clip = song; return; }
            source.clip = AudioClip.Create("Nothing", rate, 2, rate, false); // something has to play for OnAudioFilterRead to be asked
            source.Play();
        }

        void Update()
        {
            // The sound's clock moves in jumps, one a buffer. This one keeps to it on average, but goes on smoothly
            clock += Time.unscaledDeltaTime;
            double real = AudioSettings.dspTime;
            if (System.Math.Abs(real - clock) > 0.08) clock = real; else clock += (real - clock) * Mathf.Min(1f, Time.unscaledDeltaTime * 1.5f);
            if (reel != null || simple || song.loadState != AudioDataLoadState.Loaded) return;
            var data = new float[song.samples * song.channels];
            if (!song.GetData(data, 0)) { enabled = false; return; }
            reel = new Reel(data, song.channels, song.frequency, Reel.Late(data, song.channels, song.frequency));
        }

        public void Halt() { reel?.Halt(); if (simple) source.Stop(); }
        public void Sag() => reel?.Sag();

        /// <param name="where">Seconds into the recording, now.</param>
        /// <param name="speed">How many of them go by in a second.</param>
        public void Say(float where, float speed, float bright, float loud, bool on)
        {
            source.volume = 1f;
            if (!simple) { reel?.Say(clock, where, speed, bright, loud, on); return; }
            source.volume = loud; source.pitch = Mathf.Max(0.1f, speed);
            if (!on) source.Pause();
            else if (!source.isPlaying || Mathf.Abs(source.time - where) > 0.06f) { source.Play(); source.time = Mathf.Clamp(where, 0f, song.length - 0.1f); }
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            var r = reel;
            if (r == null) System.Array.Clear(data, 0, data.Length); else r.Render(data, channels, AudioSettings.dspTime + late, rate);
        }

        void OnDestroy()
        {
            reel = null;
            if (!simple && source != null && source.clip != null) Destroy(source.clip);
            if (song != null) Resources.UnloadAsset(song);
        }
    }
}
