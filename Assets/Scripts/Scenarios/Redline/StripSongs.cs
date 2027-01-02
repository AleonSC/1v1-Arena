using System;
using System.Collections.Generic;
using Racing.Procedural;
using Strip.Sim;

namespace Strip
{
    /// <summary>
    /// The five songs, made from scratch: one for every place (Tour.cs), each with a band of its own. All of them are written on the bars
    /// of a Chart. The band plays whatever happens; on top of it is the player's part, with one note for every tap and a big chord for
    /// every shift, which StripAudio lets be heard while they hit the beat. In the desert that's a guitar, elsewhere a synthesizer, a
    /// surf guitar, bells, or a lead with a koto under it.
    ///
    /// Every gear change is a key change, and the band winds up to it: the shift can be heard coming. The recordings begin with the run,
    /// green comes after chart.Green seconds. Nothing of Unity's in here: it runs on another thread.
    /// </summary>
    public static class StripSongs
    {
        public const int Rate = 32000;

        /// <summary>The band and the player's part.</summary>
        public static float[][] Make(Chart chart)
        {
            var s = new Studio(chart);
            switch (chart.Song)
            {
                case Tour.City: return s.Synthwave();
                case Tour.Beach: return s.Surf();
                case Tour.Lake: return s.Breaks();
                case Tour.Blossom: return s.Eurobeat();
                default: return s.Rock();
            }
        }

        static float Hz(float note) => 440f * (float)Math.Pow(2, (note - 69) / 12.0);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Sin(float v) => Synth.Sin(v);
        static float Drive(float v) => Synth.Drive(v);
        static float Saw(float phase) => (phase % 1f) * 2f - 1f;

        /// <summary>One recording. Notes are numbered as on a keyboard: 40 is the lowest string of a guitar, 69 an A of 440 Hz.</summary>
        sealed class Studio
        {
            readonly Chart chart;
            readonly float beat, half;
            readonly int length;
            readonly float[] band, solo;
            Hiss hiss;
            float last;
            readonly Dictionary<int, float[]> kept = new Dictionary<int, float[]>();

            public Studio(Chart chart)
            {
                this.chart = chart; beat = chart.Beat; half = beat / 2f;
                length = (int)((chart.Green + chart.End + 1.5f) * Rate);
                band = new float[length]; solo = new float[length];
                hiss = new Hiss(91 + chart.Run + 10 * chart.Song);
            }

            // ---------------------------------------------------------------- tools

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

            /// <summary>Records a note once and keeps it. kind: any number that tells instruments apart.</summary>
            float[] Keep(int kind, int note, Func<int, float[]> make) => kept.TryGetValue(kind * 1000 + note, out var s) ? s : kept[kind * 1000 + note] = make(note);

            float Bright() { float n = hiss.Next(), v = n - last; last = n; return v; }

            float[] Kick(float deep, float punch, float decay, float seconds = 0.34f)
            {
                float p = 0f;
                return Shot(seconds, t => { p += (deep + punch * Exp(-t * 42f)) / Rate; return Drive(1.8f * Sin(p) * Exp(-t * decay) + hiss.Next() * 0.35f * Exp(-t * 260f)); });
            }

            float[] Snare(float body, float decay, float seconds = 0.26f)
            {
                var crack = new Filter(1900, 0.9f, Rate);
                return Shot(seconds, t => { crack.Run(hiss.Next()); return Drive(crack.Band * 1.7f * Exp(-t * decay) + crack.High * 0.5f * Exp(-t * decay * 1.37f) + 0.8f * Sin(body * t) * Exp(-t * 30f)); });
            }

            float[] Hat(float seconds, float decay) => Shot(seconds, t => Bright() * Exp(-t * decay));
            float[] Ride() => Shot(0.5f, t => Bright() * Exp(-t * 30f) * 0.7f + (Sin(3170f * t) + Sin(4410f * t) + Sin(5230f * t)) * 0.13f * Exp(-t * 9f));
            float[] Crash() => Shot(1.9f, t => (Bright() * 0.9f + (Sin(2870f * t) + Sin(3890f * t)) * 0.06f) * Exp(-t * 2.7f));
            float[] Stick() => Shot(0.06f, t => (Sin(1750f * t) + 0.6f * Sin(2630f * t)) * Exp(-t * 90f));

            float[][] Toms()
            {
                var toms = new float[3][];
                for (int k = 0; k < 3; k++) { float hz = 92f + 34f * k, p = 0f; toms[k] = Shot(0.34f, t => { p += hz * (1f + 0.6f * Exp(-t * 30f)) / Rate; return Drive(1.5f * Sin(p) * Exp(-t * 10f) + hiss.Next() * 0.15f * Exp(-t * 90f)); }); }
                return toms;
            }

            /// <summary>A few hands, not quite together.</summary>
            float[] Clap()
            {
                var tone = new Filter(1250, 1.6f, Rate);
                return Shot(0.24f, t => { tone.Run(hiss.Next()); float k = t < 0.03f ? Exp(-(t % 0.010f) * 260f) : Exp(-(t - 0.03f) * 24f); return Drive(tone.Band * 2.6f * k + tone.High * 0.25f * k); });
            }

