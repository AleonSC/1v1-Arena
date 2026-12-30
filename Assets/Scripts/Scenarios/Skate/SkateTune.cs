using System;
using Racing.Procedural;

namespace Skate
{
    /// <summary>
    /// The music of a race for the boombox. On the ice every push plays the next note (see SkateAudio); here somebody who never misses
    /// one goes twice round the four chords, the second time with everything on. Runs on another thread.
    /// </summary>
    public static class SkateTune
    {
        const int Rate = Synth.Rate, Every = Rate / 2, Turn = SkateAudio.PerChord * 4, Pushes = Turn * 2, Length = Every * Pushes;

        public static Samples Make()
        {
            var o = new float[Length * 2];
            Samples pluck = SkateSynth.Make(SkateNoise.Pluck), bass = SkateSynth.Make(SkateNoise.Bass), bell = SkateSynth.Make(SkateNoise.Bell),
                kick = SkateSynth.Make(SkateNoise.Kick), snare = SkateSynth.Make(SkateNoise.Snare), hat = SkateSynth.Make(SkateNoise.Hat);

            void Note(Samples s, int at, int semitones, float loud, float pan)
            {
                double pitch = Math.Pow(2, semitones / 12.0);
                int n = (int)((s.data.Length - 1) / pitch);
                for (int i = 0; i < n; i++)
                {
                    double from = i * pitch; int k = (int)from; float part = (float)(from - k), v = (s.data[k] * (1f - part) + s.data[k + 1] * part) * loud;
                    int to = (at + i) % Length * 2;
                    o[to] += v * (1f - pan); o[to + 1] += v * (1f + pan);
                }
            }

            // The chord underneath: each gives way to the next one.
            const int hold = Every * SkateAudio.PerChord, fade = Rate * 3 / 4;
            for (int c = 0; c < 4; c++)
            {
                var chord = SkateSynth.Make(SkateNoise.Chord1 + c).data;
                for (int round = 0; round < 2; round++)
                    for (int i = 0; i < hold + fade; i++)
                    {
                        float up = Math.Min(1f, Math.Min(i, hold + fade - i) / (float)fade), v = chord[i % chord.Length] * up * (round == 0 ? 0.26f : 0.38f);
                        int to = ((round * 4 + c) * hold + i) % Length * 2;
                        o[to] += v; o[to + 1] += v;
                    }
            }
            for (int push = 0; push < Pushes; push++)
            {
                int at = push * Every, step = push % SkateAudio.PerChord, c = push / SkateAudio.PerChord % 4;
                bool all = push >= Turn, left = push % 2 == 0;
                float pan = left ? -0.14f : 0.14f;
                var notes = SkateAudio.notes[c];
                Note(pluck, at, notes[SkateAudio.tune[step]], 0.46f, pan);
                if (step % 4 == 0) Note(bass, at, SkateAudio.basses[c] + (step == 4 ? 12 : 0), 0.5f, 0f);
                if (push >= Turn / 2) Note(left ? kick : snare, at, 0, all ? 0.42f : 0.33f, pan * 0.5f);
                if (!all) continue;
                Note(bell, at, notes[SkateAudio.high[step]], 0.19f, -pan);
                Note(hat, at + Every / 2, 0, 0.22f, 0f);
            }
            for (int i = 0; i < o.Length; i++) o[i] = Synth.Drive(o[i] * 1.4f); // the drums would stand out too much
            return new Samples(o, 2);
        }
    }
}
