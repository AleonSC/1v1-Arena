using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Posts
{
    /// <summary>What Post Haste can sound like. The first goes on and on.</summary>
    public enum Noise { Lake, Jab, Hook, Kick, Smack, Crack, Thump, Wood, Late, Bowl, Load, Sway, Hop, By, Creak, Splash, Gong, Slow, Roll, Glint, Rise, Count }

    /// <summary>All its sounds, worked out from nothing on other threads the first time it is played: skin, cloth, wood, bronze and water. The tools are Ricochet's.</summary>
    public static class PostsSounds
    {
        const int Rate = 32000; // as in NeonSounds
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[(int)Noise.Count];

        public static void Prepare()
        {
            if (work != null) return;
            work = new Task<float[]>[(int)Noise.Count];
            for (int k = 0; k < work.Length; k++) { var n = (Noise)k; work[k] = Task.Run(() => Make(n)); }
        }

        /// <summary>The clip, or null as long as it isn't ready.</summary>
        public static AudioClip Get(Noise n)
        {
            int k = (int)n;
            if (clips[k] != null) return clips[k];
            if (work == null || !work[k].IsCompleted || work[k].IsFaulted) return null;
            var v = work[k].Result;
            clips[k] = AudioClip.Create("Post Haste " + n, v.Length, 1, Rate, false);
            clips[k].SetData(v, 0);
            clips[k].hideFlags = HideFlags.DontUnloadUnusedAsset;
            return clips[k];
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Sin(double p) => NeonSounds.Sin(p);
        static float Exp(double v) => NeonSounds.Exp(v);
        static float Bow(float u) => u <= 0f || u >= 1f ? 0f : (float)Math.Sin(Math.PI * u);

        /// <summary>A sleeve that is quicker than the air: it swells, and is cut off. low and high in Hz, at in seconds: when it is loudest.</summary>
        static float[] Cloth(System.Random dice, float seconds, float at, float low, float high, float snap, float loud)
        {
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate);
            return NeonSounds.Of(seconds, t =>
            {
                float v = (float)dice.NextDouble() * 2f - 1f, u = t < at ? t / at : Exp(-(t - at) * 16);
                float much = u * u, flap = 1f + 0.35f * Sin(47 * t + 2 * u);
                return a.Run(v, low + (high - low) * u, 1.7f) * much * flap + b.Run(v, 4200, 1.2f) * Exp(-Math.Abs(t - at) * 90) * snap;
            }, 0.18f, 0.4f, loud, 0.7f);
        }

        /// <summary>A fist on somebody: skin on top, and the body under it like a drum.</summary>
        static float[] Blow(System.Random dice, float seconds, float deep, float falls, float skin, float skinHz, float grit, float loud)
        {
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate);
            double p = 0;
            return NeonSounds.Of(seconds, t =>
            {
                float v = (float)dice.NextDouble() * 2f - 1f;
                p += (deep + deep * 2.6 * Exp(-t * 55)) / Rate;
                float slap = a.Run(v, skinHz, 0.9f) * (Exp(-t * 75) + 0.35f * Exp(-Math.Abs(t - 0.017f) * 260)) * skin;
                return (float)Math.Tanh(Sin(p) * 1.9f) * Exp(-t * falls) + slap + b.Run(v, 520, 1.1f, true) * Exp(-t * 26) * grit;
            }, 0.22f, 0.55f, loud, 0.85f);
        }

        /// <summary>Struck bronze: tones that aren't quite in tune with each other, and beat.</summary>
        static float Bronze(float t, double hz, float bright, float falls)
        {
            float v = 0f;
            double[] parts = { 1, 1.004, 2.02, 2.74, 3.01, 4.17, 5.43, 6.79 };
            for (int i = 0; i < parts.Length; i++) v += Sin(hz * parts[i] * t + i * 0.21) * Exp(-t * falls * (0.6 + 0.55 * i)) * (i < 2 ? 0.7f : bright / (1f + 0.35f * i));
            return v;
        }

        /// <summary>
        /// What is heard with PostsFilm: a stroke for each pair of eyes and the wind of the turn between them; then, all the way round, drums
        /// that come quicker and quicker, strings, bronze and air that swell, and the blow it cuts on.
        /// </summary>
        static float[] Rise(System.Random dice)
        {
            const float cut = PostsFilm.Cut, around = PostsFilm.Around, beat = around / 4f;
            var o = new float[(int)(Rate * (cut + 3f))];
            void Drum(float t, float loud, float tight, int seed) => PostsMusic.Taiko(o, (int)(t * Rate), loud, tight, seed, false);
            Drum(0f, 1.1f, 0.8f, 801); Drum(beat, 0.35f, 0.9f, 802); Drum(PostsFilm.There, 1.1f, 0.86f, 803); Drum(around - beat * 0.5f, 0.4f, 0.95f, 804); Drum(around, 0.9f, 0.8f, 805);
            // The roll: four to a beat, then eight
            int seed = 810;
            for (float t = around + beat; t < cut - 0.01f; t += t < cut - beat * 1.01f ? beat / 4f : beat / 8f)
            {
                float u = (t - around) / (cut - around);
                Drum(t, 0.12f + 0.85f * u * u, 1.35f - 0.35f * u, seed++);
            }
            // A zither that trembles higher and higher
            int[] notes = { 50, 57, 62, 65, 69, 70, 74, 76 };
            for (int k = 0; k < 32; k++)
            {
                float u = k / 32f;
                PostsMusic.String(o, (int)((around + u * (cut - around)) * Rate), notes[k / 4] + (k % 2 == 0 ? 0 : 12), 0.10f + 0.75f * u * u, 0.5f, 0.45f + 0.4f * u, 860 + k);
            }
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate), c = new NeonSounds.Ringing(Rate);
            double p = 0, q = 0;
            for (int i = 0; i < o.Length; i++)
            {
                float t = i / (float)Rate, v = (float)dice.NextDouble() * 2f - 1f, sum = 0f;
                if (t < cut)
                {
                    float all = t / cut, u = Math.Max(0f, (t - around) / (cut - around)), end = Math.Min(1f, (cut - t) * 60f);
                    // A hum under all of it, and its fifth, that shakes more and more
                    sum += (Sin(73.4 * t) + 0.5f * Sin(110.1 * t) + 0.3f * Sin(146.8 * t)) * (0.10f + 0.34f * all * all) * (1f - 0.35f * u * (0.5f + 0.5f * Sin(12.8 * t)));
                    // The turn from one to the other
                    float w = (t - (PostsFilm.Leave + PostsFilm.There) * 0.5f) * 9f, by = 1f / (1f + w * w * w * w);
                    sum += a.Run(v, 500 + 1500 * by, 1.6f) * by * 0.9f;
                    // Bronze, backwards, and the air
                    float back = cut - t;
                    sum += Bronze(back, 146.8, 0.9f, 1.1f) * u * u * 0.30f + b.Run(v, 350 + 4200 * u * u, 1.8f) * u * u * u * 0.75f;
                    p += 293.7 * Math.Pow(2, u * u) / Rate;
                    sum += (Sin(p) + 0.5f * Sin(p * 1.5) + 0.3f * Sin(p * 2)) * u * u * u * 0.22f;
                    sum *= end;
                }
                else
                {
                    float u = t - cut;
                    q += (41 + 90 * Exp(-u * 16)) / Rate;
                    sum += (float)Math.Tanh(Sin(q) * 2.4f) * Exp(-u * 2.6) * 1.2f + Bronze(u, 98, 0.9f, 1.3f) * 0.30f + c.Run(v, 1500, 0.8f) * Exp(-u * 16) * 1.1f;
                    sum *= Math.Min(1f, (cut + 3f - t) * 1.5f);
                }
                o[i] += sum;
            }
            Drum(cut, 1.6f, 0.72f, 899);
            return NeonSounds.Level(NeonSounds.Echoed(o, 0.28f, 1.3f), 0.95f);
        }

        public static float[] Make(Noise what)
        {
            var dice = new System.Random((int)what * 71 + 9);
            float Hiss() => (float)dice.NextDouble() * 2f - 1f;
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate), c = new NeonSounds.Ringing(Rate);
            double p = 0, q = 0;
            const float dt = 1f / Rate;
            switch (what)
            {
                case Noise.Jab: return Cloth(dice, 0.26f, 0.085f, 500, 2300, 0.5f, 0.6f);
                case Noise.Hook: return Cloth(dice, 0.44f, 0.19f, 240, 1500, 0.4f, 0.8f);
                case Noise.Kick: return Cloth(dice, 0.38f, 0.15f, 180, 1050, 0.6f, 0.75f);
                case Noise.Smack: return Blow(dice, 0.34f, 105, 24, 1.5f, 1900, 0.7f, 0.85f);
                case Noise.Crack: return Blow(dice, 0.62f, 62, 10, 1.9f, 1350, 1.4f, 1f);
                case Noise.Thump: return Blow(dice, 0.46f, 78, 15, 0.9f, 820, 1.3f, 0.95f);
                case Noise.Wood: // forearms, and the bone in them
                    return NeonSounds.Of(0.26f, t =>
                    {
                        p += (150 + 180 * Exp(-t * 70)) * dt;
                        return Sin(p) * Exp(-t * 34) + (Sin(612 * t) + 0.6f * Sin(1013 * t)) * Exp(-t * 62) * 0.55f + a.Run(Hiss(), 1500, 1.2f) * Exp(-t * 85) * 0.9f;
                    }, 0.2f, 0.4f, 0.7f);
                case Noise.Late: // the arms were somewhere else
                    return NeonSounds.Of(0.36f, t =>
                    {
                        p += (92 + 210 * Exp(-t * 48)) * dt;
                        return (float)Math.Tanh(Sin(p) * 2f) * Exp(-t * 19) + a.Run(Hiss(), 700, 0.9f) * Exp(-t * 34) * 1.2f + Sin(338 * t) * Exp(-t * 50) * 0.4f;
                    }, 0.2f, 0.4f, 0.85f);
                case Noise.Bowl: // a singing bowl, struck: that block was right
                    return NeonSounds.Of(2.4f, t => Bronze(t, 622.3, 0.55f, 2.1f) * 0.6f * Math.Min(1f, 2.4f - t) + (Sin(1240 * t) + 0.5f * Sin(1810 * t)) * Exp(-t * 80) * 0.5f + a.Run(Hiss(), 3000, 1.4f) * Exp(-t * 120) * 0.7f, 0.35f, 1.4f, 0.75f);
                case Noise.Load: // cloth, drawn tight
                    return NeonSounds.Of(0.20f, t => a.Run(Hiss(), 900 + 2600 * t * 5, 2.2f) * Bow(t / 0.2f) * (0.6f + 0.4f * Sin(63 * t)), 0.1f, 0.2f, 0.35f);
                case Noise.Sway:
                    return NeonSounds.Of(0.34f, t => a.Run(Hiss(), 380 + 700 * Bow(t / 0.34f), 1.3f) * Bow(t / 0.34f) * (0.75f + 0.25f * Sin(29 * t)), 0.15f, 0.3f, 0.42f, 0.6f);
                case Noise.Hop: // off the wood, and back on to it
                    return NeonSounds.Of(0.72f, t =>
                    {
                        float u = t - 0.48f, v = Hiss();
                        p += (110 + 160 * Exp(-t * 60)) * dt; if (u > 0) q += (96 + 190 * Exp(-u * 60)) * dt;
                        return Sin(p) * Exp(-t * 30) * 0.5f + a.Run(v, 500 + 900 * Bow(t / 0.45f), 1.4f) * Bow(t / 0.45f) * 0.5f
                            + (u > 0 ? Sin(q) * Exp(-u * 24) + (Sin(287 * u) + 0.5f * Sin(471 * u)) * Exp(-u * 40) * 0.5f + b.Run(v, 900, 1f) * Exp(-u * 60) * 0.7f : 0f);
                    }, 0.2f, 0.4f, 0.6f);
                case Noise.By: // it goes past an ear
                    return NeonSounds.Of(0.55f, t =>
                    {
                        float u = (t - 0.14f) * 9f, by = 1f / (1f + u * u), f = 1f - 0.45f * (float)(Math.Atan(u) / Math.PI + 0.5), v = Hiss();
                        return by * (a.Run(v, 1700 * f, 2.4f) * 1.3f + b.Run(v, 640 * f, 1.8f));
                    }, 0.25f, 0.6f, 0.75f, 0.75f);
                case Noise.Creak: // the post gives a little, and says so
                    return NeonSounds.Of(0.85f, t =>
                    {
                        double f = 34 + 26 * Bow(t / 0.8f) + 6 * Sin(3.1 * t);
                        p += f * dt;
                        float slip = (float)(p - Math.Floor(p)) < 0.12f ? 1f : 0f; // sticks and lets go
                        return (a.Run(slip, 430, 9f) + 0.7f * b.Run(slip, 1130, 11f)) * Bow(Math.Min(1f, t / 0.85f)) * 1.4f;
                    }, 0.25f, 0.5f, 0.6f);
                case Noise.Splash:
                    return NeonSounds.Of(2.4f, t =>
                    {
                        float v = Hiss(), drops = 0f;
                        p += (44 + 130 * Exp(-t * 14)) * dt;
                        // Drops that come down again, each with a little hole in the water that sings
                        for (int i = 0; i < 26; i++) { float u = t - (0.42f + 1.5f * ((i * 61) % 97) / 97f); if (u > 0 && u < 0.09f) drops += Sin((520 + (i * 137) % 900) * u * (1 + 5 * u)) * Exp(-u * 46); }
                        return (float)Math.Tanh(Sin(p) * 2.2f) * Exp(-t * 7) + a.Run(v, 420 + 2600 * Exp(-t * 5), 0.8f) * Math.Min(1f, t * 60) * Exp(-t * 3.4) * 1.5f + b.Run(v, 3600, 0.9f) * Exp(-Math.Abs(t - 0.34f) * 6) * 0.5f + drops * 0.16f;
                    }, 0.3f, 1.2f, 1f);
                case Noise.Gong: // a big one, that takes a moment to open
                    return NeonSounds.Of(4.2f, t =>
                    {
                        float open = 1f - Exp(-t * 7);
                        p += (63 + 30 * Exp(-t * 20)) * dt;
                        return (Sin(p) * Exp(-t * 1.5) * 1.1f + Bronze(t, 131, 0.9f * open, 0.75f) * 0.55f + Bronze(t, 197.3, 0.8f * open, 1.0f) * 0.35f) * Math.Min(1f, (4.2f - t) * 0.6f) + a.Run(Hiss(), 2300, 0.8f) * open * Exp(-t * 2.8) * 0.35f + b.Run(Hiss(), 600, 1f) * Exp(-t * 40);
                    }, 0.4f, 2.2f, 0.95f, 0.75f);
                case Noise.Slow: // the breath that is held
                    return NeonSounds.Of(0.9f, t => { p += (36 + 70 * Exp(-t * 5)) * dt; float v = Math.Min(1f, t * 20) * Exp(-t * 3.6); return Sin(p) * v * 1.4f + a.Run(Hiss(), 160 + 1500 * Exp(-t * 6), 2.4f) * v * 0.6f; }, 0.4f, 0.9f, 0.7f);
                case Noise.Roll: // the big drum, quicker and quicker, and one last stroke
                {
                    var when = new System.Collections.Generic.List<float>();
                    for (float t = 0f, gap = 0.30f; t < 1.75f; t += gap, gap = Math.Max(0.055f, gap * 0.86f)) when.Add(t);
                    when.Add(1.98f);
                    var o = new float[(int)(Rate * 3.2f)];
                    for (int i = 0; i < when.Count; i++) PostsMusic.Taiko(o, (int)(when[i] * Rate), i == when.Count - 1 ? 1.3f : 0.4f + 0.5f * i / when.Count, i == when.Count - 1 ? 0.8f : 1.1f, 700 + i, false);
                    return NeonSounds.Level(NeonSounds.Echoed(o, 0.35f, 1.4f), 0.95f);
                }
                case Noise.Glint: // a blade that catches the light: small, high, and gone at once
                    return NeonSounds.Of(0.42f, t => (Sin(2960 * t) + 0.55f * Sin(4433 * t) + 0.3f * Sin(6270 * t)) * Exp(-t * 17) * Math.Min(1f, t * 900) + a.Run(Hiss(), 5200, 1.6f) * Exp(-t * 90) * 0.6f, 0.22f, 0.5f, 0.55f);
                case Noise.Rise: return Rise(dice);
                default: // Lake: small waves against wood, and the wind that makes them
                {
                    int n = Rate * 9, over = Rate;
                    var raw = new float[n + over];
                    for (int i = 0; i < raw.Length; i++)
                    {
                        float t = i * dt, v = Hiss(), gust = 0.55f + 0.45f * Sin(t / 4.5 + 0.1) * Sin(t / 2.7);
                        float lap = 0f;
                        for (int k = 0; k < 7; k++) { float u = t - (0.4f + k * 1.37f + 0.5f * ((k * 37) % 11) / 11f); if (u > 0 && u < 0.8f) lap += Bow(u / 0.8f) * (0.5f + 0.5f * ((k * 53) % 7) / 7f); }
                        raw[i] = a.Run(v, 300 + 160 * gust, 0.8f) * gust * 0.45f + b.Run(v, 620 + 500 * lap, 1.6f) * lap * 0.8f + c.Run(v, 120, 0.7f, true) * 0.3f;
                    }
                    NeonSounds.Dull(raw, 0.5f);
                    return NeonSounds.Level(NeonSounds.Closed(raw, n), 0.7f);
                }
            }
        }
    }
}