            /// <summary>Several saws a hair apart, through a filter that closes. wide: how far apart, bite: how far it opens.</summary>
            static float[] Saws(int note, float seconds, float wide, float open, float bite, float shut, float ring, float attack = 400f, float wobble = 0f)
            {
                float hz = Hz(note); var p = new[] { 0f, 0.31f, 0.67f, 0.12f, 0.83f }; var tone = new Filter(open, 0.9f, Rate);
                return Shot(seconds, t =>
                {
                    float v = 0f, bend = 1f + wobble * Sin(5.7f * t) * Math.Min(1f, t * 4f);
                    for (int k = 0; k < 5; k++) { p[k] += hz * bend * (1f + (k - 2) * wide) / Rate; v += Saw(p[k]); }
                    if (((int)(t * Rate) & 15) == 0) tone.Tune(open + bite * Exp(-t * shut), 0.9f, Rate);
                    tone.Run(v * 0.34f);
                    return tone.Low * Math.Min(1f, t * attack) * Exp(-t * ring);
                });
            }

            /// <summary>Wind that rises for the last two beats before a gear.</summary>
            void Rise(float until, float loud)
            {
                var wind = new Filter(500, 2.2f, Rate); float long_ = beat * 2f; int from = (int)((until - long_) * Rate), n = (int)(long_ * Rate);
                for (int i = 0; i < n && from + i < length; i++) { float t = (float)i / n; if ((i & 31) == 0) wind.Tune(450f + 4200f * t * t, 2.2f, Rate); wind.Run(hiss.Next()); band[from + i] += wind.Band * t * t * loud; }
            }

            static void Echo(float[] v, float seconds, float much) { int d = (int)(seconds * Rate); for (int i = v.Length - 1; i >= d; i--) v[i] += v[i - d] * much; }

            /// <summary>An echo that echoes.</summary>
            static void Repeat(float[] v, float seconds, float much, float again)
            {
                int d = (int)(seconds * Rate); var wet = new float[v.Length];
                for (int i = d; i < v.Length; i++) wet[i] = v[i - d] + wet[i - d] * again;
                for (int i = 0; i < v.Length; i++) v[i] += wet[i] * much;
            }

            /// <summary>A room round it. long_: how slowly it dies away, 0 to 1.</summary>
            static void Room(float[] v, float much, float long_, float size = 1f)
            {
                var wet = new float[v.Length];
                foreach (float s in new[] { 0.0297f, 0.0371f, 0.0411f, 0.0437f })
                {
                    int d = (int)(s * size * Rate); var line = new float[d]; float dull = 0f;
                    for (int i = 0, k = 0; i < v.Length; i++) { float o = line[k]; dull += (o - dull) * 0.55f; line[k] = v[i] + dull * long_; wet[i] += o * 0.25f; if (++k == d) k = 0; }
                }
                foreach (float s in new[] { 0.0050f, 0.0017f })
                {
                    int d = (int)(s * Rate); var line = new float[d];
                    for (int i = 0, k = 0; i < v.Length; i++) { float o = line[k], x = wet[i] + o * 0.6f; line[k] = x; wet[i] = o - x * 0.6f; if (++k == d) k = 0; }
                }
                for (int i = 0; i < v.Length; i++) v[i] += wet[i] * much;
            }

            /// <summary>Ducks under every kick, as if the kick were in the way.</summary>
            void Pump(float[] v, float much, float back)
            {
                for (int i = 0; i < length; i++)
                {
                    float t = (float)i / Rate; if (t < chart.Green - Rules.Ambers * beat) continue;
                    v[i] *= 1f - much * Exp(-(t % beat) * back);
                }
            }

            void Add(float[] v, float loud) { for (int i = 0; i < length; i++) band[i] += v[i] * loud; }

            /// <summary>Both as loud as they should be, and faded out at the very end.</summary>
            float[][] Master(float all, float mine)
            {
                for (int i = 0; i < length; i++)
                {
                    float fade = Math.Min(1f, (length - i) / (Rate * 1.2f));
                    band[i] = Drive(band[i] * all) * 0.85f * fade; solo[i] = Drive(solo[i] * mine) * 0.8f * fade;
                }
                return new[] { band, solo };
            }

            /// <summary>One bar after green. Next: the bar after it begins with a shift.</summary>
            struct Bar { public int N, Gear; public float Start; public string What; public bool Next; }

            void Bars(Action<Bar> play)
            {
                int gear = 0;
                for (int n = 0; n < Chart.Bars; n++)
                {
                    string what = chart.Bar(n);
                    bool next = gear < Rules.Gears && n + 1 < Chart.Bars && chart.Bar(n + 1)[0] == 'S';
                    if (what[0] == 'S') gear = Math.Min(Rules.Gears, gear + 1);
                    play(new Bar { N = n, Gear = gear, Start = chart.Green + n * 4 * beat, What = what, Next = next });
                }
            }

