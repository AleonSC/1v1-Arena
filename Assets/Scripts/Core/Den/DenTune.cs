using System;
using System.Threading.Tasks;
using Racing.Procedural;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Den
{
    /// <summary>
    /// The boombox: plays one of the tapes in Soundtracks.cs. Only the one that's on is kept, and the next is worked out on another thread
    /// while the last one fades. The two mixtapes are made here: loops of eight bars at 94 beats a minute, made from nothing like every
    /// sound in the game. One is slow and swinging, with an electric piano; the other is the console's own three voices.
    /// </summary>
    public sealed class DenTune
    {
        internal const int MixRate = Rate;
        const int Rate = 24000, Step = 3830, Bar = Step * 16, Bars = 8, Length = Bar * Bars;
        /// <summary>How many tapes there are. One more than the last is off.</summary>
        public static int Count => Soundtracks.List.Length;
        static readonly int[] Roots = { 45, 41, 48, 43, 45, 41, 38, 40 };
        static readonly bool[] Minor = { true, false, false, false, true, false, true, false };

        // What's in it now, and what is being made for it. They outlive a match, and so the room.
        static AudioClip clip, recording;
        static Task<Samples> work;
        static int held = -1, making = -1, broken = -1;

        readonly AudioSource source;
        float loud;
        int playing = -1;

        public DenTune(GameObject host)
        {
            source = host.AddComponent<AudioSource>();
            source.loop = true; source.playOnAwake = false; source.spatialBlend = 0f; source.volume = 0f;
        }

        /// <summary>That tape can be heard, or is just fading in or out.</summary>
        public bool Plays(int which) => which >= 0 && which == playing;

        /// <summary>which: the number of a tape; anything else is off. near: how loud, 0 to 1.</summary>
        public void Play(int which, float near, float dt)
        {
            bool on = which >= 0 && which < Count && near > 0f;
            loud = Mathf.MoveTowards(loud, on && which == playing ? near : 0f, dt * 1.6f);
            if (loud <= 0f && playing >= 0 && !(on && which == playing)) { source.Stop(); source.clip = null; playing = -1; }
            if (on && playing < 0 && Ready(which)) { source.clip = clip; source.Play(); playing = which; }
            source.volume = 0.30f * loud * Sfx.MusicVolume;
        }

        /// <summary>It's in `clip`. If not, that gets going: nothing may be playing then.</summary>
        static bool Ready(int which)
        {
            if (held == which && clip != null) return true;
            if (work == null)
            {
                if (which == broken) return false;
                var tape = Soundtracks.List[which];
                if (tape.File != null)
                {
                    if (recording == null) { recording = Resources.Load<AudioClip>(tape.File); if (recording != null) recording.LoadAudioData(); }
                    if (recording == null || recording.loadState == AudioDataLoadState.Failed) { broken = which; return false; }
                    if (recording.loadState != AudioDataLoadState.Loaded) return false;
                    var data = new float[recording.samples * recording.channels]; int channels = recording.channels, rate = recording.frequency;
                    bool read = recording.GetData(data, 0);
                    Resources.UnloadAsset(recording); recording = null;
                    if (!read) { broken = which; return false; }
                    work = Begin(() => Soundtracks.Level(Soundtracks.Trimmed(data, channels, rate)));
                }
                else work = Begin(() => Soundtracks.Render(tape));
                making = which;
            }
            if (!work.IsCompleted) return false;
            var done = work; work = null;
            if (done.IsFaulted) { broken = making; Debug.LogException(done.Exception); return false; }
            if (making != which) return false; // they've changed their minds: now the right one
            if (clip != null) Object.Destroy(clip);
            var s = done.Result;
            clip = AudioClip.Create("Boombox", s.data.Length / s.channels, s.channels, s.rate, false);
            clip.SetData(s.data, 0);
            clip.hideFlags = HideFlags.DontUnloadUnusedAsset;
            held = which;
            return true;
        }

        static Task<Samples> Begin(Func<Samples> make)
        {
            if (Application.platform != RuntimePlatform.WebGLPlayer) return Task.Run(make);
            try { return Task.FromResult(make()); } // has no threads
            catch (Exception e) { return Task.FromException<Samples>(e); }
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static double Hz(int note) => 440.0 * Math.Pow(2, (note - 69) / 12.0);
        static float Sin(double turns) => (float)Math.Sin(turns * 2 * Math.PI);
        static float Exp(double v) => (float)Math.Exp(v);

        internal static float[][] Mixtape()
        {
            float[] slow = new float[Length], chip = new float[Length];
            var rng = new System.Random(9);
            float Noise() => (float)rng.NextDouble() * 2f - 1f;
            int Swing(int step) => step * Step + (step % 2 == 1 ? Step / 5 : 0); // every other sixteenth drags

            void Kick(float[] to, int at, float how)
            {
                for (int i = 0; i < Rate / 2; i++) { double t = i / (double)Rate; to[(at + i) % Length] += (Sin(48 * t + 2.2 * (1 - Math.Exp(-t * 32))) * Exp(-t * 9) + Noise() * Exp(-t * 220) * 0.3f) * how; }
            }
            void Snare(float[] to, int at, float how)
            {
                float low = 0f;
                for (int i = 0; i < Rate / 3; i++) { double t = i / (double)Rate; float n = Noise(); low += (n - low) * 0.5f; to[(at + i) % Length] += ((n - low * 0.4f) * Exp(-t * 19) * 0.55f + Sin(188 * t) * Exp(-t * 26) * 0.6f) * how; }
            }
            void Hat(float[] to, int at, float how, double decay)
            {
                float was = 0f;
                for (int i = 0; i < Rate / 6; i++) { float n = Noise(); to[(at + i) % Length] += (n - was) * 0.5f * Exp(-i / (double)Rate * decay) * how; was = n; }
            }
            void Bass(float[] to, int at, int note, double steps, float how)
            {
                int n = (int)(steps * Step); double hz = Hz(note);
                for (int i = 0; i < n; i++) { double t = i / (double)Rate; float edge = Math.Min(1f, i / 90f) * Math.Min(1f, (n - i) / 500f); to[(at + i) % Length] += (float)Math.Tanh(Sin(hz * t) * 1.5 + Sin(hz * 2 * t) * 0.25) * Exp(-t * 1.2) * edge * how; }
            }
            void Keys(float[] to, int at, int note, double steps, float how)
            {
                int n = (int)(steps * Step); double hz = Hz(note);
                for (int i = 0; i < n + 1400; i++)
                {
                    double t = i / (double)Rate; float off = i < n ? 1f : Exp(-(i - n) / 380.0);
                    to[(at + i) % Length] += Sin(hz * t + 0.22 * Exp(-t * 5) * Sin(hz * t) + 0.05 * Exp(-t * 14) * Sin(hz * 14 * t)) * (0.8f + 0.2f * Sin(4.6 * t)) * Exp(-t * 1.7) * Math.Min(1f, i / 60f) * off * how;
                }
            }
            void Pulse(float[] to, int at, int note, double steps, double duty, float how, double wobble)
            {
                int n = (int)(steps * Step); double hz = Hz(note), p = 0;
                for (int i = 0; i < n; i++)
                {
                    double t = i / (double)Rate; p += hz * (1 + wobble * 0.006 * Math.Sin(t * 36) * Math.Min(1, t * 5)) / Rate;
                    to[(at + i) % Length] += (p - Math.Floor(p) < duty ? 1f : -1f) * Exp(-t * 3) * Math.Min(1f, i / 30f) * Math.Min(1f, (n - i) / 200f) * how;
                }
            }

            int[] lead = { 0, -1, 3, -1, 5, 3, -1, 7, -1, 5, -1, 3, 0, -1, -2, -1 }, answer = { 7, -1, -1, 5, -1, 3, 5, -1, 0, -1, 3, -1, -2, 0, -1, -1 };
            for (int b = 0; b < Bars; b++)
            {
                int at = b * Bar, root = Roots[b], third = Minor[b] ? 3 : 4;
                // Side A: swinging drums, a round bass and soft chords.
                foreach (int s in new[] { 0, 7, 10 }) Kick(slow, at + Swing(s), s == 0 ? 0.85f : 0.65f);
                if (b % 4 == 3) Kick(slow, at + Swing(13), 0.6f);
                Snare(slow, at + Swing(4), 0.55f); Snare(slow, at + Swing(12), 0.55f);
                if (b % 2 == 1) Snare(slow, at + Swing(15), 0.16f);
                for (int s = 0; s < 16; s++) Hat(slow, at + Swing(s), s % 4 == 2 ? 0.20f : 0.10f, s % 8 == 6 ? 16 : 60);
                Bass(slow, at, root - 12, 3, 0.42f); Bass(slow, at + Swing(7), root - 12, 2, 0.36f); Bass(slow, at + Swing(10), root - 5, 2, 0.30f); Bass(slow, at + Swing(14), root, 1.6, 0.26f);
                foreach (int n in new[] { 12, 12 + third, 19, 22 + (Minor[b] ? 0 : 1), 26 }) { Keys(slow, at + Swing(1), root + n, 5, 0.075f); Keys(slow, at + Swing(9), root + n, 4, 0.055f); }
                if (b % 4 >= 2) foreach (var (s, n) in new[] { (3, 31), (6, 29), (11, 26) }) Keys(slow, at + Swing(s), root + n, 2, 0.06f);

                // Side B: two pulses and a triangle, as the console would.
                Kick(chip, at, 0.6f); Kick(chip, at + 6 * Step, 0.45f); Kick(chip, at + 10 * Step, 0.5f); Snare(chip, at + 4 * Step, 0.4f); Snare(chip, at + 12 * Step, 0.4f);
                for (int s = 0; s < 16; s += 2) Hat(chip, at + s * Step, 0.12f, 70);
                int[] tune = b % 2 == 0 ? lead : answer;
                for (int s = 0; s < 16; s++)
                {
                    Bass(chip, at + s * Step, root - 12 + (s % 4 == 2 ? 12 : 0), 0.8, s % 2 == 0 ? 0.26f : 0.12f);
                    Pulse(chip, at + s * Step, root + 12 + new[] { 0, third, 7, 12 }[s % 4], 0.9, 0.125, 0.045f, 0);
                    if (tune[s] == -1) continue;
                    int note = tune[s] == 3 ? third : tune[s];
                    Pulse(chip, at + s * Step, root + 24 + note, 1.7, 0.25, 0.085f, 1);
                }
            }
            foreach (var all in new[] { slow, chip })
                for (int i = 0; i < Length; i++) all[i] = (float)Math.Tanh(all[i] * 0.95);
            return new[] { slow, chip };
        }
    }
}
