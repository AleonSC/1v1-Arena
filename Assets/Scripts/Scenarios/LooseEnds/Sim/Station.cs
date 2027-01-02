using UnityEngine;

namespace Ends.Sim
{
    public enum Room { Galley, Node, Lab, Cargo, Cupola }

    /// <summary>What goes with what: items stick to labelled spots, plugs go in ports, bags in bays.</summary>
    public enum Kind { Item, Plug, Bag }

    /// <summary>A place where a job gets done. Out: away from the wall. Up: the way its label reads.</summary>
    public struct Slot
    {
        public Kind Kind;
        public Room Room;
        public Vector3 Pos, Out, Up;
    }

    /// <summary>
    /// The space station: four modules round a node, and a bay with a view. All of it is boxes that open into each other, and that is
    /// all anything ever bumps into. Art/LooseEnds/plan.py has the same numbers; a test compares them.
    /// x is to the right, z ahead, and there's an up only because the labels say so.
    /// </summary>
    public static class Station
    {
        public const float Half = 1.45f, Near = 1.6f, Far = 2.0f, End = 8.2f, Hatch = 0.8f, Bay = 1.1f, BayEnd = 3.2f;

        /// <summary>The rooms, then the hatches between them and the node.</summary>
        static readonly Vector3[] lows =
        {
            new Vector3(-Half, -Half, -End), new Vector3(-Near, -Half, -Near), new Vector3(-Half, -Half, Far), new Vector3(Far, -Half, -Half), new Vector3(-BayEnd, -Bay, -Bay),
            new Vector3(-Hatch, -Hatch, -Far), new Vector3(-Hatch, -Hatch, Near), new Vector3(Near, -Hatch, -Hatch), new Vector3(-Far, -Hatch, -Hatch),
        };
        static readonly Vector3[] highs =
        {
            new Vector3(Half, Half, -Far), new Vector3(Near, Half, Near), new Vector3(Half, Half, End), new Vector3(End, Half, Half), new Vector3(-Far, Bay, Bay),
            new Vector3(Hatch, Hatch, -Near), new Vector3(Hatch, Hatch, Far), new Vector3(Far, Hatch, Hatch), new Vector3(-Near, Hatch, Hatch),
        };
        public const int Rooms = 5;
        /// <summary>This near to a wall there's something to hold on to.</summary>
        public const float Grab = 1.3f;

        /// <summary>Which way a room's far end is, seen from the node.</summary>
        public static Vector3 Way(Room r) => r == Room.Galley ? Vector3.back : r == Room.Lab ? Vector3.forward : r == Room.Cargo ? Vector3.right : r == Room.Cupola ? Vector3.left : Vector3.zero;
        public static Vector3 Middle(Room r) => (lows[(int)r] + highs[(int)r]) * 0.5f;
        /// <summary>The middle of the hatch from the node to a room.</summary>
        public static Vector3 Door(Room r) => Way(r) * ((Near + Far) * 0.5f);

        public static Room In(Vector3 p)
        {
            const float door = (Near + Far) * 0.5f;
            if (p.z < -door) return Room.Galley;
            if (p.z > door) return Room.Lab;
            return p.x > door ? Room.Cargo : p.x < -door ? Room.Cupola : Room.Node;
        }

        /// <summary>Box k with something of this size taken off all round, but reaching on through where it's open.</summary>
        static void Fit(int k, float size, out Vector3 lo, out Vector3 hi)
        {
            lo = lows[k]; hi = highs[k];
            for (int i = 0; i < 3; i++)
            {
                float by = k >= Rooms && (k < Rooms + 2 ? i == 2 : i == 0) ? -size - 0.02f : size;
                Set(ref lo, i, Get(lo, i) + by); Set(ref hi, i, Get(hi, i) - by);
            }
        }

        static float Get(Vector3 v, int i) => i == 0 ? v.x : i == 1 ? v.y : v.z;
        static void Set(ref Vector3 v, int i, float to) { if (i == 0) v.x = to; else if (i == 1) v.y = to; else v.z = to; }
        static Vector3 Clamp(Vector3 p, Vector3 lo, Vector3 hi) => new Vector3(Mathf.Clamp(p.x, lo.x, hi.x), Mathf.Clamp(p.y, lo.y, hi.y), Mathf.Clamp(p.z, lo.z, hi.z));

        /// <summary>Whether something of this size has room at p.</summary>
        public static bool Free(Vector3 p, float size)
        {
            for (int k = 0; k < lows.Length; k++)
            {
                Fit(k, size, out var lo, out var hi);
                if ((Clamp(p, lo, hi) - p).sqrMagnitude < 1e-10f) return true;
            }
            return false;
        }

