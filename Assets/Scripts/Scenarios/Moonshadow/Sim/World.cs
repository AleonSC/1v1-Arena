using System.Collections.Generic;
using UnityEngine;

namespace Moon.Sim
{
    /// <summary>What a line through the world stops at.</summary>
    public enum Through
    {
        /// <summary>A body: everything.</summary>
        Nothing,
        /// <summary>A look: lattice doesn't matter, paper does.</summary>
        Lattice,
        /// <summary>A blade: paper doesn't matter either.</summary>
        Paper,
        /// <summary>A climber: lattice holds, no panel does.</summary>
        Panels,
    }

    public struct Hit
    {
        public Vector3 At, Out;
        public float Far;
        public Solid Solid;
        /// <summary>Or a panel; -1 if it was something solid.</summary>
        public int Panel;
        public Stuff Stuff => Solid != null ? Solid.Stuff : Stuff.Paper;
    }

    /// <summary>The village as it is now: which doors are open, what is torn, which lamps are lit. Everything that asks "is there something there" asks it.</summary>
    public sealed class World
    {
        public readonly Village Place;
        /// <summary>0 shut .. 1 open.</summary>
        public readonly float[] Open;
        /// <summary>Which way it's going.</summary>
        public readonly bool[] Wide;
        /// <summary>Broken through: only the splinters of the frame are left.</summary>
        public readonly bool[] Burst;
        public readonly bool[] Lit;

        const float Cell = 2f;
        const int Across = 34, Up = 28;
        readonly int[][] solids = new int[Across * Up][], panels = new int[Across * Up][];
        readonly int[] seenSolid, seenPanel;
        int stamp;
        readonly int[] near = new int[512], leaves = new int[256];
        int nearCount, leafCount;

        public World(Village place)
        {
            Place = place;
            Open = new float[place.Panels.Count];
            Wide = new bool[place.Panels.Count];
            Burst = new bool[place.Panels.Count];
            Lit = new bool[place.Lamps.Count];
            seenSolid = new int[place.Solids.Count];
            seenPanel = new int[place.Panels.Count];
            Reset();
            var a = new List<int>[Across * Up];
            var b = new List<int>[Across * Up];
            for (int i = 0; i < a.Length; i++) { a[i] = new List<int>(); b[i] = new List<int>(); }
            for (int i = 0; i < place.Solids.Count; i++) Put(a, i, place.Solids[i].Min, place.Solids[i].Max);
            for (int i = 0; i < place.Panels.Count; i++)
            {
                var p = place.Panels[i];
                Vector3 e = p.Way * 0.55f + p.Out * 0.1f;
                Put(b, i, Vector3.Min(p.At(0f), p.At(1f)) - e, Vector3.Max(p.At(0f), p.At(1f)) + e);
            }
            for (int i = 0; i < a.Length; i++) { solids[i] = a[i].ToArray(); panels[i] = b[i].ToArray(); }
        }

        /// <summary>As it is before anyone has been about.</summary>
        public void Reset()
        {
            for (int i = 0; i < Open.Length; i++) { Open[i] = 0f; Wide[i] = Burst[i] = false; }
            for (int i = 0; i < Lit.Length; i++) Lit[i] = Place.Lamps[i].Lit;
        }

        static int Col(float x) => Mathf.Clamp((int)((x + Across * Cell * 0.5f) / Cell), 0, Across - 1);
        static int Line(float z) => Mathf.Clamp((int)((z + Up * Cell * 0.5f) / Cell), 0, Up - 1);

        static void Put(List<int>[] cells, int i, Vector3 lo, Vector3 hi)
        {
            for (int z = Line(lo.z - 0.05f); z <= Line(hi.z + 0.05f); z++)
                for (int x = Col(lo.x - 0.05f); x <= Col(hi.x + 0.05f); x++) cells[z * Across + x].Add(i);
        }

        void Gather(int c)
        {
            foreach (int i in solids[c]) if (seenSolid[i] != stamp && nearCount < near.Length) { seenSolid[i] = stamp; near[nearCount++] = i; }
            foreach (int i in panels[c]) if (seenPanel[i] != stamp && leafCount < leaves.Length) { seenPanel[i] = stamp; leaves[leafCount++] = i; }
        }

        void Gather(Vector3 lo, Vector3 hi)
        {
            stamp++;
            nearCount = leafCount = 0;
            for (int z = Line(lo.z); z <= Line(hi.z); z++)
                for (int x = Col(lo.x); x <= Col(hi.x); x++) Gather(z * Across + x);
        }