            /// <summary>The eight beats before green. ready(at, beat): the first five, amber(at, which): the last three.</summary>
            void Intro(Action<float, int> ready, Action<float, int> amber)
            {
                for (int i = 0; i < Chart.Intro; i++) { int k = i - (Chart.Intro - Rules.Ambers); if (k < 0) ready(i * beat, i); else amber(i * beat, k); }
            }

            /// <summary>The player's part of a bar.</summary>
            void Play(in Bar b, Action<float> shift, Action<float, int> tap)
            {
                int n = 0;
                for (int i = 0; i < 8; i++) { float at = b.Start + i * half; if (b.What[i] == 'S') shift(at); else if (b.What[i] == 'x') tap(at, n++); }
            }

            // ---------------------------------------------------------------- the desert: rock

            /// <summary>A string, plucked hard and sent through a small, angry amplifier.</summary>
            static float[] Pluck(int note, float seconds, float bite, float ring)
            {
                float hz = Hz(note), a = 0f, b = 0.37f;
                var tone = new Filter(900, 0.9f, Rate); var body = new Filter(2300, 1.4f, Rate);
                return Shot(seconds, t =>
                {
                    float bend = 1f + 0.012f * Exp(-t * 38f) + 0.0035f * Sin(5.6f * t) * Math.Min(1f, t * 3f);
                    a += hz * bend / Rate; b += hz * bend * 1.004f / Rate;
                    float v = Saw(a) + ((b % 1f) < 0.42f ? 0.55f : -0.4f);
                    if (((int)(t * Rate) & 15) == 0) tone.Tune(500f + bite * Exp(-t * 7f), 0.9f, Rate);
                    tone.Run(v); body.Run(tone.Low);
                    return Drive((tone.Low + body.Band * 0.8f) * 1.7f) * Math.Min(1f, t * 700f) * Exp(-t * ring);
                });
            }

            float[] Bass(int note) => Keep(2, note, n =>
            {
                float hz = Hz(n), q = 0f; var tone = new Filter(420, 1.1f, Rate);
                return Shot(0.30f, t => { q += hz / Rate; tone.Run(Saw(q)); return Drive(1.6f * (tone.Low + 0.6f * Sin(q))) * Math.Min(1f, t * 400f) * Exp(-t * 6.5f); });
            });

            public float[][] Rock()
            {
                // The key in first to sixth; what the guitar plays, bar by bar and tap by tap, in half tones above the key; and where the bass goes in a bar.
                int[] keys = { 40, 42, 44, 45, 47, 49 }, walk = { 0, 0, 7, 0, 12, 0, 10, 7 };
                int[][] riffs = { new[] { 0, 3, 5, 7, 5, 3 }, new[] { 12, 10, 7, 5, 7, 10 }, new[] { 0, 3, 5, 6, 5, 3 }, new[] { 7, 10, 12, 15, 12, 10 } };
                float[] kick = Kick(48f, 130f, 11f), snare = Snare(192f, 19f), hat = Hat(0.07f, 75f), ride = Ride(), crash = Crash(), stick = Stick(); var toms = Toms();
                float[] Note(int note) => Keep(0, note, n => Pluck(n, 0.62f, 3200f, 4.2f));
                float[] Chug(int note) => Keep(1, note, n => Pluck(n, 0.13f, 900f, 22f));

                Intro((at, i) => { Put(band, stick, at, 0.55f); Put(band, hat, at + half, 0.35f); if (i > 0) Put(band, Bass(keys[0] - 12), at, 0.5f); },
                (at, k) =>
                {
                    Put(band, kick, at, 0.95f); Put(band, toms[k], at, 0.9f); Put(band, toms[k], at + half, 0.6f); Put(band, Bass(keys[0] - 12), at, 0.7f);
                    foreach (int up in new[] { 0, 7 }) Put(solo, Note(keys[0] + 12 + up + k * 2), at, 0.62f);
                });
                Bars(b =>
                {
                    int key = keys[b.Gear - 1]; var riff = riffs[b.N % riffs.Length];
                    for (int i = 0; i < 8; i++)
                    {
                        float at = b.Start + i * half;
                        // Drums: straight on, busier with every gear, and a roll before the next one.
                        if (i == 0 || i == 4 || b.Gear > 2 && i == 5 || b.Gear > 4 && i == 3) Put(band, kick, at, 0.95f);
                        bool roll = b.Next && i >= 6;
                        if (i == 2 || i == 6 && !b.Next) Put(band, snare, at, 0.8f);
                        if (roll) for (int k = 0; k < 2; k++) { Put(band, snare, at + k * half / 2f, 0.42f + 0.13f * ((i - 6) * 2 + k)); if (b.Gear > 1) Put(band, toms[Math.Min(2, i - 6 + k)], at + k * half / 2f, 0.5f); }
                        Put(band, b.Gear > 3 ? ride : hat, at, i % 2 == 0 ? 0.42f : 0.28f);
                        if (b.Gear > 2) Put(band, hat, at + half / 2f, 0.14f);
                        Put(band, Bass(key - 12 + (roll ? i - 4 : walk[i])), at, 0.72f);
                        Put(band, Chug(key), at, i % 2 == 0 ? 0.20f : 0.14f); Put(band, Chug(key + 7), at, i % 2 == 0 ? 0.16f : 0.10f);
                    }
                    Play(b, at => { Put(band, crash, at, 0.55f); foreach (int up in new[] { 0, 7, 12, 16 }) Put(solo, Note(key + 12 + up), at, 0.50f); },
                        (at, n) => { int note = key + 12 + riff[n % riff.Length]; Put(solo, Note(note), at, 0.85f); Put(solo, Note(note + 12), at, 0.22f); });
                    if (b.Next) Rise(b.Start + 4 * beat, 0.42f);
                });
                Echo(solo, beat * 0.75f, 0.24f); // a slap of it
                return Master(0.62f, 0.85f);
            }

