using System.Collections.Generic;
using UnityEngine;

namespace Sector.Sim
{
    /// <summary>A target by the road. Beat: of its leg. High: metres above the road.</summary>
    public struct Mark
    {
        public float Beat, High;
        public int Sixteenth;
    }

    /// <summary>Something in the way: a gap to jump over or a beam to slide under. The legs do that by themselves. At: metres from the start. Half: how far before and after they are at it.</summary>
    public struct Block
    {
        public bool Slide;
        public int Leg;
        public float Beat, At, Half;
    }

    /// <summary>
    /// The road both of them run, laid out in beats: each target has a fixed place, so whoever is there hears the note that belongs to it. It is
    /// the same every time, but for its turns.
    /// </summary>
    public sealed class Course
    {
        /// <summary>Metres of road beyond the finish.</summary>
        public const int Beyond = 150;

        public readonly Mark[][] Marks = new Mark[Rules.Legs][];
        public readonly List<Block> Blocks = new List<Block>();
        /// <summary>Metres for a beat in each leg, and where each leg begins. The last one is the finish.</summary>
        public readonly float[] Metres = new float[Rules.Legs], From = new float[Rules.Legs + 1];
        public float Length => From[Rules.Legs];
        /// <summary>For every metre: which way the road goes (metres to the right for one ahead), how far to the right it is by then, and how high.</summary>
        public readonly float[] Heading, Across, High;

        public Course(int seed)
        {
            for (int leg = 0; leg < Rules.Legs; leg++)
            {
                Metres[leg] = Rules.Pace * 60f / Rules.Bpm[leg];
                From[leg + 1] = From[leg] + Metres[leg] * Rules.Beats;
                var marks = new List<Mark>();
                for (int bar = 0; bar < Rules.Bars; bar++)
                {
                    foreach (string one in Song.Chart[leg][bar].Split(','))
                    {
                        var two = one.Trim().Split(' ');
                        int s = int.Parse(two[0]), note = int.Parse(two[1]);
                        marks.Add(new Mark { Beat = bar * 4 + s / 4f, Sixteenth = bar * 16 + s, High = 1f + Mathf.Clamp01((note - 62) / 26f) * 1.525f });
                    }
                    if (bar % 2 == 0 || bar == Rules.Bars - 1) continue;
                    bool slide = (bar + leg * 2) / 2 % 2 == 1;
                    float beat = bar * 4 + 3.2f;
                    Blocks.Add(new Block { Slide = slide, Leg = leg, Beat = beat, At = From[leg] + beat * Metres[leg], Half = (slide ? 0.62f : 0.8f) * Metres[leg] });
                }
                Marks[leg] = marks.ToArray();
            }

            // Turns and hills, and straight and level where somebody has to stand and aim
            int n = Mathf.CeilToInt(Length) + Beyond;
            Heading = new float[n]; Across = new float[n]; High = new float[n];
            float other = new Foresight.Dice(seed).Next(628) * 0.01f;
            for (int i = 1; i < n; i++)
            {
                float free = 1f;
                foreach (float f in From) free = Mathf.Min(free, Mathf.Clamp01((Mathf.Abs(i - f) - 9f) / 16f));
                free = free * free * (3f - 2f * free);
                float h = Heading[i - 1];
                Heading[i] = h + free * (0.034f * Mathf.Sin(i / 15f + other) + 0.016f * Mathf.Sin(i / 6.3f) - h * 0.012f);
                Across[i] = Across[i - 1] + (h + Heading[i]) * 0.5f;
                High[i] = free * (0.95f * Mathf.Sin(i / 11.5f) + 0.5f * Mathf.Sin(i / 27f + 2f));
            }
        }

        /// <summary>One of the three, between two metres. Before the start and past the end it stays as it is there.</summary>
        public static float Look(float[] all, float at)
        {
            at = Mathf.Clamp(at, 0f, all.Length - 1.001f);
            int i = (int)at;
            return all[i] + (all[i + 1] - all[i]) * (at - i);
        }

        /// <summary>Metres from the start for a beat of a leg.</summary>
        public float Place(int leg, float beat) => From[leg] + beat * Metres[leg];

        /// <summary>How somebody gets past whatever is here: how high up they are over a gap, how low down under a beam, 0 to 1.</summary>
        public void Hop(float at, out float up, out float low)
        {
            up = low = 0f;
            foreach (var b in Blocks)
            {
                float u = Mathf.Abs(at - b.At) / b.Half;
                if (!b.Slide && u < 1f) up = 1f - u * u;
                else if (b.Slide && u < 1.25f) { low = Mathf.Clamp01((1.25f - u) / 0.55f); low = low * low * (3f - 2f * low); }
            }
        }
    }
}
