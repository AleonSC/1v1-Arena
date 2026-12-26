using System.Collections.Generic;

namespace Strip.Sim
{
    /// <summary>
    /// What there is to play in one run, the same for both and the same every time: when to tap the gas and when to change gear, in
    /// time with the music, which is made from this too (StripMusic.cs). Every run is quicker and trickier than the one before.
    /// </summary>
    public sealed class Chart
    {
        /// <summary>Beats a minute, run by run. The lights take eight beats, and the cars have to be at the line before the first amber: no faster than 180.</summary>
        static readonly int[] tempos = { 122, 136, 150, 158, 166 };

        /// <summary>
        /// A bar is eight half beats. S: into the next gear, always on the first beat of a bar. x: tap the gas. After the last bar here the
        /// last two go round and round until everyone is home.
        /// </summary>
        static readonly string[][] written =
        {
            new[] { "S.x.x...", "S.x.x...", "S.x.x.x.", "x.x.x...", "S.x.x.x.", "x.x.x...", "S.x.x.x.", "x.x.x...", "S.x.x.x.", "x.x.x.x.", "x.x.xxx.", "x.x.xxx." },
            new[] { "S.x.x...", "S.x.xx..", "S.x.xxx.", "x.x.xx..", "S.xxx.x.", "x.x.xx..", "S.x.xxx.", "x.xxx...", "S.xxx.x.", "x.x.xxx.", "xxx.x.x.", "x.xxxxx." },
            new[] { "S..xx...", "S..xx.x.", "S.xx.xx.", "x..xx...", "S.xx.xx.", "x.xx.x..", "S..xx.x.", "xxx.xx..", "S.xx.xx.", "x..xx.x.", "xxx.xxx.", "x.xxxxx." },
        };

        /// <summary>Beats before green, and bars after it until it's over for everybody.</summary>
        public const int Intro = 8, Bars = 19;

        public readonly int Run, Tempo;
        /// <summary>Seconds a beat lasts, and from the start of a run to its green light.</summary>
        public readonly float Beat, Green;
        /// <summary>When to tap the gas, and when to change up: into first, into second... Seconds after green.</summary>
        public readonly float[] Taps, Shifts;
        /// <summary>Whoever hasn't finished by then won't. Seconds after green.</summary>
        public readonly float End;

        static readonly Chart[] all = new Chart[Rules.MostRuns];

        /// <summary>Any thread may ask.</summary>
        public static Chart Of(int run)
        {
            run = run < 0 ? 0 : run >= all.Length ? all.Length - 1 : run;
            return all[run] ??= new Chart(run);
        }

        Chart(int run)
        {
            Run = run; Tempo = tempos[run];
            Beat = 60f / Tempo; Green = Intro * Beat; End = Bars * 4 * Beat;
            List<float> taps = new List<float>(), shifts = new List<float>();
            // Rev it along with the ambers.
            for (int i = Rules.Ambers; i > 0; i--) taps.Add(-i * Beat);
            for (int bar = 0; bar < Bars; bar++)
            {
                string what = Bar(bar);
                for (int i = 0; i < 8; i++)
                {
                    float at = (bar * 4 + i * 0.5f) * Beat;
                    if (what[i] == 'S') shifts.Add(at); else if (what[i] == 'x') taps.Add(at);
                }
            }
            Taps = taps.ToArray(); Shifts = shifts.ToArray();
        }

        /// <summary>What is written for a bar, counted from green.</summary>
        public string Bar(int bar)
        {
            var bars = written[Run < written.Length ? Run : written.Length - 1];
            return bars[bar < bars.Length ? bar : bars.Length - 2 + (bar - bars.Length) % 2];
        }

        /// <summary>When the gear after this one is due. Nothing comes after the last.</summary>
        public float Due(int gear) => gear < Shifts.Length ? Shifts[gear] : float.PositiveInfinity;
    }
}