            // ---------------------------------------------------------------- the city: synthwave

            /// <summary>A kick on every beat, a bass that never stops, wide chords that duck under both, and a snare in a cathedral.</summary>
            public float[][] Synthwave()
            {
                int[] keys = { 45, 47, 48, 50, 52, 53 };
                // Four chords, a bar each: how far their root is from the key, and what the lead makes of them.
                int[] roots = { 0, -4, 3, -2 }; int[][] chords = { new[] { 0, 3, 7, 12 }, new[] { 0, 4, 7, 12 }, new[] { 0, 4, 7, 12 }, new[] { 0, 4, 7, 14 } };
                int[][] arps = { new[] { 12, 15, 19, 24, 19, 15 }, new[] { 12, 16, 19, 24, 19, 16 }, new[] { 12, 16, 19, 24, 28, 24 }, new[] { 14, 16, 19, 23, 26, 23 } };
                float[] kick = Kick(46f, 170f, 12f), snare = Snare(178f, 11f, 0.34f), hat = Hat(0.05f, 90f), open = Hat(0.20f, 17f), crash = Crash(), clap = Clap(); var toms = Toms();
                float[] pads = new float[length], bass = new float[length], big = new float[length];
                float[] Low(int note) => Keep(0, note, n => Saws(n, 0.17f, 0.0016f, 240f, 1500f, 17f, 9f, 900f));
                float[] Lead(int note) => Keep(1, note, n => Saws(n, 0.75f, 0.0035f, 1100f, 5200f, 6f, 3.6f, 900f, 0.0035f));
                float[] Stab(int note) => Keep(2, note, n => Saws(n, 1.5f, 0.0055f, 900f, 6500f, 3.2f, 2.1f, 500f));
                float[] Pad(int note) => Keep(3, note, n => Saws(n, beat * 4.1f, 0.0048f, 750f, 500f, 0.8f, 0.10f, 12f));

                Intro((at, i) =>
                {
                    for (int k = 0; k < 4; k++) Put(bass, Low(keys[0] - 12), at + k * half / 2f, 0.35f + 0.10f * i);
                    Put(band, hat, at, 0.25f); Put(band, hat, at + half, 0.35f);
                    if (i == 0) foreach (int up in chords[0]) Put(pads, Pad(keys[0] + 12 + up), at, 0.13f);
                }, (at, k) =>
                {
                    Put(band, kick, at, 1f); Put(big, clap, at, 0.5f); Put(big, toms[2 - k], at, 0.7f); Put(big, toms[2 - k], at + half, 0.5f);
                    for (int j = 0; j < 4; j++) Put(bass, Low(keys[0] - 12), at + j * half / 2f, 0.8f);
                    foreach (int up in new[] { 0, 7 }) Put(solo, Lead(keys[0] + 12 + up + k * 5), at, 0.6f);
                });
                Bars(b =>
                {
                    int key = keys[b.Gear - 1], turn = b.N % 4, root = key + roots[turn];
                    foreach (int up in chords[turn]) Put(pads, Pad(root + 12 + up), b.Start, 0.15f);
                    for (int i = 0; i < 8; i++)
                    {
                        float at = b.Start + i * half; bool roll = b.Next && i >= 4;
                        if (i % 2 == 0) Put(band, kick, at, 1f);
                        if (i == 2 || i == 6) { Put(big, snare, at, 0.72f); if (b.Gear > 2) Put(big, clap, at, 0.35f); }
                        if (roll) for (int k = 0; k < 2; k++) Put(big, k == 0 ? toms[Math.Max(0, 2 - (i - 4))] : toms[Math.Max(0, 1 - (i - 4) / 2)], at + k * half / 2f, 0.40f + 0.06f * i);
                        Put(band, i % 2 == 1 ? open : hat, at, i % 2 == 1 ? 0.30f : 0.20f);
                        if (b.Gear > 1) Put(band, hat, at + half / 2f, 0.16f);
                        // Down, and up an octave on every other sixteenth once it's in a hurry.
                        for (int k = 0; k < 2; k++) Put(bass, Low(root - 12 + (b.Gear > 3 && k == 1 ? 12 : 0)), at + k * half / 2f, k == 0 ? 0.95f : 0.75f);
                    }
                    var arp = arps[turn];
                    Play(b, at => { Put(big, crash, at, 0.45f); foreach (int up in chords[turn]) { Put(solo, Stab(root + 12 + up), at, 0.42f); if (up < 12) Put(solo, Stab(root + 24 + up), at, 0.22f); } },
                        (at, n) => { int note = root + 12 + arp[n % arp.Length]; Put(solo, Lead(note), at, 0.85f); Put(solo, Lead(note - 12), at, 0.30f); });
                    if (b.Next) Rise(b.Start + 4 * beat, 0.34f);
                });
                Pump(pads, 0.75f, 7f); Pump(bass, 0.70f, 11f); Room(big, 0.75f, 0.80f, 1.25f); Room(pads, 0.4f, 0.8f);
                Add(pads, 1f); Add(bass, 0.95f); Add(big, 1f);
                Repeat(solo, beat * 0.75f, 0.30f, 0.35f); Room(solo, 0.22f, 0.78f);
                return Master(0.60f, 1.30f);
            }