        /// <summary>Keeps it inside. Speed into a wall comes back, times bounce. Returns how hard it hit.</summary>
        public static float Keep(ref Vector3 p, ref Vector3 vel, float size, float bounce)
        {
            float least = float.MaxValue;
            Vector3 best = p;
            for (int k = 0; k < lows.Length; k++)
            {
                Fit(k, size, out var lo, out var hi);
                var q = Clamp(p, lo, hi);
                float far = (q - p).sqrMagnitude;
                if (far < 1e-12f) return 0f;
                if (far < least) { least = far; best = q; }
            }
            Vector3 by = best - p;
            p = best;
            float hit = 0f;
            for (int i = 0; i < 3; i++)
            {
                float b = Get(by, i), v = Get(vel, i);
                if (Mathf.Abs(b) < 1e-7f || v * b >= 0f) continue;
                hit = Mathf.Max(hit, Mathf.Abs(v));
                Set(ref vel, i, -v * bounce);
            }
            return hit;
        }

        /// <summary>How far it is from p to the nearest wall of the room it is in.</summary>
        public static float Wall(Vector3 p)
        {
            int r = (int)In(p);
            Vector3 lo = lows[r], hi = highs[r];
            float side = float.MaxValue;
            for (int i = 0; i < 3; i++) side = Mathf.Min(side, Mathf.Min(Get(p, i) - Get(lo, i), Get(hi, i) - Get(p, i)));
            return Mathf.Max(0f, side);
        }

        /// <summary>From the middle of the hatch or the room at p, whichever comes first on the way to `to`.</summary>
        public static Vector3 Next(Vector3 p, Vector3 to)
        {
            Room a = In(p), b = In(to);
            if (a == b) return to;
            if (a != Room.Node)
            {
                // Out through its hatch, and a bit into the node
                Vector3 way = Way(a), door = Door(a);
                float past = Vector3.Dot(p, way);
                Vector3 off = p - way * past;
                return past > Far + 0.45f && off.magnitude > 0.3f ? way * (Far + 0.4f) : way * (Near - 0.35f);
            }
            {
                Vector3 way = Way(b);
                float past = Vector3.Dot(p, way);
                Vector3 off = p - way * past;
                return off.magnitude > 0.3f && past < Near - 0.45f ? way * (Near - 0.4f) : way * (Far + 0.5f);
            }
        }

        // ---------------------------------------------------------------- where things go

        public const int Items = 12, Plugs = 6, Ports = 8, Bags = 6;
        public const int Things = Items + Plugs + Bags, Slots = Items + Ports + Bags;
        /// <summary>The first port, the first bay.</summary>
        public const int FirstPort = Items, FirstBay = Items + Ports;
        public const int FirstPlug = Items, FirstBag = Items + Plugs;

        public static readonly Slot[] All = Lay();
        /// <summary>Where each cable comes out of the wall: three beside each row of four ports.</summary>
        public static readonly Vector3[] Roots =
        {
            new Vector3(-0.5f, Half, -0.75f), new Vector3(0f, Half, -0.75f), new Vector3(0.5f, Half, -0.75f),
            new Vector3(-0.5f, -0.75f, End), new Vector3(0f, -0.75f, End), new Vector3(0.5f, -0.75f, End),
        };
        public static Vector3 RootOut(int plug) => plug < 3 ? Vector3.down : Vector3.back;

        static Slot[] Lay()
        {
            var all = new Slot[Slots];
            int n = 0;
            void Put(Kind kind, Room room, Vector3 at, Vector3 outward, Vector3 up) => all[n++] = new Slot { Kind = kind, Room = room, Pos = at, Out = outward, Up = up };
            const float on = Half - 0.02f; // on the wall
            // Six in the galley, six in the lab: on every wall, since there's no floor
            foreach (int s in new[] { -1, 1 })
            {
                var room = s < 0 ? Room.Galley : Room.Lab;
                Put(Kind.Item, room, new Vector3(-on, 0.50f, s * 3.2f), Vector3.right, Vector3.up);
                Put(Kind.Item, room, new Vector3(-on, -0.45f, s * 6.3f), Vector3.right, Vector3.up);
                Put(Kind.Item, room, new Vector3(on, 0.45f, s * 4.7f), Vector3.left, Vector3.up);
                Put(Kind.Item, room, new Vector3(on, -0.50f, s * 7.2f), Vector3.left, Vector3.up);
                Put(Kind.Item, room, new Vector3(0.45f, on, s * 5.6f), Vector3.down, Vector3.forward * s);
                Put(Kind.Item, room, new Vector3(-0.45f, -on, s * 4.0f), Vector3.up, Vector3.forward * s);
            }
            // Two rows of ports: on the node's ceiling and at the end of the lab
            for (int i = 0; i < 4; i++) Put(Kind.Plug, Room.Node, new Vector3(-0.75f + 0.5f * i, Half, 0.55f), Vector3.down, Vector3.forward);
            for (int i = 0; i < 4; i++) Put(Kind.Plug, Room.Lab, new Vector3(-0.75f + 0.5f * i, 0.55f, End), Vector3.back, Vector3.up);
            // Bays in both side walls of the cargo module
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 3; i++) Put(Kind.Bag, Room.Cargo, new Vector3(3.3f + 1.75f * i, 0f, s * (Half + 0.06f)), Vector3.back * s, Vector3.up);
            return all;
        }
    }
}
