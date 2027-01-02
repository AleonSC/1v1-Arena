using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Fair
{
    /// <summary>
    /// A rag, made from nothing like all sounds here, off an old record: 32 bars in C, two beats to a bar. Three layers run together:
    /// a piano that always plays, a tuba and a man with a washboard once it starts, and a xylophone when things get out of hand. The
    /// record goes faster the further they get.
    /// </summary>
    public sealed class FairMusic
    {
        // Four to a beat, two beats to a bar
        const int Rate = 22050, Step = 2954, Bar = Step * 8, Bars = 32, Length = Bar * Bars, Layers = 3;

        /// <summary>Per bar: the bass on the first beat, on the second, and what the left hand plays in between.</summary>
        static readonly int[][] Left =
        {
            C(48, 43), C(48, 43), G(43, 50), G(47, 43), G(43, 50), G(47, 43), C(48, 43), C(48, 43), C(48, 43), C7(48, 46), F(41, 48), Fm(41, 44), C(43, 48), A(45, 52), D(50, 43), C(48, 43),
            E(40, 47), E(44, 40), A(45, 40), A(49, 45), D(38, 45), D(42, 38), G(43, 50), G(47, 43), E(40, 47), E(44, 40), A(45, 40), A(49, 45), D(38, 45), G(43, 47), C(48, 43), C(48, 43),
        };
        static int[] C(int a, int b) => new[] { a, b, 60, 64, 67 };
        static int[] C7(int a, int b) => new[] { a, b, 58, 64, 67 };
        static int[] G(int a, int b) => new[] { a, b, 59, 62, 65 };
        static int[] F(int a, int b) => new[] { a, b, 57, 60, 65 };
        static int[] Fm(int a, int b) => new[] { a, b, 56, 60, 65 };
        static int[] A(int a, int b) => new[] { a, b, 57, 61, 67 };
        static int[] D(int a, int b) => new[] { a, b, 57, 60, 66 };
        static int[] E(int a, int b) => new[] { a, b, 56, 62, 64 };

        /// <summary>The tune: for every bar, step and note in turn.</summary>
        static readonly int[][] Tune =
        {
            new[] { 0, 76, 1, 79, 3, 76, 4, 84, 6, 79 }, new[] { 0, 76, 1, 79, 3, 81, 4, 79 }, new[] { 0, 77, 1, 79, 3, 77, 4, 83, 6, 79 }, new[] { 0, 77, 1, 79, 3, 81, 4, 79 },
            new[] { 0, 77, 1, 79, 3, 77, 4, 83, 6, 81 }, new[] { 0, 79, 1, 77, 3, 74, 4, 71, 6, 74 }, new[] { 0, 76, 2, 72, 3, 76, 5, 79, 6, 84 }, new[] { 0, 84, 4, 79, 5, 80, 6, 81, 7, 83 },
            new[] { 0, 84, 2, 79, 3, 76, 5, 79, 6, 76 }, new[] { 0, 82, 2, 79, 3, 76, 5, 79, 6, 76 }, new[] { 0, 81, 1, 84, 3, 81, 4, 77, 6, 81 }, new[] { 0, 80, 1, 84, 3, 80, 4, 77 },
            new[] { 0, 79, 1, 84, 3, 79, 4, 76, 6, 79 }, new[] { 0, 81, 1, 85, 3, 81, 4, 79, 6, 76 }, new[] { 0, 74, 1, 78, 3, 81, 4, 79, 5, 77, 6, 74, 7, 71 }, new[] { 0, 72, 2, 76, 3, 79, 4, 84 },
            new[] { 0, 80, 1, 83, 3, 80, 4, 88, 6, 83 }, new[] { 0, 80, 1, 83, 3, 86, 4, 83 }, new[] { 0, 81, 1, 85, 3, 81, 4, 88, 6, 85 }, new[] { 0, 79, 1, 81, 3, 85, 4, 81 },
            new[] { 0, 78, 1, 81, 3, 78, 4, 86, 6, 81 }, new[] { 0, 78, 1, 81, 3, 84, 4, 81 }, new[] { 0, 79, 1, 83, 3, 79, 4, 86, 6, 83 }, new[] { 0, 79, 1, 80, 2, 81, 3, 82, 4, 83 },
            new[] { 0, 88, 1, 86, 3, 83, 4, 80, 6, 83 }, new[] { 0, 86, 1, 83, 3, 80, 4, 76 }, new[] { 0, 88, 1, 85, 3, 81, 4, 79, 6, 81 }, new[] { 0, 85, 1, 81, 3, 79, 4, 76 },
            new[] { 0, 81, 1, 78, 3, 74, 4, 78, 6, 81 }, new[] { 0, 83, 1, 79, 3, 77, 4, 74, 6, 71 }, new[] { 0, 72, 1, 76, 2, 79, 3, 84, 5, 79, 6, 76 }, new[] { 0, 72, 4, 67, 5, 69, 6, 71 },
        };

        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[Layers];

        readonly AudioSource[] layers = new AudioSource[Layers];
        float up, wild, speed = 1f;
        bool on;

        public FairMusic(GameObject host)
        {
            for (int i = 0; i < Layers; i++) { layers[i] = host.AddComponent<AudioSource>(); layers[i].loop = true; layers[i].playOnAwake = false; layers[i].spatialBlend = 0f; layers[i].volume = 0f; }
            if (work == null) work = new[] { Task.Run(Piano), Task.Run(Band), Task.Run(Bars_) };
        }

        /// <summary>playing: it has started and isn't over. how: 0 to 1, how much gets out of hand. fast: how fast the record goes, 1 as it should.</summary>
        public void Draw(bool playing, bool over, float how, float fast, float dt)
        {
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            if (!on)
            {
                foreach (var w in work) if (!w.IsCompleted || w.IsFaulted) return;
                for (int i = 0; i < Layers; i++)
                {
                    if (clips[i] == null) { clips[i] = AudioClip.Create("Pop 'Em music " + i, Length, 1, Rate, false); clips[i].SetData(work[i].Result, 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
                    layers[i].clip = clips[i];
                }
                double when = AudioSettings.dspTime + 0.1;
                foreach (var l in layers) l.PlayScheduled(when);
                on = true;
            }
            up = Mathf.MoveTowards(up, playing ? 1f : 0f, dt * 1.5f);
            wild = Mathf.MoveTowards(wild, how, dt * 0.6f);
            // At the end somebody puts a hand on the record
            speed = Mathf.MoveTowards(speed, over ? 0.02f : fast, dt * (over ? 2.4f : 0.25f));
            float v = 0.40f * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : 0.4f) * Mathf.Clamp01((speed - 0.1f) * 4f);
            layers[0].volume = v * Mathf.Lerp(0.55f, 1f, up);
            layers[1].volume = v * 0.9f * up;
            layers[2].volume = v * 0.75f * up * wild;
            float wow = 1f + 0.0035f * Mathf.Sin(Time.unscaledTime * 8.2f); // the hole isn't quite in the middle
            foreach (var l in layers) l.pitch = speed * wow; // all of them together, or they drift apart
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Hz(int note) => FairSounds.Hz(note);

        /// <summary>Everything goes round: what is still ringing at the end is heard at the beginning.</summary>
        static void Add(float[] o, int at, float v) => o[(at % Length + Length) % Length] += v;

        /// <summary>One key of a piano nobody has tuned since the war.</summary>
        static void Key(float[] o, int at, int note, float lasts, float loud)
        {
            float hz = Hz(note), dies = 2.2f + (note - 40) * 0.06f;
            int n = (int)(Rate * (lasts + 0.09f)), parts = Math.Min(7, (int)(5200 / hz));
            for (int k = 1; k <= Math.Max(1, parts); k++)
                foreach (double off in new[] { 1.0, 1.0062 })
                {
                    double step = hz * k * off * (1 + 0.0004 * k * k) / Rate * 2 * Math.PI, s = Math.Sin(step), c = Math.Cos(step), x = 0, y = 1;
                    float much = loud * (k == 1 ? 1f : k == 2 ? 0.62f : k == 3 ? 0.42f : 0.34f / (k - 2)) * 0.5f, fade = FairSounds.Exp(-dies * (0.7 + 0.3 * k) / Rate), env = 1f;
                    for (int i = 0; i < n; i++)
                    {
                        double nx = x * c + y * s; y = y * c - x * s; x = nx;
                        env *= fade;
                        Add(o, at + i, (float)x * env * much * Math.Min(1f, i / 40f) * Math.Min(1f, (n - i) / (Rate * 0.09f)));
                    }
                }
            var rng = new System.Random(note);
            for (int i = 0; i < 300; i++) Add(o, at + i, ((float)rng.NextDouble() - 0.5f) * loud * 0.35f * (1f - i / 300f));
        }

        static float Seconds(int steps) => steps * Step / (float)Rate;

        /// <summary>How long a note of the tune is held: until the next one.</summary>
        static int Held(int[] bar, int i) => (i + 2 < bar.Length ? bar[i + 2] : 8) - bar[i];

        internal static float[] Piano()
        {
            var o = new float[Length];
            for (int b = 0; b < Bars; b++)
            {
                var l = Left[b];
                for (int q = 0; q < 2; q++)
                {
                    Key(o, b * Bar + q * 4 * Step, l[q], 0.22f, 0.50f); Key(o, b * Bar + q * 4 * Step, l[q] - 12, 0.22f, 0.36f);
                    for (int k = 2; k < 5; k++) Key(o, b * Bar + (q * 4 + 2) * Step, l[k], 0.12f, 0.22f);
                }
                var t = Tune[b];
                for (int i = 0; i < t.Length; i += 2)
                {
                    float lasts = Math.Min(0.6f, Seconds(Held(t, i)) * 0.92f);
                    Key(o, b * Bar + t[i] * Step, t[i + 1], lasts, 0.50f);
                    if (b >= 8) Key(o, b * Bar + t[i] * Step, t[i + 1] - 12, lasts, 0.26f);
                }
            }
            // The record itself: dust and a scratch that comes round
            var rng = new System.Random(4);
            float hiss = 0f;
            for (int i = 0; i < Length; i++) { hiss += (((float)rng.NextDouble() * 2f - 1f) - hiss) * 0.5f; o[i] += hiss * 0.035f; }
            for (int i = 0; i < Length / Rate * 14; i++) Tick(o, rng.Next(Length), 0.10f + 0.35f * (float)Math.Pow(rng.NextDouble(), 4), rng);
            int turn = Length / Math.Max(1, (int)Math.Round(Length / (Rate * 0.769)));
            for (int at = 0; at < Length; at += turn) Tick(o, at + 900, 0.22f, rng);
            return Old(o, 0.80f);
        }

        static void Tick(float[] o, int at, float loud, System.Random rng) { int n = 5 + rng.Next(14); for (int i = 0; i < n; i++) Add(o, at + i, ((float)rng.NextDouble() * 2f - 1f) * loud * (1f - i / (float)n)); }

        /// <summary>Tuba, washboard, and a woodblock where the tune stops for breath.</summary>
        internal static float[] Band()
        {
            var o = new float[Length];
            var rng = new System.Random(9);
            for (int b = 0; b < Bars; b++)
            {
                for (int q = 0; q < 2; q++)
                {
                    int note = Left[b][q] - 12, n = (int)(Rate * 0.25f); double p = 0; var mouth = new FairSounds.Ringing(Rate);
                    if (note < 31) note += 12;
                    for (int i = 0; i < n; i++) { float t = i / (float)Rate; p += Hz(note) * (1 - 0.05 * FairSounds.Exp(-t * 60)) / Rate; float env = Math.Min(1f, t * 70) * Math.Min(1f, (n - i) / (Rate * 0.05f)) * (0.6f + 0.4f * FairSounds.Exp(-t * 14)); Add(o, b * Bar + q * 4 * Step + i, mouth.Run(FairSounds.Saw(p) * 0.6f + FairSounds.Sin(p), 420, 1.1f, true) * env * 0.62f); }
                }
                for (int k = 0; k < 8; k++)
                {
                    // Down, down-up
                    float loud = k % 4 == 2 ? 0.40f : k % 4 == 3 ? 0.16f : k % 4 == 0 ? 0.13f : 0f;
                    if (loud <= 0f) continue;
                    var tin = new FairSounds.Ringing(Rate); int n = (int)(Rate * (k % 4 == 2 ? 0.075f : 0.045f));
                    for (int i = 0; i < n; i++) { float t = i / (float)Rate, ridge = 0.4f + 0.6f * (FairSounds.Sin(t * 210) > 0f ? 1f : 0f); Add(o, b * Bar + k * Step + i, tin.Run((float)rng.NextDouble() * 2f - 1f, 3300, 1.4f) * ridge * loud * (1f - i / (float)n)); }
                }
                if (b % 4 == 3)
                    foreach (var (k, hz) in new[] { (5, 900), (6, 900), (7, 1180) })
                        for (int i = 0; i < Rate * 0.08f; i++) { float t = i / (float)Rate; Add(o, b * Bar + k * Step + i, (FairSounds.Sin(hz * t) + 0.4f * FairSounds.Sin(hz * 2.6 * t)) * FairSounds.Exp(-t * 55) * 0.34f); }
            }
            return Old(o, 0.80f);
        }

        /// <summary>The xylophone: the tune an octave up, and running about in between.</summary>
        internal static float[] Bars_()
        {
            var o = new float[Length];
            void Hit(int at, int note, float loud) { float hz = Hz(note); for (int i = 0; i < Rate * 0.22f; i++) { float t = i / (float)Rate; Add(o, at + i, (FairSounds.Sin(hz * t) + 0.45f * FairSounds.Sin(hz * 3 * t) * FairSounds.Exp(-t * 40) + 0.2f * FairSounds.Sin(hz * 6.1 * t) * FairSounds.Exp(-t * 90)) * FairSounds.Exp(-t * 17) * Math.Min(1f, i / 12f) * loud); } }
            for (int b = 0; b < Bars; b++)
            {
                var t = Tune[b];
                bool rests = t[t.Length - 2] == 4;
                for (int i = 0; i < t.Length; i += 2) Hit(b * Bar + t[i] * Step, t[i + 1] + 12, 0.5f);
                // Where the tune holds a note, it can't sit still
                if (rests) for (int k = 0; k < 8; k++) Hit(b * Bar + 4 * Step + k * Step / 2, Left[b][2 + new[] { 0, 1, 2, 1, 2, 0, 1, 2 }[k]] + 24 + (k > 4 ? 12 : 0), 0.26f);
            }
            return Old(o, 0.75f);
        }

        /// <summary>Through the horn, twice round, so that its beginning knows its end.</summary>
        static float[] Old(float[] v, float to)
        {
            float sum = 0f;
            foreach (float x in v) sum += x * x;
            float mean = (float)Math.Sqrt(sum / v.Length) + 1e-6f;
            const int lead = Rate / 2;
            var longer = new float[Length + lead];
            for (int i = 0; i < longer.Length; i++) longer[i] = v[(i - lead + Length) % Length] / mean * 0.32f;
            FairSounds.Horn(longer, Rate, 190f, 3600f, 1.25f);
            Array.Copy(longer, lead, v, 0, Length);
            return FairSounds.Level(v, to);
        }
    }
}
