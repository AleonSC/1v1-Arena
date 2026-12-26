using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Racing.Procedural;
using Strip.Sim;
using UnityEngine;

namespace Strip
{
    /// <summary>
    /// The song a run is driven to, made from its Chart: a band that plays whatever happens, and on top of it the guitar, which has one
    /// note for every tap and a big chord for every shift. The guitar is the player's: StripAudio lets it be heard while they hit the beat.
    ///
    /// Every gear change is a key change, and the band winds up to it: the shift can be heard coming. The recordings begin with the run.
    /// </summary>
    public static class StripMusic
    {
        public const int Rate = 32000;

        /// <summary>The key in first to sixth, as notes (40 is the lowest string of a guitar).</summary>
        static readonly int[] keys = { 40, 42, 44, 45, 47, 49 };
        /// <summary>What the guitar plays, bar by bar and tap by tap, in half tones above the key.</summary>
        static readonly int[][] riffs = { new[] { 0, 3, 5, 7, 5, 3 }, new[] { 12, 10, 7, 5, 7, 10 }, new[] { 0, 3, 5, 6, 5, 3 }, new[] { 7, 10, 12, 15, 12, 10 } };
        /// <summary>Where the bass goes in a bar, eighth by eighth.</summary>
        static readonly int[] walk = { 0, 0, 7, 0, 12, 0, 10, 7 };

        static readonly AudioClip[,] clips = new AudioClip[Rules.MostRuns, 2];
        static readonly Task<float[][]>[] work = new Task<float[][]>[Rules.MostRuns];

        /// <summary>The band (0) or the guitar (1) of a run, or null as long as it is still being recorded. Main thread only.</summary>
        public static AudioClip Get(int run, int part)
        {
            run = Mathf.Clamp(run, 0, Rules.MostRuns - 1);
            if (clips[run, part] != null) return clips[run, part];
            Prepare(run);
            if (!work[run].IsCompleted) return null;
            if (work[run].IsFaulted) { Debug.LogException(work[run].Exception); work[run] = Task.FromResult(new[] { new float[Rate], new float[Rate] }); }
            var song = work[run].Result;
            for (int i = 0; i < 2; i++)
            {
                clips[run, i] = AudioClip.Create($"Strip song {run + 1}.{i}", song[i].Length, 1, Rate, false);
                clips[run, i].SetData(song[i], 0);
                clips[run, i].hideFlags = HideFlags.DontUnloadUnusedAsset; // outlives the scene it was made in
            }
            work[run] = Task.FromResult<float[][]>(null); // the clips have it now
            return clips[run, part];
        }