            // ---------------------------------------------------------------- the beach: surf

            /// <summary>A clean guitar with a tank of springs behind it, played as fast as the hand goes.</summary>
            static float[] Twang(int note, float seconds, float ring)
            {
                float hz = Hz(note), a = 0f; var tone = new Filter(2600, 1.3f, Rate); var body = new Filter(820, 0.8f, Rate);
                return Shot(seconds, t =>
                {
                    a += hz * (1f + 0.010f * Exp(-t * 45f)) / Rate;
                    // Picked near the bridge: the even parts are weak, and the high ones are gone first.
                    float v = 0f;
                    for (int k = 1; k <= 9; k++) if (hz * k < 9000f) v += Sin(a * k) * (k % 2 == 1 ? 1f : 0.55f) / (0.6f + 0.55f * k) * Exp(-t * ring * (0.55f + 0.42f * k));
                    tone.Run(v); body.Run(v);
                    return Drive((v * 0.55f + tone.Band * 0.75f + body.Low * 0.25f) * 1.15f) * Math.Min(1f, t * 1500f);
                });
            }

            public float[][] Surf()
            {
                int[] keys = { 40, 42, 43, 45, 47, 48 };
                // The scale of the harbours at the other end of the Mediterranean, which is where surf music got it from.
                int[] roots = { 0, 0, 5, 1 }; bool[] minor = { false, false, true, false };
                int[][] tunes = { new[] { 0, 1, 4, 5, 7, 5 }, new[] { 8, 7, 5, 4, 5, 7 }, new[] { 12, 10, 8, 7, 8, 5 }, new[] { 7, 8, 10, 12, 13, 12 } };
                float[] kick = Kick(54f, 110f, 13f), snare = Snare(215f, 22f), ride = Ride(), hat = Hat(0.06f, 70f), crash = Crash(), stick = Stick(); var toms = Toms();
                float[] wet = new float[length];
                float[] String(int note) => Keep(0, note, n => Twang(n, 0.85f, 3.4f));
                float[] Short(int note) => Keep(1, note, n => Twang(n, 0.16f, 14f));
                float[] Low(int note) => Keep(2, note, n => { float hz = Hz(n), q = 0f; return Shot(0.32f, t => { q += hz / Rate; return Drive(1.5f * (Sin(q) + 0.45f * Sin(q * 2f) * Exp(-t * 9f) + 0.2f * Sin(q * 3f) * Exp(-t * 16f))) * Math.Min(1f, t * 500f) * Exp(-t * 7f); }); });
                // A cheap organ: square waves with a shiver.
                float[] Organ(int note) => Keep(3, note, n => { float hz = Hz(n), q = 0f; var tone = new Filter(2100, 0.8f, Rate); return Shot(0.15f, t => { q += hz * (1f + 0.006f * Sin(6.4f * t)) / Rate; tone.Run((q % 1f < 0.5f ? 0.5f : -0.5f) + (q * 2f % 1f < 0.5f ? 0.25f : -0.25f)); return tone.Low * Math.Min(1f, t * 300f) * Exp(-t * 6f); }); });

                Intro((at, i) =>
                {
                    Put(band, stick, at, 0.5f);
                    // One string, faster and faster.
                    for (int k = 0; k < 4; k++) Put(wet, Short(keys[0] + (k == 0 ? 0 : 12)), at + k * half / 2f, 0.16f + 0.07f * i);
                }, (at, k) =>
                {
                    Put(band, kick, at, 0.9f); Put(band, snare, at, 0.6f); for (int j = 0; j < 4; j++) Put(band, toms[k], at + j * half / 2f, j % 2 == 0 ? 0.75f : 0.5f);
                    Put(band, Low(keys[0] - 12), at, 0.8f);
                    foreach (int up in new[] { 0, 7, 12 }) Put(solo, String(keys[0] + 12 + up + k), at, 0.5f);
                });
                Bars(b =>
                {
                    int key = keys[b.Gear - 1], turn = b.N % 4, root = key + roots[turn], third = minor[turn] ? 3 : 4;
                    for (int i = 0; i < 8; i++)
                    {
                        float at = b.Start + i * half; bool roll = b.Next && i >= 4;
                        if (i == 0 || i == 4 || b.Gear > 2 && i == 5) Put(band, kick, at, 0.95f);
                        // Boom, bap-bap, boom, bap.
                        if (!roll && (i == 2 || i == 3 || i == 6)) Put(band, snare, at, i == 3 ? 0.60f : 0.80f);
                        if (roll) for (int k = 0; k < 2; k++) { Put(band, toms[2 - Math.Min(2, (i - 4) * 2 / 3)], at + k * half / 2f, 0.78f); Put(band, snare, at + k * half / 2f, 0.16f + 0.08f * (i - 4)); }
                        Put(band, b.Gear > 1 ? ride : hat, at, i % 2 == 0 ? 0.46f : 0.30f);
                        Put(band, Low(root - 12 + (i == 3 || i == 7 ? 7 : i == 4 ? 12 : i == 6 ? 7 : 0)), at, 0.78f);
                        if (i % 2 == 1) foreach (int up in new[] { 0, third, 7 }) Put(band, Organ(root + 24 + up), at, 0.15f);
                        // The second guitar never lifts its hand.
                        for (int k = 0; k < 2; k++) Put(wet, Short(root + (i % 4 == 3 ? 7 : 0)), at + k * half / 2f, k == 0 ? 0.30f : 0.20f);
                    }
                    var tune = tunes[turn];
                    Play(b, at => { Put(band, crash, at, 0.5f); foreach (int up in new[] { 0, 7, 12, 12 + third, 19 }) Put(solo, String(root + 12 + up), at + up * 0.0012f, 0.46f); },
                        (at, n) => { int note = key + 24 + tune[n % tune.Length]; Put(solo, String(note), at, 0.85f); Put(solo, String(note - 12), at, 0.42f); Put(solo, Short(note), at + half / 2f, 0.38f); });
                    if (b.Next) Rise(b.Start + 4 * beat, 0.22f);
                });
                Room(wet, 0.9f, 0.70f, 0.8f); Add(wet, 1f);
                Room(solo, 0.62f, 0.76f, 0.85f); Echo(solo, 0.115f, 0.20f);
                return Master(0.56f, 0.92f);
            }

