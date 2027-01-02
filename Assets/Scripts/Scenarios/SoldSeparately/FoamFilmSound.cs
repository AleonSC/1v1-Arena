using System;
using System.Collections.Generic;

namespace Foam
{
    /// <summary>
    /// What FoamFilm sounds like: the game's own three layers of music brought in one after another, with a drum roll, a sweep and one
    /// big chord for the end, and apart from that the yard and its sounds wherever the film asks for them. Made from nothing, like all
    /// the game's sounds: a moment's work for another thread.
    /// </summary>
    public sealed class FoamFilmSound
    {
        public const int Rate = FoamSounds.Rate;
        const int Bar = 3158 * 16; // of FoamMusic's

        /// <summary>One channel each, as long as the film.</summary>
        public float[] Music, Sounds;

        /// <summary>Straight lines between (bar, loudness).</summary>
        static float At(float bar, params float[] keys)
        {
            if (bar <= keys[0]) return keys[1];
            for (int i = 2; i < keys.Length; i += 2)
                if (bar <= keys[i]) return keys[i - 1] + (keys[i + 1] - keys[i - 1]) * (bar - keys[i - 2]) / (keys[i] - keys[i - 2]);
            return keys[keys.Length - 1];
        }

        public static FoamFilmSound Make()
        {
            int n = (int)(FoamFilm.Seconds * Rate);
            var mix = new float[n];
            var layers = new[] { FoamMusic.Groove(), FoamMusic.Band(), FoamMusic.Solo() };
            // Which bar of the game's eight plays in each bar of the film: the last is the one that wants to go home
            int[] bars = { 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 4, 6, 7 };
            int stop = bars.Length * Bar;
            for (int i = 0; i < stop && i < n; i++)
            {
                float b = i / (float)Bar;
                int from = bars[i / Bar] * Bar + i % Bar;
                float edge = Math.Min(1f, Math.Min(i % Bar, Bar - i % Bar) / 90f);
                float groove = At(b, 0f, 0.16f, 3f, 0.34f, 4f, 0.22f, 5f, 0.40f, 7f, 0.42f, 11f, 0.46f, 13f, 0.60f);
                float band = At(b, 2.9f, 0f, 3f, 0.20f, 3.98f, 0.22f, 4f, 0.07f, 4.98f, 0.10f, 5f, 0.36f, 7f, 0.42f, 11f, 0.44f, 13f, 0.66f);
                float solo = At(b, 6.9f, 0f, 7f, 0.30f, 11f, 0.34f, 13f, 0.60f);
                mix[i] = (layers[0][from] * groove + layers[1][from] * band + layers[2][from] * solo) * edge;
            }

            // The roll and the sweep up to the end
            var rng = new Random(5);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            int rise = (int)(FoamFilm.Rise * Rate), hit = (int)(FoamFilm.Title * Rate), gap = (int)(0.10f * Rate);
            for (float at = 0f; at < FoamFilm.Title - FoamFilm.Rise - 0.11f;)
            {
                float u = at / (FoamFilm.Title - FoamFilm.Rise);
                Drum(mix, rise + (int)(at * Rate), 0.06f + 0.42f * u * u, Hiss);
                at += FoamFilm.Bar / (u < 0.5f ? 8f : u < 0.78f ? 16f : 32f);
            }
            var sweep = new FoamSounds.Ringing(Rate);
            double phase = 0;
            for (int i = rise; i < hit - gap; i++)
            {
                float u = (i - rise) / (float)(hit - rise);
                phase += (180 + 900 * u * u) / Rate;
                mix[i] += (sweep.Run(Hiss(), 400 + 4200 * u * u, 1.6f) * 0.55f + FoamSounds.Saw(phase) * 0.07f) * u * u;
            }
            // A breath before it
            for (int i = hit - gap; i < hit; i++) mix[i] *= Math.Max(0f, 1f - (i - (hit - gap)) / 300f);

            // The chord, a kick and a cymbal
            double[] notes = { 28, 40, 47, 52, 56, 59, 64, 71 };
            var phases = new double[notes.Length * 2];
            var box = new FoamSounds.Ringing(Rate);
            double kick = 0;
            float last = 0f, more = 0f;
            for (int i = hit; i < n; i++)
            {
                float t = (i - hit) / (float)Rate, chord = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    double hz = FoamSounds.Hz(notes[k]);
                    phases[k * 2] += hz / Rate; phases[k * 2 + 1] += hz * 1.004 / Rate;
                    chord += FoamSounds.Saw(phases[k * 2]) + FoamSounds.Saw(phases[k * 2 + 1]);
                }
                float v = box.Run((float)Math.Tanh(chord * 0.55f), 3800, 0.8f, true) * 0.62f * FoamSounds.Exp(-t * 1.25f) * Math.Min(1f, t * 600);
                kick += (48 + 180 * FoamSounds.Exp(-t * 40)) / Rate;
                v += FoamSounds.Sin(kick) * FoamSounds.Exp(-t * 7) * 0.9f;
                float noise = Hiss(), high = noise - last; last = noise; float two = high - more; more = high;
                v += two * 0.16f * FoamSounds.Exp(-t * 2.4f);
                mix[i] += v;
            }
            for (int i = 0; i < n; i++) mix[i] = (float)Math.Tanh(mix[i] * 1.05f);

            // The yard, and whatever anybody does in it
            var sounds = new float[n];
            var made = new Dictionary<Noise, float[]>();
            float[] Of(Noise what) => made.TryGetValue(what, out var v) ? v : made[what] = FoamSounds.Make(what);
            var yard = Of(Noise.Yard);
            for (int i = 0; i < n; i++) sounds[i] = yard[i % yard.Length] * At(i / (float)Bar, 0f, 0.38f, 3f, 0.30f, 5f, 0.10f, 13f, 0.08f);
            var film = new FoamFilm(0);
            film.At(FoamFilm.Seconds);
            foreach (var cue in film.Cues)
            {
                var v = Of(cue.What);
                int from = (int)(cue.At * Rate), length = cue.What == Noise.Whine ? Rate / 2 : v.Length;
                for (int i = 0; i < length && from + i < n; i++) sounds[from + i] += v[i] * cue.Loud * 0.55f * Math.Min(1f, (length - i) / 800f);
            }

            // The two keep their balance, and together are as loud as can be. It all fades at the end
            float peak = 1e-4f;
            for (int i = 0; i < n; i++) peak = Math.Max(peak, Math.Abs(mix[i] + sounds[i]));
            for (int i = 0; i < n; i++)
            {
                float much = 0.92f / peak * Math.Min(1f, (n - i) / (Rate * 0.6f));
                mix[i] *= much; sounds[i] *= much;
            }
            return new FoamFilmSound { Music = mix, Sounds = sounds };
        }

        static void Drum(float[] o, int at, float loud, Func<float> hiss)
        {
            var a = new FoamSounds.Ringing(Rate);
            for (int i = 0; i < Rate / 8 && at + i < o.Length; i++)
            {
                float t = i / (float)Rate;
                o[at + i] += (a.Run(hiss(), 2300, 0.8f) * FoamSounds.Exp(-t * 34) + FoamSounds.Sin(205 * t) * FoamSounds.Exp(-t * 40) * 0.7f) * loud;
            }
        }
    }
}