        /// <summary>A leaf that is still in the way of something.</summary>
        bool Whole(int panel) => !Burst[panel];

        // ------------------------------------------------------------------ looking down

        /// <summary>The highest thing to stand on at a spot, no higher than from. Far below anything if there's nothing.</summary>
        public float Top(float x, float z, float from, out Vector3 up, out Stuff stuff, bool thin = false)
        {
            float best = -100f;
            up = Vector3.up;
            stuff = Stuff.Earth;
            foreach (int i in solids[Line(z) * Across + Col(x)])
            {
                var s = Place.Solids[i];
                if (s.Thin && !thin || x < s.Min.x || x > s.Max.x || z < s.Min.z || z > s.Max.z || s.Max.y <= best) continue;
                if (s.Top(x, z, from, out float y, out var n) && y > best) { best = y; up = n; stuff = s.Stuff; }
            }
            return best;
        }

        public float Top(float x, float z, float from, bool thin = false) => Top(x, z, from, out _, out _, thin);

        static readonly Vector3[] round = { new Vector3(0.2f, 0f, 0f), new Vector3(-0.2f, 0f, 0f), new Vector3(0f, 0f, 0.2f), new Vector3(0f, 0f, -0.2f) };

        /// <summary>The floor under somebody's feet: the middle counts, and only if there's nothing there the edges do.</summary>
        public float Floor(Vector3 feet, float above, float below, out Vector3 up, out Stuff stuff)
        {
            float y = Top(feet.x, feet.z, feet.y + above, out up, out stuff);
            if (y >= feet.y - below) return y;
            foreach (var o in round)
            {
                float e = Top(feet.x + o.x, feet.z + o.z, feet.y + above, out var n, out var s);
                if (e > y) { y = e; up = n; stuff = s; }
            }
            return y;
        }

        // ------------------------------------------------------------------ along a line