            // ---------------------------------------------------------------- the lake: drum and bass

            /// <summary>A bell of ice: one wave shaken by another.</summary>
            static float[] Bell(int note, float seconds, float ring)
            {
                float hz = Hz(note);
                return Shot(seconds, t => (Sin(hz * t + 0.42f * Exp(-t * 7f) * Sin(hz * 3.5f * t)) + 0.45f * Sin(hz * 2.003f * t + 0.25f * Exp(-t * 11f) * Sin(hz * 7.1f * t)) * Exp(-t * 3f)) * 0.75f * Math.Min(1f, t * 1500f) * Exp(-t * ring));
            }

            public float[][] Breaks()
            {
                int[] keys = { 41, 43, 44, 46, 48, 49 }, roots = { 0, -4, 5, -2 };
                int[][] chords = { new[] { 0, 3, 7, 10 }, new[] { 0, 4, 7, 11 }, new[] { 0, 3, 7, 10 }, new[] { 0, 4, 7, 14 } };
                int[][] tunes = { new[] { 0, 7, 10, 12, 15, 10 }, new[] { 12, 8, 7, 3, 7, 8 }, new[] { 12, 17, 15, 12, 8, 12 }, new[] { 10, 14, 17, 14, 10, 5 } };
                float[] kick = Kick(52f, 190f, 15f, 0.24f), snare = Snare(205f, 17f), ghost = Snare(260f, 42f, 0.09f), hat = Hat(0.04f, 110f), open = Hat(0.16f, 24f), crash = Crash(), stick = Stick();
                float[] pads = new float[length], low = new float[length];
                float[] Ice(int note) => Keep(0, note, n => Bell(n, 1.1f, 3.6f));
                float[] Pad(int note) => Keep(1, note, n => Saws(n, beat * 4.2f, 0.0040f, 520f, 700f, 0.5f, 0.08f, 5f));
                float[] Horn(int note) => Keep(2, note, n => { var s = Saws(n, 1.0f, 0.0065f, 500f, 3800f, 5f, 3.0f, 300f); for (int i = 0; i < s.Length; i++) s[i] = Drive(s[i] * 2.2f) * 0.7f; return s; });

                // The bass: two saws that rub against each other, with a sub under them. It opens and shuts in time.
                void Growl(int note, float at, float long_, float loud, float rate)
                {
                    float hz = Hz(note), a = 0f, b = 0.4f, q = 0f; var tone = new Filter(300, 2.2f, Rate);
                    Put(low, Shot(long_, t =>
                    {
                        a += hz * 2f / Rate; b += hz * 2f * 1.013f / Rate; q += hz / Rate;
                        if (((int)(t * Rate) & 15) == 0) tone.Tune(190f + 950f * (0.5f - 0.5f * (float)Math.Cos(t / beat * rate * Math.PI * 2)), 2.2f, Rate);
                        tone.Run(Saw(a) + Saw(b));
                        return Drive(tone.Low * 1.5f + 1.1f * Sin(q)) * Math.Min(1f, t * 200f) * Math.Min(1f, (long_ - t) * 60f);
                    }), at, loud);
                }

                Intro((at, i) =>
                {
                    if (i == 0) foreach (int up in chords[0]) Put(pads, Pad(keys[0] + 12 + up), at, 0.24f);
                    if (i == 4) foreach (int up in chords[0]) Put(pads, Pad(keys[0] + 12 + up), at, 0.24f);
                    Put(band, stick, at, 0.32f); for (int k = 0; k < 4; k++) Put(band, hat, at + k * half / 2f, 0.12f + 0.05f * i);
                    Put(pads, Ice(keys[0] + 36 + tunes[0][i]), at + half, 0.22f);
                }, (at, k) =>
                {
                    Put(band, kick, at, 1f); Put(band, snare, at + half, 0.55f);
                    if (k == 2) for (int j = 0; j < 4; j++) Put(band, snare, at + j * half / 2f, 0.30f + 0.12f * j);
                    Growl(keys[0] - 12, at, beat * 0.9f, 0.7f, 1f);
                    foreach (int up in new[] { 0, 7 }) Put(solo, Ice(keys[0] + 24 + up + k * 5), at, 0.6f);
                });
                Bars(b =>
                {
                    int key = keys[b.Gear - 1], turn = b.N % 4, root = key + roots[turn];
                    foreach (int up in chords[turn]) Put(pads, Pad(root + 12 + up), b.Start, 0.20f);
                    if (b.N % 2 == 0) { Growl(root - 12, b.Start, beat * 2.4f, 0.85f, 1f); Growl(root - 12, b.Start + beat * 2.5f, beat * 1.45f, 0.85f, 2f); }
                    else { Growl(root - 12, b.Start, beat * 1.4f, 0.85f, 1f); Growl(root - 5, b.Start + beat * 1.5f, beat * 0.95f, 0.8f, 2f); Growl(root - 12, b.Start + beat * 2.5f, beat * 1.45f, 0.85f, b.Gear > 3 ? 4f : 2f); }
                    for (int i = 0; i < 8; i++)
                    {
                        float at = b.Start + i * half; bool roll = b.Next && i >= 6;
                        if (i == 0 || i == 5 || b.Gear > 3 && b.N % 2 == 1 && i == 3) Put(band, kick, at, 1f);
                        if (i == 2 || i == 6 && !b.Next) Put(band, snare, at, 0.92f);
                        if (roll) for (int k = 0; k < 4; k++) Put(band, snare, at + k * half / 4f, 0.26f + 0.07f * ((i - 6) * 4 + k));
                        // What the drummer's left hand does in between.
                        if (i == 3 || i == 4 || b.Gear > 2 && i == 7 && !roll) Put(band, ghost, at + half / 2f, 0.42f);
                        for (int k = 0; k < 2; k++) Put(band, hat, at + k * half / 2f, k == 0 ? 0.34f : 0.20f);
                        if (i == 3 || i == 7) Put(band, open, at, 0.26f);
                    }
                    var tune = tunes[turn];
                    Play(b, at => { Put(band, crash, at, 0.5f); foreach (int up in chords[turn]) { Put(solo, Horn(root + 12 + up), at, 0.36f); Put(solo, Ice(root + 24 + up), at, 0.26f); } },
                        (at, n) => { int note = key + 24 + tune[n % tune.Length]; Put(solo, Ice(note), at, 0.85f); Put(solo, Ice(note + 12), at, 0.28f); });
                    if (b.Next) Rise(b.Start + 4 * beat, 0.36f);
                });
                Room(pads, 0.8f, 0.84f, 1.4f); Add(pads, 0.9f); Add(low, 0.72f);
                Repeat(solo, beat * 0.75f, 0.34f, 0.42f); Room(solo, 0.45f, 0.84f, 1.4f);
                return Master(0.47f, 1.10f);
            }

