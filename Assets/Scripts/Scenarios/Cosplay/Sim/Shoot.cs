using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cosplay.Sim
{
    /// <summary>Somebody at the convention. Look: a costume (see Venue.Name), or from Venue.Costumes on one of the visitors. Lamp: the light where they stand, see Spot.
    /// Home: where they were at first. Going: how much they walk, from 0 to 1, and Step how far they are with a left and a right step, from 0 to 2 pi; see Life.</summary>
    public struct Person { public int Look; public Vector2 At, Home; public float Yaw, Size, Going, Step; public byte Coat, Legs; public Vector4 Lamp; }

    /// <summary>What came of a photo: nobody in it, too far away to see who it is, the wrong person, one from the list.</summary>
    public enum Photo { Nobody, Small, Wrong, Found }

    /// <summary>
    /// The game itself: who stands where, the list they share, and who has photographed whom. Nothing in here has anything to do with
    /// the screen. Both machines fill the same hall from the same seed, so only the photos need to be told.
    /// </summary>
    public sealed class Shoot
    {
        public const int Coats = 24, Trousers = 8; // the first six coats are dark, and worn more often: how many colours there are for each: see Crowd
        public readonly int Seed;
        public readonly Venue Venue;
        public readonly Person[] People;
        /// <summary>Who is on the list, as places in People.</summary>
        public readonly int[] List = new int[Rules.List];
        /// <summary>Who has their photo, or -1.</summary>
        public readonly int[] Owner = new int[Rules.List];
        /// <summary>For how much longer they can't take a photo, and how often they got the wrong person.</summary>
        public readonly float[] Wait = new float[2];
        public readonly int[] Misses = new int[2];
        /// <summary>Since the start, and since somebody on the list was photographed.</summary>
        public float Clock, Quiet;

        /// <summary>What everybody else does meanwhile.</summary>
        public readonly Life Life;
        uint dice;

        public Shoot(Venue venue, int seed)
        {
            Venue = venue; Seed = seed;
            dice = (uint)seed * 2654435761u ^ 0x5bd1e995u; if (dice == 0) dice = 1;
            for (int i = 0; i < 8; i++) Roll(2);
            People = Deal(out var walkers);
            Life = new Life(People, venue.Walks, walkers);
            for (int i = 0; i < Owner.Length; i++) Owner[i] = -1;
        }

        /// <summary>The same numbers on every machine.</summary>
        int Roll(int below) { dice ^= dice << 13; dice ^= dice >> 17; dice ^= dice << 5; return (int)(dice % (uint)below); }
        float Roll(float from, float to) => from + (to - from) * Roll(4096) / 4095f;

        int[] Shuffled(int n)
        {
            var a = new int[n];
            for (int i = 0; i < n; i++) { int j = Roll(i + 1); a[i] = a[j]; a[j] = i; }
            return a;
        }

        Person[] Deal(out List<Life.Walker> walkers)
        {
            var spots = Venue.Spots;
            var walks = Venue.Walks;
            // Where those on the list are: near enough, nothing in front of them, and not all in one corner. Less picky each time round.
            var where = new List<int>();
            var order = Shuffled(spots.Length);
            for (int pass = 0; where.Count < Rules.List; pass++)
                foreach (int i in order)
                {
                    if (where.Count == Rules.List) break;
                    var s = spots[i];
                    float far = s.At.magnitude;
                    bool good = s.Shows >= Rules.Shows && !walks.Taken[i] && !walks.Passed[i] && Mathf.Abs(Mathf.Atan2(s.At.x, s.At.y)) * Mathf.Rad2Deg < Rules.Aside - 2f && far > Rules.Nearest && far < Rules.Furthest;
                    Vector2 across = new Vector2(s.At.y, -s.At.x) * (Life.Room / Mathf.Max(1f, far));
                    good = good && Venue.Sees(s.At) && Venue.Sees(s.At + across) && Venue.Sees(s.At - across); // they shift about a little
                    // As many from the back as from the front, though there's more room at the back
                    if (pass == 0) good &= far < Rules.Nearest + (Rules.Furthest - Rules.Nearest) * (where.Count + 1f) / Rules.List;
                    foreach (int j in where) good &= j != i && (spots[j].At - s.At).magnitude > (pass < 2 ? Rules.Apart : 3f);
                    if (good) where.Add(i);
                }

            // Nobody stands right in front of them: whatever is above the hips can be seen
            var gone = new bool[spots.Length];
            foreach (int i in where)
            {
                Vector2 at = spots[i].At, way = at.normalized;
                float before = at.magnitude * Rules.InFront;
                for (int j = 0; j < spots.Length; j++)
                {
                    Vector2 d = at - spots[j].At;
                    float along = Vector2.Dot(d, way), side = Mathf.Abs(d.x * way.y - d.y * way.x);
                    if (j != i && (along > 0f && along < before && side < 0.62f || d.sqrMagnitude < 0.95f * 0.95f)) gone[j] = true;
                }
            }

            // Five different heads on five different bodies. Everybody else who has the head has another body, and the other way round
            int[] heads = Shuffled(Venue.Heads.Length), bodies = Shuffled(Venue.Bodies.Length);
            var listed = new int[Rules.List];
            for (int i = 0; i < listed.Length; i++) listed[i] = heads[i] * Venue.Bodies.Length + bodies[i];
            var turn = Shuffled(Rules.List); // the list doesn't go from near to far
            var all = new List<Person>(spots.Length);
            for (int i = 0; i < spots.Length; i++)
            {
                int entry = where.IndexOf(i);
                if ((gone[i] || walks.Taken[i]) && entry < 0) continue;
                var at = spots[i].At;
                float face = Mathf.Atan2(-at.x, -at.y) * Mathf.Rad2Deg; // to the balcony
                var p = new Person { At = at, Home = at, Lamp = spots[i].Lamp, Size = Roll(0.94f, 1.06f), Coat = (byte)Roll(Roll(100) < 38 ? 6 : Coats), Legs = (byte)Roll(Trousers) };
                if (entry >= 0) { List[turn[entry]] = all.Count; p.Look = listed[turn[entry]]; p.Yaw = face + Roll(-55f, 55f); p.Size = 1f; }
                else if (Roll(100) < Rules.Decoys)
                {
                    do p.Look = Roll(Venue.Costumes); while (Array.IndexOf(listed, p.Look) >= 0);
                    p.Yaw = face + Roll(-110f, 110f);
                }
                else
                {
                    p.Look = Venue.Costumes + Roll(Venue.Visitors.Length);
                    p.Yaw = spots[i].Carpet ? -28f + 90f * Roll(4) + Roll(-25f, 25f) : Roll(0f, 360f); // on the carpet they go along it
                }
                all.Add(p);
            }

            // And those who walk, one after the other: alone, or close behind somebody
            walkers = new List<Life.Walker>();
            for (int l = 0; l < walks.Lanes.Length; l++)
            {
                float length = walks.Lanes[l].Length;
                for (float at = 0f; at < length - Rules.Behind; at += Roll(100) < 65 ? Roll(Rules.Behind, 1.3f) : Roll(1.3f, 2.8f))
                {
                    var p = new Person { Size = Roll(0.94f, 1.06f), Coat = (byte)Roll(Roll(100) < 38 ? 6 : Coats), Legs = (byte)Roll(Trousers), Home = new Vector2(Roll(-9f, 9f), Roll(-9f, 9f)) };
                    if (Roll(100) < Rules.Decoys) do p.Look = Roll(Venue.Costumes); while (Array.IndexOf(listed, p.Look) >= 0);
                    else p.Look = Venue.Costumes + Roll(Venue.Visitors.Length);
                    walkers.Add(new Life.Walker { Lane = l, From = at, Wide = Roll(-0.08f, 0.08f), Ease = Roll(0f, 6.28f) });
                    all.Add(p);
                }
            }
            return all.ToArray();
        }

        public Vector3 At(int person) => new Vector3(People[person].At.x, 0f, People[person].At.y);
        public string Name(int entry) => Venue.Name(People[List[entry]].Look);
        /// <summary>Where they are on the list, or -1.</summary>
        public int Entry(int person) => Array.IndexOf(List, person);

        public int Count(int player) { int n = 0; foreach (int o in Owner) if (o == player) n++; return n; }
        public int Left => Count(-1);

        // ---------------------------------------------------------------- how it goes

        public float TimeLeft => Mathf.Max(0f, Rules.Seconds - Clock);
        /// <summary>Time is up and they were level: the next photo wins.</summary>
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

        /// <summary>A player takes a photo of somebody, big enough to see who it is.</summary>
        public Photo Try(int player, int person)
        {
            if (Over || Wait[player] > 0f || person < 0 || person >= People.Length) return Photo.Nobody;
            int entry = Entry(person);
            Wait[player] = entry < 0 ? Rules.Wait : Rules.Shutter;
            if (entry < 0) { Misses[player]++; return Photo.Wrong; }
            if (Owner[entry] >= 0) return Photo.Nobody; // everybody has that one already
            Owner[entry] = player;
            Quiet = 0f;
            return Photo.Found;
        }

        // ---------------------------------------------------------------- the loudspeakers

        /// <summary>Who they are talking about, as a place on the list, or -1. Always the first that's still missing.</summary>
        public int Called => Quiet < Rules.Quiet || Over ? -1 : Array.IndexOf(Owner, -1);

        /// <summary>Not right on them, only with them somewhere in it.</summary>
        public void Spotlight(out Vector3 at, out float wide)
        {
            float k = Mathf.Clamp01((Quiet - Rules.Quiet) / Rules.Closing);
            wide = Mathf.Lerp(Rules.SpotFrom, Rules.SpotTo, k * (2f - k));
            int n = Mathf.Max(0, Called);
            float a = Seed % 997 + n * 2.4f, off = wide * 0.55f;
            at = At(List[n]) + new Vector3(Mathf.Sin(a) * off, 0f, Mathf.Cos(a) * off);
        }

        public string Whereabouts(int entry) => Venue.Near(People[List[entry]].At);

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
