using System.Collections.Generic;

namespace Strip.Sim
{
    /// <summary>
    /// What there is to play in one run, the same for both and the same every time: when to tap the gas and when to change gear, in
    /// time with the music, which is made from this too (StripSongs.cs). Every run is quicker and trickier than the one before, and has
    /// another song: see Tour.cs.
    /// </summary>
    public sealed class Chart
    {
        /// <summary>Beats a minute, run by run. The lights take eight beats, and the cars have to be at the line before the first amber: no faster than 180.</summary>
        static readonly int[] tempos = { 122, 136, 150, 158, 166 };
        /// <summary>Song by song: how many more or fewer. Never so many that a later run would be slower.</summary>
        static readonly int[] own = { 0, -3, 2, 4, 3 };

        /// <summary>
        /// Song by song (Tour.cs), for the first run, the second, and all after that. A bar is eight half beats. S: into the next gear,
        /// always on the first beat of a bar. x: tap the gas. After the last bar here the last two go round and round until everyone is home.
        /// </summary>
        static readonly string[][][] written =
        {
            new[] // Desert: on the beat, then around it
            {
                new[] { "S.x.x...", "S.x.x...", "S.x.x.x.", "x.x.x...", "S.x.x.x.", "x.x.x...", "S.x.x.x.", "x.x.x...", "S.x.x.x.", "x.x.x.x.", "x.x.xxx.", "x.x.xxx." },
                new[] { "S.x.x...", "S.x.xx..", "S.x.xxx.", "x.x.xx..", "S.xxx.x.", "x.x.xx..", "S.x.xxx.", "x.xxx...", "S.xxx.x.", "x.x.xxx.", "xxx.x.x.", "x.xxxxx." },
                new[] { "S..xx...", "S..xx.x.", "S.xx.xx.", "x..xx...", "S.xx.xx.", "x.xx.x..", "S..xx.x.", "xxx.xx..", "S.xx.xx.", "x..xx.x.", "xxx.xxx.", "x.xxxxx." },
            },
            new[] // City: straight on, then the beats in between
            {
                new[] { "S.x.x...", "S.x.x...", "S.x.x.x.", "x...x...", "S.x.x.x.", "x.x.x...", "S.x.x.x.", "x.xxx...", "S.x.x.x.", "x.x.x.xx", "x.x.x.x.", "xxx.x.x." },
                new[] { "S..x.x..", "S..x.x..", "S..x.x.x", "x..x.x..", "S..x.x.x", "x..x.x..", "S.x..x.x", "x.x..x..", "S..x.x.x", "x..x.x.x", "x.xx.x.x", "x..x.xx." },
                new[] { "S.xx.x..", "S..x.x..", "S.xx.x.x", "x.xx.x..", "S..x.xx.", "x.xx.x..", "S.xx.x.x", "x..xxx..", "S.xx.xx.", "x.xx.x.x", "xx.xx.x.", "x.xx.xxx" },
            },
            new[] // Beach: two quick ones on every second beat, as the drummer does
            {
                new[] { "S.x.x...", "S.x.x...", "S.xx..x.", "x.xx....", "S.xx..x.", "x.xx....", "S.xx..x.", "x.xx.x..", "S.xx..x.", "x.xx..x.", "x.xx.xx.", "x.xx.xx." },
                new[] { "S.xx.x..", "S.xx.x..", "S.xx.xx.", "x.xx.x..", "S.xx..x.", "xxx..x..", "S.xx.xx.", "x.xxxx..", "S.xx.xx.", "x.xx.xx.", "xxx.xxx.", "x.xxxx.x" },
                new[] { "S.xxx...", "S.xx.x..", "S.xxx.x.", "xx.xxx..", "S.xxx.xx", "x.xx.x..", "S.xx.xxx", "x.xxxx..", "S.xxx.xx", "x.xxx.xx", "xxx.xx.x", "x.xxxxx." },
            },
            new[] // Lake: a broken beat
            {
                new[] { "S.x..x..", "S.x..x..", "S.x..xx.", "x.x..x..", "S.x..xx.", "x.x..x..", "S.x..xx.", "x.x..x..", "S.x..xx.", "x.x..xx.", "x.x.xxx.", "x.x..xx." },
                new[] { "S..x.x..", "S.x..x..", "S..x.xx.", "x.xx.x..", "S..x.xx.", "x.x..x..", "S.xx.xx.", "x..xxx..", "S..x.xx.", "x.xx.xx.", "x..x.xxx", "x.xx.xx." },
                new[] { "S.xx.x..", "S..xxx..", "S.xx.xx.", "xx.x.x..", "S..xxxx.", "x.xx.x..", "S.xx.xxx", "x..xxx..", "S.xx.xx.", "xx.x.xx.", "x.xx.xxx", "xx.xxxx." },
            },
            new[] // Blossom: a gallop
            {
                new[] { "S.x.x...", "S.x.x...", "S.x.x.x.", "xxx.x...", "S.x.x.x.", "xxx.x...", "S.x.x.x.", "xxx.x...", "S.x.xxx.", "x.x.x.x.", "xxx.x.x.", "xxx.xxx." },
                new[] { "S.x.xx..", "S.x.xx..", "S.x.xx.x", "x.xxx...", "S.xx.x.x", "x.xxx...", "S.x.xx.x", "xxx.xx..", "S.xx.x.x", "x.xxx.x.", "xxx.xx.x", "x.xxx.xx" },
                new[] { "S.xx.x..", "S.xxxx..", "S.xx.xx.", "xxx.xx..", "S.xxx.x.", "xx.xxx..", "S.xx.xxx", "x.xxxx..", "S.xxx.xx", "x.xx.xxx", "x.xxx.xx", "xxx.xxx." },
            },
        };

        /// <summary>Beats before green, and bars after it until it's over for everybody.</summary>
        public const int Intro = 8, Bars = 19;

        public readonly int Run, Song, Tempo;
        /// <summary>Seconds a beat lasts, and from the start of a run to its green light.</summary>
        public readonly float Beat, Green;
        /// <summary>When to tap the gas, and when to change up: into first, into second... Seconds after green.</summary>
        public readonly float[] Taps, Shifts;
        /// <summary>Whoever hasn't finished by then won't. Seconds after green.</summary>
        public readonly float End;

        static readonly Chart[,] all = new Chart[Rules.MostRuns, Tour.Places];

        /// <summary>Any thread may ask.</summary>
        public static Chart Of(int run, int song = 0)
        {
            run = run < 0 ? 0 : run >= Rules.MostRuns ? Rules.MostRuns - 1 : run;
            song = song < 0 || song >= Tour.Places ? 0 : song;
            return all[run, song] ??= new Chart(run, song);
        }

        Chart(int run, int song)
        {
            Run = run; Song = song; Tempo = tempos[run] + own[song];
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
            var hard = written[Song]; var bars = hard[Run < hard.Length ? Run : hard.Length - 1];
            return bars[bar < bars.Length ? bar : bars.Length - 2 + (bar - bars.Length) % 2];
        }

        /// <summary>When the gear after this one is due. Nothing comes after the last.</summary>
        public float Due(int gear) => gear < Shifts.Length ? Shifts[gear] : float.PositiveInfinity;
    }
}
