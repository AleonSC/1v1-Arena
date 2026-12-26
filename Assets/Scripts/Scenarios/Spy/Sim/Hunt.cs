using System;
using System.Collections.Generic;
using UnityEngine;

namespace Spy.Sim
{
    /// <summary>One of the things as it lies on the island this time.</summary>
    public struct Placed { public int What, Spot; public float Yaw; }

    public enum Pick { Nothing, Found, Wrong }

    /// <summary>
    /// The game itself: what lies where, the list they share, and who has found what. Nothing in here has anything to do with the
    /// screen. Both machines deal the same island from the same seed, so only the finds need to be told.
    /// </summary>
    public sealed class Hunt
    {
        public readonly int Seed;
        public readonly Isle Isle;
        public readonly Placed[] All = new Placed[Rules.Around];
        /// <summary>What is on the list, as places in All.</summary>
        public readonly int[] List = new int[Rules.List];
        /// <summary>Who has found it, or -1.</summary>
        public readonly int[] Owner = new int[Rules.List];
        /// <summary>For how much longer they can't pick anything, and how often they were wrong.</summary>
        public readonly float[] Wait = new float[2];
        public readonly int[] Misses = new int[2];
        /// <summary>Since the start, and since something was found.</summary>
        public float Clock, Quiet;

        uint dice;

        public Hunt(Isle isle, int seed)
        {
            Isle = isle; Seed = seed;
            dice = (uint)seed * 2654435761u ^ 0x5bd1e995u; if (dice == 0) dice = 1;
            for (int i = 0; i < 8; i++) Roll(2);
            Deal();
        }

        /// <summary>The same numbers on every machine.</summary>
        int Roll(int below) { dice ^= dice << 13; dice ^= dice >> 17; dice ^= dice << 5; return (int)(dice % (uint)below); }

        int[] Shuffled(int n)
        {
            var a = new int[n];
            for (int i = 0; i < n; i++) { int j = Roll(i + 1); a[i] = a[j]; a[j] = i; }
            return a;
        }

        void Deal()
        {
            int[] what = Shuffled(Isle.Things.Length), where = Shuffled(Isle.Spots.Length);
            for (int i = 0; i < All.Length; i++) All[i] = new Placed { What = what[i], Spot = where[i], Yaw = Roll(360) };
            // The list: first those that make a good search, and never two next to each other. Less picky each time round.
            int n = 0;
            for (int pass = 0; n < List.Length; pass++)
                for (int i = 0; i < All.Length && n < List.Length; i++)
                {
                    var s = Isle.Spots[All[i].Spot];
                    int shown = s.Shown;
                    bool good = shown >= Rules.FewestSides && shown <= Rules.MostSides || pass > 1;
                    for (int j = 0; j < n; j++) good &= List[j] != i && (pass > 0 || (Isle.Spots[All[List[j]].Spot].At - s.At).magnitude >= Rules.Apart);
                    if (good) List[n++] = i;
                }
            for (int i = 0; i < Owner.Length; i++) Owner[i] = -1;
        }

        public Vector3 At(int placed) => Isle.Spots[All[placed].Spot].At;
        public Solid Shape(int placed) => Isle.Things[All[placed].What].Shape;
        public string Name(int entry) => Isle.Things[All[List[entry]].What].Name;
        /// <summary>Where it is on the list, or -1.</summary>
        public int Entry(int placed) => Array.IndexOf(List, placed);

        public int Count(int player) { int n = 0; foreach (int o in Owner) if (o == player) n++; return n; }
        public int Left { get { int n = 0; foreach (int o in Owner) if (o < 0) n++; return n; } }

        // ---------------------------------------------------------------- how it goes

        public float TimeLeft => Mathf.Max(0f, Rules.Seconds - Clock);
        /// <summary>Time is up and they were level: the next find wins.</summary>
        public bool Sudden => Clock >= Rules.Seconds && !Over;
        public bool Over
        {
            get
            {
                int a = Count(0), b = Count(1);
                return a >= Rules.ToWin || b >= Rules.ToWin || Clock >= Rules.Seconds && a != b || Clock >= Rules.Seconds + Rules.Extra;
            }
        }
        public int Winner { get { int a = Count(0), b = Count(1); return a > b ? 0 : b > a ? 1 : -1; } }

        public void Step(float dt)
        {
            if (Over) return;
            Clock += dt; Quiet += dt;
            for (int p = 0; p < 2; p++) Wait[p] = Mathf.Max(0f, Wait[p] - dt);
        }

        /// <summary>A player picks one of the things, or -1: something that only belongs to the island.</summary>
        public Pick Try(int player, int placed)
        {
            if (Over || Wait[player] > 0f || placed >= All.Length) return Pick.Nothing;
            int entry = placed < 0 ? -1 : Entry(placed);
            if (entry < 0) { Wait[player] = Rules.Wait; Misses[player]++; return Pick.Wrong; }
            if (Owner[entry] >= 0) return Pick.Nothing;
            Owner[entry] = player;
            Quiet = 0f;
            return Pick.Found;
        }

        // ---------------------------------------------------------------- the ring that helps

        /// <summary>What the ring is round, as a place on the list, or -1. Always the first that is still to be found.</summary>
        public int Hinted => Quiet < Rules.Quiet || Over ? -1 : Array.IndexOf(Owner, -1);

        /// <summary>Not round the thing itself, only with it somewhere inside.</summary>
        public void Ring(out Vector3 at, out float wide)
        {
            float k = Mathf.Clamp01((Quiet - Rules.Quiet) / Rules.Closing);
            wide = Mathf.Lerp(Rules.RingFrom, Rules.RingTo, k * (2f - k));
            int n = Mathf.Max(0, Hinted);
            float a = Seed % 997 + n * 2.4f, off = wide * 0.6f;
            at = At(List[n]) + new Vector3(Mathf.Sin(a) * off, 0f, Mathf.Cos(a) * off);
        }

        // ---------------------------------------------------------------- for the other machine

        public const int Size = Rules.List + 7;
        public static int SeedOf(float[] d, int at) => (int)d[at];

        public void Save(float[] d, int at)
        {
            d[at++] = Seed; d[at++] = Clock; d[at++] = Quiet;
            for (int p = 0; p < 2; p++) { d[at++] = Wait[p]; d[at++] = Misses[p]; }
            foreach (int o in Owner) d[at++] = o;
        }

        public void Load(float[] d, int at)
        {
            at++; Clock = d[at++]; Quiet = d[at++];
            for (int p = 0; p < 2; p++) { Wait[p] = d[at++]; Misses[p] = (int)d[at++]; }
            for (int i = 0; i < Owner.Length; i++) Owner[i] = Mathf.Clamp((int)d[at++], -1, 1);
        }
    }
}