        /// <summary>Has a run's song recorded in the background. Call it before the run is on.</summary>
        public static void Prepare(int run)
        {
            if (run >= Rules.MostRuns || work[run] != null) return;
            var chart = Chart.Of(run);
            work[run] = Application.platform == RuntimePlatform.WebGLPlayer ? Task.FromResult(Make(chart)) : Task.Run(() => Make(chart)); // that one has no threads
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Hz(int note) => 440f * (float)Math.Pow(2, (note - 69) / 12.0);
        static float Exp(float v) => (float)Math.Exp(v);

        static float[] Shot(float seconds, Func<float, float> at)
        {
            var o = new float[(int)(Rate * seconds)];
            for (int i = 0; i < o.Length; i++) o[i] = at((float)i / Rate) * Math.Min(1f, (o.Length - i) / (Rate * 0.01f));
            return o;
        }

        static void Put(float[] to, float[] what, float when, float loud)
        {
            int at = (int)(when * Rate);
            for (int i = Math.Max(0, -at); i < what.Length && at + i < to.Length; i++) to[at + i] += what[i] * loud;
        }

        /// <summary>A string, plucked hard and sent through a small, angry amplifier.</summary>
        static float[] Pluck(int note, float seconds, float bite, float ring)
        {
            float hz = Hz(note), a = 0f, b = 0.37f;
            var tone = new Filter(900, 0.9f, Rate); var body = new Filter(2300, 1.4f, Rate);
            return Shot(seconds, t =>
            {
                float bend = 1f + 0.012f * Exp(-t * 38f) + 0.0035f * Synth.Sin(5.6f * t) * Math.Min(1f, t * 3f);
                a += hz * bend / Rate; b += hz * bend * 1.004f / Rate;
                float v = (a % 1f) * 2f - 1f + ((b % 1f) < 0.42f ? 0.55f : -0.4f);
                if (((int)(t * Rate) & 15) == 0) tone.Tune(500f + bite * Exp(-t * 7f), 0.9f, Rate);
                tone.Run(v); body.Run(tone.Low);
                return Synth.Drive((tone.Low + body.Band * 0.8f) * 1.7f) * Math.Min(1f, t * 700f) * Exp(-t * ring);
            });
        }

        /// <summary>The band and the guitar. From the start of the run: green comes after chart.Green seconds.</summary>
        public static float[][] Make(Chart chart)
        {
            float beat = chart.Beat;
            int length = (int)((chart.Green + chart.End + 1.5f) * Rate);
            float[] band = new float[length], guitar = new float[length];
            var hiss = new Hiss(91 + chart.Run);

            // ---- What there is to hit
            float p = 0f;
            var kick = Shot(0.34f, t => { p += (48f + 130f * Exp(-t * 42f)) / Rate; return Synth.Drive(1.8f * Synth.Sin(p) * Exp(-t * 11f) + hiss.Next() * 0.35f * Exp(-t * 260f)); });
            var crack = new Filter(1900, 0.9f, Rate);
            var snare = Shot(0.26f, t => { crack.Run(hiss.Next()); return Synth.Drive(crack.Band * 1.7f * Exp(-t * 19f) + crack.High * 0.5f * Exp(-t * 26f) + 0.8f * Synth.Sin(192f * t) * Exp(-t * 30f)); });
            float last = 0f;
            float Bright() { float n = hiss.Next(), v = n - last; last = n; return v; }
            var hat = Shot(0.07f, t => Bright() * Exp(-t * 75f));
            var ride = Shot(0.5f, t => Bright() * Exp(-t * 30f) * 0.7f + (Synth.Sin(3170f * t) + Synth.Sin(4410f * t) + Synth.Sin(5230f * t)) * 0.13f * Exp(-t * 9f));
            var crash = Shot(1.9f, t => (Bright() * 0.9f + (Synth.Sin(2870f * t) + Synth.Sin(3890f * t)) * 0.06f) * Exp(-t * 2.7f));
            var toms = new float[3][];
            for (int k = 0; k < 3; k++) { float hz = 92f + 34f * k; p = 0f; toms[k] = Shot(0.34f, t => { p += hz * (1f + 0.6f * Exp(-t * 30f)) / Rate; return Synth.Drive(1.5f * Synth.Sin(p) * Exp(-t * 10f) + hiss.Next() * 0.15f * Exp(-t * 90f)); }); }
            var stick = Shot(0.06f, t => (Synth.Sin(1750f * t) + 0.6f * Synth.Sin(2630f * t)) * Exp(-t * 90f));

            var strings = new Dictionary<int, float[]>();
            float[] Note(int note) => strings.TryGetValue(note, out var s) ? s : strings[note] = Pluck(note, 0.62f, 3200f, 4.2f);
            var chugs = new Dictionary<int, float[]>();
            float[] Chug(int note) => chugs.TryGetValue(note, out var s) ? s : chugs[note] = Pluck(note, 0.13f, 900f, 22f);
            var basses = new Dictionary<int, float[]>();
            float[] Bass(int note)
            {
                if (basses.TryGetValue(note, out var s)) return s;
                float hz = Hz(note), q = 0f; var tone = new Filter(420, 1.1f, Rate);
                return basses[note] = Shot(0.30f, t => { q += hz / Rate; tone.Run((q % 1f) * 2f - 1f); return Synth.Drive(1.6f * (tone.Low + 0.6f * Synth.Sin(q))) * Math.Min(1f, t * 400f) * Exp(-t * 6.5f); });
            }

            // ---- The way in: sticks, then the whole band on every amber
            for (int i = 0; i < Chart.Intro; i++)
            {
                float at = i * beat;
                if (i < Chart.Intro - Rules.Ambers) { Put(band, stick, at, 0.55f); Put(band, hat, at + beat / 2f, 0.35f); if (i > 0) Put(band, Bass(keys[0] - 12), at, 0.5f); }
                else
                {
                    int k = i - (Chart.Intro - Rules.Ambers);
                    Put(band, kick, at, 0.95f); Put(band, toms[k], at, 0.9f); Put(band, toms[k], at + beat / 2f, 0.6f); Put(band, Bass(keys[0] - 12), at, 0.7f);
                    foreach (int up in new[] { 0, 7 }) Put(guitar, Note(keys[0] + 12 + up + k * 2), at, 0.62f);
                }
            }

            // ---- And off
            int gear = 0;
            for (int bar = 0; bar < Chart.Bars; bar++)
            {
                string what = chart.Bar(bar);
                bool next = gear < Rules.Gears && bar + 1 < Chart.Bars && chart.Bar(bar + 1)[0] == 'S';
                if (what[0] == 'S') gear = Math.Min(Rules.Gears, gear + 1);
                int key = keys[gear - 1], tap = 0;
                var riff = riffs[bar % riffs.Length];
                float start = chart.Green + bar * 4 * beat, half = beat / 2f;
                for (int i = 0; i < 8; i++)
                {
                    float at = start + i * half;
                    // Drums: straight on, busier with every gear, and a roll before the next one.
                    if (i == 0 || i == 4 || gear > 2 && i == 5 || gear > 4 && i == 3) Put(band, kick, at, 0.95f);
                    bool roll = next && i >= 6;
                    if (i == 2 || i == 6 && !next) Put(band, snare, at, 0.8f);
                    if (roll) for (int k = 0; k < 2; k++) { Put(band, snare, at + k * half / 2f, 0.42f + 0.13f * ((i - 6) * 2 + k)); if (gear > 1) Put(band, toms[Math.Min(2, i - 6 + k)], at + k * half / 2f, 0.5f); }
                    Put(band, gear > 3 ? ride : hat, at, i % 2 == 0 ? 0.42f : 0.28f);
                    if (gear > 2) Put(band, hat, at + half / 2f, 0.14f);
                    Put(band, Bass(key - 12 + (roll ? i - 4 : walk[i])), at, 0.72f);
                    Put(band, Chug(key), at, i % 2 == 0 ? 0.20f : 0.14f); Put(band, Chug(key + 7), at, i % 2 == 0 ? 0.16f : 0.10f);
                    if (what[i] == 'S')
                    {
                        Put(band, crash, at, 0.55f);
                        foreach (int up in new[] { 0, 7, 12, 16 }) Put(guitar, Note(key + 12 + up), at, 0.50f);
                    }
                    else if (what[i] == 'x')
                    {
                        int note = key + 12 + riff[tap++ % riff.Length];
                        Put(guitar, Note(note), at, 0.85f); Put(guitar, Note(note + 12), at, 0.22f);
                    }
                }
                // A riser under the roll.
                if (next)
                {
                    var wind = new Filter(500, 2.2f, Rate); float long_ = beat * 2f; int from = (int)((start + 4 * beat - long_) * Rate), n = (int)(long_ * Rate);
                    for (int i = 0; i < n && from + i < length; i++) { float t = (float)i / n; if ((i & 31) == 0) wind.Tune(450f + 4200f * t * t, 2.2f, Rate); wind.Run(hiss.Next()); band[from + i] += wind.Band * t * t * 0.42f; }
                }
            }

            // A slap of echo on the guitar, and both as loud as they should be.
            int slap = (int)(beat * 0.75f * Rate);
            for (int i = length - 1; i >= slap; i--) guitar[i] += guitar[i - slap] * 0.24f;
            for (int i = 0; i < length; i++)
            {
                float fade = Math.Min(1f, (length - i) / (Rate * 1.2f));
                band[i] = Synth.Drive(band[i] * 0.62f) * 0.85f * fade; guitar[i] = Synth.Drive(guitar[i] * 0.85f) * 0.8f * fade;
            }
            return new[] { band, guitar };
        }
    }
}