        /// <summary>What a line from a to b runs into first.</summary>
        public bool Ray(Vector3 a, Vector3 b, Through through, out Hit hit)
        {
            hit = new Hit { Panel = -1, Far = 1f };
            Vector3 way = b - a;
            bool found = false;
            stamp++;
            nearCount = leafCount = 0;
            // The cells it crosses, one after the other
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(way.x), Mathf.Abs(way.z)) / (Cell * 0.5f)));
            for (int i = 0; i <= steps; i++)
            {
                Vector3 p = a + way * ((float)i / steps);
                int c = Col(p.x), r = Line(p.z);
                Gather(r * Across + c);
                if (i == 0) continue;
                Vector3 q = a + way * ((i - 0.5f) / steps);
                Gather(Line(q.z) * Across + c);
                Gather(r * Across + Col(q.x));
                Gather(Line(q.z) * Across + Col(q.x));
            }
            for (int k = 0; k < nearCount; k++)
            {
                var s = Place.Solids[near[k]];
                if (s.Open && through != Through.Nothing && through != Through.Panels) continue;
                if (s.Ray(a, way, hit.Far, out float t, out var n) && t <= hit.Far) { hit.Far = t; hit.Out = n; hit.Solid = s; found = true; }
            }
            for (int k = 0; k < leafCount && through != Through.Panels; k++)
            {
                int i = leaves[k];
                var p = Place.Panels[i];
                if (!Whole(i) || through == Through.Paper && !p.Wood) continue;
                if (Leaf(p, i, a, way, out float t) && t <= hit.Far)
                {
                    hit.Far = t;
                    hit.Out = Vector3.Dot(way, p.Out) > 0f ? -p.Out : p.Out;
                    hit.Solid = null;
                    hit.Panel = i;
                    found = true;
                }
            }
            hit.At = a + way * hit.Far;
            return found;
        }

        /// <summary>Where a line crosses a leaf.</summary>
        bool Leaf(Panel p, int i, Vector3 a, Vector3 way, out float t)
        {
            t = 0f;
            Vector3 at = p.At(Open[i]);
            float along = Vector3.Dot(way, p.Out);
            if (Mathf.Abs(along) < 1e-6f) return false;
            t = Vector3.Dot(at - a, p.Out) / along;
            if (t < 0f || t > 1f) return false;
            Vector3 h = a + way * t - at;
            return h.y >= 0f && h.y <= p.High && Mathf.Abs(Vector3.Dot(h, p.Way)) <= 0.5f;
        }

        public bool Clear(Vector3 a, Vector3 b, Through through) => !Ray(a, b, through, out _);

        /// <summary>The paper leaves a blade goes through from a to b.</summary>
        public int Leaves(Vector3 a, Vector3 b, int[] into)
        {
            int n = 0;
            Gather(Vector3.Min(a, b), Vector3.Max(a, b));
            for (int k = 0; k < leafCount && n < into.Length; k++)
                if (Whole(leaves[k]) && !Place.Panels[leaves[k]].Wood && Leaf(Place.Panels[leaves[k]], leaves[k], a, b - a, out _)) into[n++] = leaves[k];
            return n;
        }

        // ------------------------------------------------------------------ bodies

        /// <summary>
        /// Moves a body out of whatever it's in. lift: this much of its legs doesn't count (what it can step over).
        /// ghost: it goes through paper and lattice. Gives the wall it touched last, and which leaf that was (-1: none).
        /// </summary>
        public bool Push(ref Vector3 feet, float lift, float tall, float r, bool ghost, out Vector3 wall, out int leaf, out bool head)
        {
            bool any = head = false;
            wall = Vector3.zero;
            leaf = -1;
            Gather(feet - new Vector3(r + 0.3f, 0f, r + 0.3f), feet + new Vector3(r + 0.3f, tall, r + 0.3f));
            for (int go = 0; go < 4; go++)
            {
                float worst = -0.0005f;
                Vector3 outward = Vector3.zero;
                int which = -1;
                Vector3 low = feet + Vector3.up * Mathf.Min(lift + r, tall - r), high = feet + Vector3.up * (tall - r);
                Vector3 lo = feet + new Vector3(-r, lift, -r), hi = feet + new Vector3(r, tall, r);
                for (int k = 0; k < nearCount; k++)
                {
                    var s = Place.Solids[near[k]];
                    if (ghost && s.Open || !s.Near(lo, hi)) continue;
                    float g = s.Gap(low, high, r, out var n);
                    if (g < worst) { worst = g; outward = n; which = -1; }
                }
                if (!ghost)
                    for (int k = 0; k < leafCount; k++)
                    {
                        int i = leaves[k];
                        if (!Whole(i)) continue;
                        var p = Place.Panels[i];
                        Vector3 at = p.At(Open[i]);
                        if (at.y + p.High < lo.y || at.y > hi.y) continue;
                        Vector3 off = feet - at;
                        float side = Vector3.Dot(off, p.Out), along = Vector3.Dot(off, p.Way);
                        float gs = Mathf.Abs(side) - r - Panel.Thick * 0.5f, ga = Mathf.Abs(along) - r - 0.5f, g = Mathf.Max(gs, ga);
                        if (g < worst) { worst = g; which = i; outward = gs > ga ? p.Out * Mathf.Sign(side) : p.Way * Mathf.Sign(along); }
                    }
                if (outward == Vector3.zero) break;
                feet += outward * -worst;
                any = true;
                if (outward.y < -0.5f) head = true;
                if (Mathf.Abs(outward.y) < 0.6f) { wall = outward; leaf = which; }
            }
            return any;
        }

        /// <summary>There's room for a body to stand here.</summary>
        public bool Free(Vector3 feet, float tall, float r = Rules.Radius - 0.05f)
        {
            Gather(feet - new Vector3(r + 0.1f, 0f, r + 0.1f), feet + new Vector3(r + 0.1f, tall, r + 0.1f));
            Vector3 low = feet + Vector3.up * (r + 0.3f), high = feet + Vector3.up * (tall - r);
            Vector3 lo = feet + new Vector3(-r, 0.3f, -r), hi = feet + new Vector3(r, tall, r);
            if (low.y > high.y) low = high;
            for (int k = 0; k < nearCount; k++)
            {
                var s = Place.Solids[near[k]];
                if (s.Near(lo, hi) && s.Gap(low, high, r, out _) < 0f) return false;
            }
            return true;
        }

        // ------------------------------------------------------------------ things to climb

        public struct Ledge
        {
            /// <summary>The lip, where the hands go; and where the feet end up.</summary>
            public Vector3 Lip, Stand;
            /// <summary>Into the wall.</summary>
            public Vector3 In;
            public float High;
            /// <summary>How far the face of it is.</summary>
            public float Far;
        }

        /// <summary>A wall ahead, within reach, with a top no higher than most over the feet, and below whatever is overhead.</summary>
        public bool FindLedge(Vector3 feet, Vector3 way, float reach, float least, float most, out Ledge ledge)
        {
            ledge = default;
            Hit wall = default;
            bool found = false;
            for (float y = Mathf.Max(0.12f, least * 0.6f); y <= Mathf.Min(most, 2.15f) && !found; y += 0.16f)
                found = Ray(feet + Vector3.up * y, feet + Vector3.up * y + way * reach, Through.Panels, out wall) && wall.Solid != null
                        && Mathf.Abs(wall.Out.y) < 0.35f && Vector3.Dot(-wall.Out, way) > 0.55f;
            if (!found) return false;
            // From under a roof there's no getting hold of the top of it.
            if (Ray(feet + Vector3.up * 0.25f, feet + Vector3.up * (most + 0.3f), Through.Panels, out var over)) most = Mathf.Min(most, over.At.y - feet.y - 0.01f);
            Vector3 inward = Flat(-wall.Out);
            for (float d = 0.06f; d <= 0.32f; d += 0.08f)
            {
                Vector3 p = wall.At + inward * d;
                float y = Top(p.x, p.z, feet.y + most, out var up, out _, true);
                if (y < feet.y + least || up.y < 0.6f || y < wall.At.y - 0.35f) continue;
                Vector3 s = wall.At + inward * 0.42f;
                float at = Top(s.x, s.z, y + 0.5f, out _, out _);
                // A thin one: you come down behind it.
                if (at < y - 0.5f) { s = wall.At + inward * 0.12f; at = y; }
                s.y = at;
                if (!Free(s, Rules.Tall)) return false;
                ledge = new Ledge { Lip = new Vector3(wall.At.x, y, wall.At.z), Stand = s, In = inward, High = y - feet.y, Far = Mathf.Max(0f, Vector3.Dot(wall.At - feet, inward)) };
                return true;
            }
            return false;
        }

        /// <summary>A roof that sticks out overhead, whose edge can be got round: from under it, hands out and over.</summary>
        public bool FindEave(Vector3 feet, Vector3 inward, float most, out Ledge ledge)
        {
            ledge = default;
            float last = -100f;
            for (float d = 0.1f; d <= 1.65f; d += 0.1f)
            {
                Vector3 p = feet - inward * d;
                float y = Top(p.x, p.z, feet.y + most, out var up, out _);
                bool roof = y > feet.y + 1.1f && up.y > 0.6f;
                if (roof) { last = d; continue; }
                if (last < 0f) { if (d > 0.5f) return false; continue; }
                Vector3 lip = feet - inward * last, s = feet - inward * (last - 0.32f);
                lip.y = Top(lip.x, lip.z, feet.y + most);
                s.y = Top(s.x, s.z, feet.y + most + 0.4f);
                // The way round has to be clear, and so does the top.
                if (s.y < lip.y - 0.1f || !Free(s, Rules.Tall)) return false;
                Vector3 outside = feet - inward * (last + 0.5f);
                if (!Clear(feet + Vector3.up, outside + Vector3.up, Through.Lattice) || !Clear(outside + Vector3.up, new Vector3(outside.x, lip.y + 1f, outside.z), Through.Lattice)) return false;
                ledge = new Ledge { Lip = lip, Stand = s, In = inward, High = lip.y - feet.y, Far = last };
                return true;
            }
            return false;
        }

        public static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-8f ? v.normalized : Vector3.zero; }

        // ------------------------------------------------------------------ light and rooms

        public int RoomAt(Vector3 p)
        {
            for (int i = 0; i < Place.Rooms.Count; i++) if (Place.Rooms[i].Has(p)) return i;
            return -1;
        }

        /// <summary>Where the moonlight comes from.</summary>
        public static readonly Vector3 Moon = new Vector3(-0.52f, 0.72f, -0.46f).normalized;

        /// <summary>How well somebody can be made out at a spot, 0 to 1: by the moon and by whatever lamps are near.</summary>
        public float Bright(Vector3 at)
        {
            float b = Clear(at, at + Moon * 14f, Through.Lattice) ? 0.28f : 0.06f;
            for (int i = 0; i < Lit.Length; i++)
            {
                if (!Lit[i]) continue;
                var l = Place.Lamps[i];
                float d = (l.At - at).magnitude;
                if (d < l.Reach && Clear(at, l.At, Through.Lattice)) b += 1.1f * (1f - d / l.Reach);
            }
            return Mathf.Clamp01(b);
        }
    }
}