            // ---------------------------------------------------------------- the pass: eurobeat

            /// <summary>A koto: a plucked string whose pitch sinks into place.</summary>
            float[] Koto(int note) => Keep(5, note, n =>
            {
                // A burst of noise that goes round in a loop as long as the string, and loses its edge on the way.
                // Taking the middle of two samples is half a sample's delay, and what's left over is made up between two places in the loop.
                float hz = Hz(n), long_ = Rate / hz - 0.5f, was = 0f; int d = Math.Max(2, (int)Math.Ceiling(long_)); float part = d - long_; var line = new float[d];
                for (int i = 0; i < d; i++) line[i] = hiss.Next();
                int k = 0;
                return Shot(0.9f, t => { int next = k + 1 == d ? 0 : k + 1; float o = line[k] * (1f - part) + line[next] * part, v = (o + was) * 0.5f; was = o; line[k] = v * 0.995f; k = next; return v * Exp(-t * 2.2f) * 1.6f; });
            });

            public float[][] Eurobeat()
            {
                int[] keys = { 45, 47, 48, 50, 52, 53 };
                // Up, up, and home: the four chords every one of these is made of.
                int[] roots = { -4, -2, -5, 0 }; bool[] minor = { false, false, true, true };
                int[][] tunes = { new[] { 7, 8, 12, 8, 7, 3 }, new[] { 10, 14, 12, 10, 7, 5 }, new[] { 7, 10, 14, 15, 14, 10 }, new[] { 12, 15, 19, 17, 15, 12 } };
                float[] kick = Kick(50f, 200f, 13f, 0.28f), clap = Clap(), snare = Snare(200f, 20f), hat = Hat(0.045f, 95f), open = Hat(0.15f, 20f), crash = Crash(); var toms = Toms();
                float[] brass = new float[length], bass = new float[length];
                float[] Low(int note) => Keep(0, note, n => Saws(n, 0.15f, 0.0012f, 320f, 2100f, 20f, 10f, 1200f));
                float[] Lead(int note) => Keep(1, note, n => Saws(n, 0.55f, 0.0045f, 1900f, 5600f, 5f, 4.4f, 1200f, 0.005f));
                float[] Hit(int note) => Keep(2, note, n => Saws(n, 0.24f, 0.0060f, 700f, 5200f, 9f, 6f, 700f));
                float[] Long(int note) => Keep(3, note, n => Saws(n, 1.3f, 0.0065f, 1200f, 6000f, 3f, 2.4f, 700f));

                Intro((at, i) =>
                {
                    // The koto alone, down the scale.
                    int[] down = { 24, 20, 19, 15, 12 }, then = { 22, 19, 17, 14, 10 }; Put(band, Koto(keys[0] + down[i]), at, 0.60f); Put(band, Koto(keys[0] + down[i] - 12), at, 0.35f); Put(band, Koto(keys[0] + then[i]), at + half, 0.40f);
                    Put(band, hat, at + half, 0.22f); if (i > 0) Put(band, clap, at, 0.10f + 0.06f * i);
                }, (at, k) =>
                {
                    Put(band, kick, at, 1f); Put(band, toms[k], at + half, 0.7f); Put(band, clap, at, 0.55f); Put(bass, Low(keys[0] - 12), at + half, 0.9f);
                    foreach (int up in new[] { 0, 3, 7 }) Put(brass, Hit(keys[0] + 12 + up), at, 0.20f + 0.05f * k);
                    Put(solo, Lead(keys[0] + 24 + new[] { 0, 3, 7 }[k]), at, 0.75f);
                });
                Bars(b =>
                {
                    int key = keys[b.Gear - 1], turn = b.N % 4, root = key + roots[turn], third = minor[turn] ? 3 : 4;
                    for (int i = 0; i < 8; i++)
                    {
                        float at = b.Start + i * half; bool roll = b.Next && i >= 4;
                        if (i % 2 == 0) { Put(band, kick, at, 1f); Put(band, hat, at, 0.22f); }
                        else Put(band, open, at, 0.42f);
                        if (i == 2 || i == 6) Put(band, clap, at, 0.72f);
                        if (roll) for (int k = 0; k < 2; k++) Put(band, snare, at + k * half / 2f, 0.20f + 0.09f * (i - 4) + 0.03f * k);
                        if (b.Gear > 2) Put(band, hat, at + half / 2f, 0.16f);
                        // The gallop: never on the beat, always on the way to the next.
                        Put(bass, Low(root - 12), at + half / 2f, 0.80f); if (i % 2 == 1) { Put(bass, Low(root), at, 1f); }
                    }
                    // Brass, short and off the beat.
                    foreach (int i in b.N % 2 == 0 ? new[] { 0, 3, 6 } : new[] { 0, 3, 5, 7 })
                        foreach (int up in new[] { 0, third, 7, 12 }) Put(brass, Hit(root + 12 + up), b.Start + i * half, 0.20f);
                    var tune = tunes[turn];
                    Play(b, at => { Put(band, crash, at, 0.5f); foreach (int up in new[] { 0, 7, 12, 12 + third, 19, 24 }) Put(solo, Long(root + 12 + up), at, 0.34f); },
                        (at, n) => { int note = key + 24 + tune[n % tune.Length]; Put(solo, Lead(note), at, 0.80f); Put(solo, Koto(note), at, 0.55f); Put(solo, Lead(note - 12), at, 0.24f); });
                    if (b.Next) Rise(b.Start + 4 * beat, 0.34f);
                });
                Pump(brass, 0.45f, 9f); Room(brass, 0.30f, 0.74f); Add(brass, 1f); Add(bass, 0.95f);
                Repeat(solo, beat * 0.5f, 0.24f, 0.30f); Room(solo, 0.22f, 0.76f);
                return Master(0.74f, 1.50f);
            }
        }
    }
}
