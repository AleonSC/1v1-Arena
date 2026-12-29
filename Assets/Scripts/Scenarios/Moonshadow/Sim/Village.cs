using System.Collections.Generic;
using UnityEngine;

namespace Moon.Sim
{
    public enum RoofKind { Gable, Hip, Skirt }
    public enum LampKind { Floor, Hanging, Stone, Afloat }

    /// <summary>
    /// A house on a grid of one metre bays. Its walls are written out a letter per metre, west to east or south to north:
    /// P plaster, S paper that stays put, D sliding paper doors (always two together), W sliding wooden doors (likewise),
    /// L lattice window, '.' nothing. It is what both the game and the Blender script build from.
    /// </summary>
    public sealed class House
    {
        public string Name;
        public int X, Z, Wide, Deep;
        public float Floor = 0.5f, High = 2.6f;
        public string South, North, West, East;
        public readonly List<Wall> Inner = new List<Wall>();
        public RoofKind Roof;
        public float Eave = 0.9f, Pitch = 0.5f;
        /// <summary>No ceiling: the roof can be seen from below.</summary>
        public bool Lofty;
        /// <summary>The wall is this thick.</summary>
        public float Thick = 0.12f;
        /// <summary>Upstairs, standing on another house.</summary>
        public bool Upper;
        /// <summary>What it stands on: its base goes down to here.</summary>
        public float Foot;
        /// <summary>Nobody gets in: it's one block, with doors that are only drawn on.</summary>
        public bool Shut;
        /// <summary>Where stairs come up through its floor: from x, z to x, z.</summary>
        public Vector4 Hole;
        /// <summary>How far the floor sticks out as a veranda: south, north, west, east.</summary>
        public Vector4 Porch;
        /// <summary>For a skirt: how far in the walls of the floor above are.</summary>
        public float Inset = 1f;

        public float Top => Floor + High;
        public const float Door = 2f, Sheet = 0.22f, Sill = 0.8f;

        /// <summary>A wall inside: along x at depth At, or along z.</summary>
        public struct Wall { public bool AlongX; public int At, From; public string Bays; }

        public House Add(bool alongX, int at, int from, string bays) { Inner.Add(new Wall { AlongX = alongX, At = at, From = from, Bays = bays }); return this; }

        /// <summary>Half a turn round the middle of the village.</summary>
        internal void Turn()
        {
            X = -X - Wide;
            Z = -Z - Deep;
            (South, North, West, East) = (Back(North), Back(South), Back(East), Back(West));
            for (int i = 0; i < Inner.Count; i++)
            {
                var w = Inner[i];
                Inner[i] = new Wall { AlongX = w.AlongX, At = (w.AlongX ? Deep : Wide) - w.At, From = (w.AlongX ? Wide : Deep) - w.From - w.Bays.Length, Bays = Back(w.Bays) };
            }
            Porch = new Vector4(Porch.y, Porch.x, Porch.w, Porch.z);
            Hole = new Vector4(-Hole.z, -Hole.w, -Hole.x, -Hole.y);
        }

        static string Back(string s) { var c = s.ToCharArray(); System.Array.Reverse(c); return new string(c); }
    }

    /// <summary>A room is a box of air. Light from a lamp stays in it but for what comes through its walls.</summary>
    public sealed class Room
    {
        public Vector3 Min, Max;
        public int House;
        public bool Has(Vector3 p, float slack = 0f) =>
            p.x > Min.x - slack && p.x < Max.x + slack && p.z > Min.z - slack && p.z < Max.z + slack && p.y > Min.y - slack && p.y < Max.y + slack;
    }

    public sealed class Lamp
    {
        public Vector3 At;
        public LampKind Kind;
        /// <summary>The room it stands in, or -1 for out in the open.</summary>
        public int Room = -1;
        public bool Lit;
        /// <summary>How far its light gets.</summary>
        public float Reach;
    }

    /// <summary>Something that stands about. Size is its solid part; the model is made to fit.</summary>
    public struct Prop { public string Name; public Vector3 At, Size; public float Yaw; }

    /// <summary>
    /// A whole place, as it was built: nothing in here changes during a match (see World for what does). There are five, each in
    /// a file of its own, and all of the same size. x is east, y up, z north. In none of them do the two see each other at the start.
    /// </summary>
    public abstract class Village
    {
        public const float X = 28f, Z = 22f;
        public const int Count = 5;

        static readonly Village[] all = new Village[Count];
        /// <summary>The first one, which the numbers in most of the tests are about.</summary>
        public static Village Place => Of(0);
        public static Village Of(int index)
        {
            index = Mathf.Clamp(index, 0, Count - 1);
            if (all[index] != null) return all[index];
            var v = index switch { 0 => new VillageStream(), 1 => new VillageLake(), 2 => new VillageGorge(), 3 => new VillageTemple(), _ => (Village)new VillageTown() };
            v.Index = index;
            v.Make();
            v.Pair();
            return all[index] = v;
        }

        /// <summary>Which one it is. For the network: both machines build the same one.</summary>
        public int Index { get; private set; }
        public string Name { get; protected set; }
        /// <summary>How high its water stands. Far below everything: it has none.</summary>
        public float Water { get; protected set; } = -100f;
        /// <summary>From how high up it's the floor upstairs, for the light in the rooms.</summary>
        public float Storey { get; protected set; } = 3.13f;

        public readonly List<House> Houses = new List<House>();
        public readonly List<Room> Rooms = new List<Room>();
        public readonly List<Solid> Solids = new List<Solid>();
        public readonly List<Panel> Panels = new List<Panel>();
        public readonly List<Line> Lines = new List<Line>();
        public readonly List<Lamp> Lamps = new List<Lamp>();
        public readonly List<Prop> Props = new List<Prop>();

        readonly Vector3[] spawns = new Vector3[2];
        readonly float[] facings = new float[2];
        /// <summary>Where the two of them start, and which way they look.</summary>
        public Vector3 Spawn(int who) => spawns[who];
        public float Facing(int who) => facings[who];

        protected void Starts(Vector3 south, float southYaw, Vector3 north, float northYaw)
        {
            spawns[0] = south; spawns[1] = north;
            facings[0] = southYaw; facings[1] = northYaw;
        }

        protected abstract void Make();

        /// <summary>The two halves of every door.</summary>
        void Pair()
        {
            foreach (var p in Panels) for (int j = 0; j < Panels.Count; j++)
                if (p.Slides != 0 && Panels[j].Slides == -p.Slides && Panels[j].AlongX == p.AlongX && (Panels[j].Foot - p.Foot - p.Way * -p.Slides).sqrMagnitude < 0.01f) p.Pair = j;
        }

        // ------------------------------------------------------------------ the same again on the other side

        /// <summary>What f builds for the south (1), and the same half a turn round the middle for the north (-1). It always builds as if for the south.</summary>
        protected void Both(System.Action<int> f)
        {
            f(1);
            int solids = Solids.Count, panels = Panels.Count, lines = Lines.Count, lamps = Lamps.Count, props = Props.Count, houses = Houses.Count, rooms = Rooms.Count;
            f(-1);
            for (int i = solids; i < Solids.Count; i++) Solids[i] = Solids[i].HalfTurn();
            for (int i = panels; i < Panels.Count; i++) { var p = Panels[i]; p.Foot = Round(p.Foot); p.Slides = -p.Slides; }
            for (int i = lines; i < Lines.Count; i++) { var l = Lines[i]; l.A = Round(l.A); l.B = Round(l.B); }
            for (int i = lamps; i < Lamps.Count; i++) Lamps[i].At = Round(Lamps[i].At);
            for (int i = props; i < Props.Count; i++) { var p = Props[i]; p.At = Round(p.At); p.Yaw += 180f; Props[i] = p; }
            for (int i = houses; i < Houses.Count; i++) Houses[i].Turn();
            for (int i = rooms; i < Rooms.Count; i++)
            {
                var r = Rooms[i];
                (r.Min, r.Max) = (new Vector3(-r.Max.x, r.Min.y, -r.Max.z), new Vector3(-r.Min.x, r.Max.y, -r.Min.z));
            }
        }

        static Vector3 Round(Vector3 p) => new Vector3(-p.x, p.y, -p.z);

        // ------------------------------------------------------------------ building one

        protected void Build(House h)
        {
            int i = Houses.IndexOf(h);
            float x0 = h.X, z0 = h.Z, x1 = h.X + h.Wide, z1 = h.Z + h.Deep, y = h.Floor;
            if (h.Shut)
            {
                Box(x0 - h.Thick * 0.5f, h.Foot, z0 - h.Thick * 0.5f, x1 + h.Thick * 0.5f, h.Top, z1 + h.Thick * 0.5f, Stuff.Plaster);
                Roofs(h);
                return;
            }
            if (!h.Upper)
            {
                Box(x0 - h.Thick * 0.5f, h.Foot, z0 - h.Thick * 0.5f, x1 + h.Thick * 0.5f, y, z1 + h.Thick * 0.5f, Stuff.Wood);
                var p = h.Porch;
                if (p.x > 0f) Box(x0 - p.z, h.Foot, z0 - p.x, x1 + p.w, y - 0.06f, z0, Stuff.Wood);
                if (p.y > 0f) Box(x0 - p.z, h.Foot, z1, x1 + p.w, y - 0.06f, z1 + p.y, Stuff.Wood);
                if (p.z > 0f) Box(x0 - p.z, h.Foot, z0, x0, y - 0.06f, z1, Stuff.Wood);
                if (p.w > 0f) Box(x1, h.Foot, z0, x1 + p.w, y - 0.06f, z1, Stuff.Wood);
            }
            Row(h, i, h.South, true, new Vector3(x0, y, z0), h.Thick);
            Row(h, i, h.North, true, new Vector3(x0, y, z1), h.Thick);
            Row(h, i, h.West, false, new Vector3(x0, y, z0), h.Thick);
            Row(h, i, h.East, false, new Vector3(x1, y, z0), h.Thick);
            foreach (var w in h.Inner)
                Row(h, i, w.Bays, w.AlongX, w.AlongX ? new Vector3(x0 + w.From, y, z0 + w.At) : new Vector3(x0 + w.At, y, z0 + w.From), 0.1f);
            Roofs(h);
        }

        void Row(House h, int house, string bays, bool x, Vector3 at, float thick)
        {
            Vector3 way = x ? Vector3.right : Vector3.forward, side = (x ? Vector3.forward : Vector3.right) * (thick * 0.5f);
            void Piece(int from, int to, float lo, float hi, bool open = false) =>
                Solids.Add(Open(Solid.Box(at + way * from - side + Vector3.up * lo, at + way * to + side + Vector3.up * hi, open ? Stuff.Wood : Stuff.Plaster), open));
            for (int i = 0; i < bays.Length;)
            {
                int j = i;
                while (j < bays.Length && bays[j] == bays[i]) j++;
                char c = bays[i];
                if (c == 'P') Piece(i, j, 0f, h.High);
                if (c == 'L') { Piece(i, j, 0f, House.Sill); Piece(i, j, House.Sill, House.Door, true); }
                if (c == 'S' || c == 'D' || c == 'W')
                    for (int k = i; k < j; k++)
                        Panels.Add(new Panel
                        {
                            Foot = at + way * (k + 0.5f), AlongX = x, High = House.Door, House = house, Wood = c == 'W',
                            Slides = c == 'S' ? 0 : (k - i) % 2 == 0 ? -1 : 1,
                        });
                i = j;
            }
            // What is over the openings, in one piece from wall to wall.
            for (int i = 0; i < bays.Length;)
            {
                if (bays[i] == 'P') { i++; continue; }
                int j = i;
                while (j < bays.Length && bays[j] != 'P') j++;
                Piece(i, j, House.Door, h.High);
                i = j;
            }
        }

        protected void Roofs(House h)
        {
            float x0 = h.X - h.Eave, z0 = h.Z - h.Eave, x1 = h.X + h.Wide + h.Eave, z1 = h.Z + h.Deep + h.Eave;
            float eave = h.Top + House.Sheet - h.Eave * h.Pitch;
            void Sheet(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Solids.Add(Solid.Sheet(a, b, c, d, House.Sheet, Stuff.Tile));
            if (h.Roof == RoofKind.Skirt)
            {
                float run = h.Eave + h.Inset, top = eave + run * h.Pitch;
                Vector3 a = new Vector3(x0, eave, z0), b = new Vector3(x1, eave, z0), c = new Vector3(x1, eave, z1), d = new Vector3(x0, eave, z1);
                Vector3 e = new Vector3(x0 + run, top, z0 + run), f = new Vector3(x1 - run, top, z0 + run), g = new Vector3(x1 - run, top, z1 - run), i = new Vector3(x0 + run, top, z1 - run);
                Sheet(a, b, f, e); Sheet(b, c, g, f); Sheet(c, d, i, g); Sheet(d, a, e, i);
                return;
            }
            bool x = h.Wide >= h.Deep;
            float half = (x ? h.Deep : h.Wide) * 0.5f + h.Eave, ridge = eave + half * h.Pitch, inn = h.Roof == RoofKind.Hip ? half : 0f;
            Vector3 mid = new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f);
            float along = ((x ? x1 - x0 : z1 - z0) * 0.5f);
            Vector3 P(float u, float v, float y) => mid + (x ? new Vector3(u, y, v) : new Vector3(v, y, u));
            Vector3 r0 = P(-along + inn, 0f, ridge), r1 = P(along - inn, 0f, ridge);
            foreach (int s in new[] { -1, 1 })
            {
                Sheet(P(-along, s * half, eave), P(along, s * half, eave), r1, r0);
                if (inn > 0f) Sheet(P(s * along, -half, eave), P(s * along, half, eave), s < 0 ? r0 : r1, s < 0 ? r0 : r1);
                else
                {
                    // The gable: what the roof leaves open at either end.
                    float u = s * (along - h.Eave), t = h.Thick * 0.5f, low = h.Top, w = half - h.Eave, peak = ridge - House.Sheet;
                    Solids.Add(Solid.Hull(Stuff.Plaster, P(u - t, -w, low), P(u - t, w, low), P(u - t, 0f, peak), P(u + t, -w, low), P(u + t, w, low), P(u + t, 0f, peak)));
                }
            }
            if (!h.Lofty && !h.Shut) Box(h.X, h.Top - 0.02f, h.Z, h.X + h.Wide, h.Top + 0.04f, h.Z + h.Deep, Stuff.Wood);
        }

        protected House Add(House h) { Houses.Add(h); Build(h); return h; }

        /// <summary>A floor upstairs, round the hole (x0, z0 to x1, z1) that the stairs come up through; and those stairs, from their foot, up the way yaw says.</summary>
        protected void Upstairs(House up, float x0, float z0, float x1, float z1, Vector3 foot, float yaw, float run, float wide = 1.2f)
        {
            float a = up.X, b = up.Z, c = up.X + up.Wide, d = up.Z + up.Deep, y = up.Floor;
            void Part(float u0, float v0, float u1, float v1) { if (u1 - u0 > 0.05f && v1 - v0 > 0.05f) Box(u0, y - 0.2f, v0, u1, y, v1, Stuff.Wood); }
            up.Hole = new Vector4(x0, z0, x1, z1);
            Part(a, b, c, z0);
            Part(a, z1, c, d);
            Part(a, z0, x0, z1);
            Part(x1, z0, c, z1);
            Stairs(foot, yaw, wide, y - foot.y, run);
        }

        protected void Stairs(Vector3 foot, float yaw, float wide, float rise, float run)
        {
            Vector3 r = Solid.Dir(yaw + 90f) * (wide * 0.5f), way = Solid.Dir(yaw) * run + Vector3.up * rise;
            Solids.Add(Solid.Sheet(foot - r, foot + r, foot + way - r, foot + way + r, 0.3f, Stuff.Wood));
            Prop("Stairs", foot + Solid.Dir(yaw) * (run * 0.5f), new Vector3(wide, rise, run), yaw);
        }

        /// <summary>Stone steps up a bank, solid down to where they start.</summary>
        protected void Steps(Vector3 foot, float yaw, float wide, float rise, float run)
        {
            Vector3 r = Solid.Dir(yaw + 90f) * (wide * 0.5f), way = Solid.Dir(yaw) * run, up = Vector3.up * rise, down = Vector3.down * 0.4f;
            Solids.Add(Solid.Hull(Stuff.Stone, foot - r, foot + r, foot + way + up - r, foot + way + up + r, foot + way + down - r, foot + way + down + r, foot + down - r, foot + down + r));
            Prop("Steps", foot + Solid.Dir(yaw) * (run * 0.5f), new Vector3(wide, rise, run), yaw);
        }

        // ------------------------------------------------------------------ what stands about in more than one of them

        /// <summary>A plastered wall with tiles on top, which can be run along.</summary>
        protected void Fence(Vector3 a, Vector3 b, float high)
        {
            bool x = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z);
            float t = 0.16f, cap = 0.3f;
            Vector3 w = x ? new Vector3(0f, 0f, t) : new Vector3(t, 0f, 0f), c = x ? new Vector3(0f, 0f, cap) : new Vector3(cap, 0f, 0f);
            Vector3 lo = Vector3.Min(a, b), hi = Vector3.Max(a, b);
            Solids.Add(Solid.Box(lo - w, hi + w + Vector3.up * (high - 0.2f), Stuff.Plaster));
            Vector3 up = Vector3.up * (high - 0.2f), top = Vector3.up * high;
            Vector3 e = x ? new Vector3(0f, 0f, 0.13f) : new Vector3(0.13f, 0f, 0f);
            Solids.Add(Solid.Hull(Stuff.Tile, lo - c + up, hi - c + up, lo + c + up, hi + c + up, lo - e + top, hi - e + top, lo + e + top, hi + e + top));
            Thin();
            Lines.Add(new Line { A = lo + top, B = hi + top, Kind = LineKind.Rail });
            Props.Add(new Prop { Name = "Fence", At = (a + b) * 0.5f, Size = new Vector3(x ? hi.x - lo.x : hi.z - lo.z, high, t * 2f), Yaw = x ? 0f : 90f });
        }

        /// <summary>A gate that is shut: two posts, and a small roof that can be stood on.</summary>
        protected void Gate(Vector3 at, float yaw)
        {
            Prop("Gate", at, new Vector3(6f, 3.9f, 1.8f), yaw);
            foreach (int s in new[] { -1, 1 }) Block(at, yaw, s * 2.6f - 0.18f, 0f, -0.18f, s * 2.6f + 0.18f, 3.2f, 0.18f, Stuff.Wood);
            Block(at, yaw, -3f, 2.75f, -0.12f, 3f, 3.05f, 0.12f, Stuff.Wood);
            foreach (int s in new[] { -1, 1 })
                Solids.Add(Solid.Sheet(In(at, yaw, -3.3f, 3.85f, 0f), In(at, yaw, 3.3f, 3.85f, 0f), In(at, yaw, -3.3f, 3.3f, s * 1.1f), In(at, yaw, 3.3f, 3.3f, s * 1.1f), 0.2f, Stuff.Tile));
            Block(at, yaw, -2.45f, 0f, -0.08f, 2.45f, 2.75f, 0.08f, Stuff.Wood);
        }

        protected void Stall(Vector3 at, float yaw)
        {
            Prop("Stall", at, new Vector3(2.4f, 0.85f, 0.9f), yaw, Stuff.Wood);
            Vector3 f = Solid.Dir(yaw), r = Solid.Dir(yaw + 90f), b = at - f * 0.75f;
            Solids.Add(Solid.Sheet(b - r * 1.4f + Vector3.up * 2.95f, b + r * 1.4f + Vector3.up * 2.95f, b - r * 1.4f + f * 1.7f + Vector3.up * 2.7f, b + r * 1.4f + f * 1.7f + Vector3.up * 2.7f, 0.1f, Stuff.Straw));
            foreach (int s in new[] { -1, 1 }) Solids.Add(Solid.Post(b + r * (1.25f * s), 0.05f, 0.05f, 2.9f, 4, Stuff.Wood));
        }

        protected void Torii(Vector3 at, float high, float yaw = 0f)
        {
            Prop("Torii", at, new Vector3(3.4f, high, 0.3f), yaw);
            foreach (int s in new[] { -1, 1 }) Solids.Add(Solid.Post(In(at, yaw, 1.25f * s, 0f, 0f), 0.15f, 0.12f, high - 0.25f, 6, Stuff.Wood));
            Block(at, yaw, -1.95f, high - 0.28f, -0.15f, 1.95f, high, 0.15f, Stuff.Wood);
            Thin();
            Block(at, yaw, -1.5f, high - 0.85f, -0.07f, 1.5f, high - 0.65f, 0.07f, Stuff.Wood);
            Lines.Add(new Line { A = In(at, yaw, -1.8f, high, 0f), B = In(at, yaw, 1.8f, high, 0f), Kind = LineKind.Beam });
        }

        /// <summary>A lookout for fires, with a ladder up its south side.</summary>
        protected void Tower(float x, float z)
        {
            const float y = 5.4f;
            Prop("Tower", new Vector3(x, 0f, z), new Vector3(2.4f, 7.6f, 2.4f), 0f);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
                Solids.Add(Solid.Post(new Vector3(x + a * 1.05f, 0f, z + b * 1.05f), 0.12f, 0.1f, 7.3f, 4, Stuff.Wood));
            Box(x - 1.3f, y - 0.16f, z - 1.3f, x + 1.3f, y, z + 1.3f, Stuff.Wood);
            foreach (int a in new[] { -1, 1 })
            {
                Box(x + a * 1.2f - 0.05f, y, z - 1.25f, x + a * 1.2f + 0.05f, y + 0.75f, z + 1.25f, Stuff.Wood);
                Solids.Add(Solid.Sheet(new Vector3(x - 1.7f, 8f, z), new Vector3(x + 1.7f, 8f, z), new Vector3(x - 1.7f, 7.2f, z + a * 1.7f), new Vector3(x + 1.7f, 7.2f, z + a * 1.7f), 0.15f, Stuff.Straw));
            }
            // The ladder
            Solids.Add(Open(Solid.Box(new Vector3(x - 0.3f, 0f, z - 1.42f), new Vector3(x + 0.3f, y - 0.02f, z - 1.32f), Stuff.Wood), true));
        }

        protected void Toro(float x, float z, bool lit, float y = 0f)
        {
            Prop("Toro", new Vector3(x, y, z), new Vector3(0.5f, 1.5f, 0.5f), 0f, Stuff.Stone);
            Lamp(LampKind.Stone, x, y + 1.08f, z, -1, lit);
        }

        /// <summary>The top of whatever has been built at a spot so far.</summary>
        protected float On(float x, float z, float from = 24f)
        {
            float best = -100f;
            foreach (var s in Solids) if (s.Top(x, z, from, out float y, out _)) best = Mathf.Max(best, y);
            return best;
        }

        /// <summary>From one roof to another.</summary>
        protected void Line(LineKind kind, float x0, float z0, float x1, float z1, float sag, float from = 24f) =>
            Lines.Add(new Line { A = new Vector3(x0, On(x0, z0, from), z0), B = new Vector3(x1, On(x1, z1), z1), Kind = kind, Sag = sag });

        protected void Post(Vector3 foot, float top)
        {
            float high = top - foot.y;
            Solids.Add(Solid.Post(foot, 0.13f, 0.12f, high, 6, Stuff.Wood));
            Thin();
            Prop("Post", foot, new Vector3(0.26f, high, 0.26f), 0f);
            var at = new Vector3(foot.x, top, foot.z);
            Lines.Add(new Line { A = at, B = at, Kind = LineKind.Perch });
        }

        /// <summary>A trunk, and branches thick enough to run out on. How high they are is counted from its foot.</summary>
        protected void Tree(string name, Vector3 at, float high, float yaw, params float[] branches)
        {
            Solids.Add(Solid.Post(at, 0.26f, 0.13f, branches[branches.Length - 1] + 0.4f, 6, Stuff.Wood));
            Prop(name, at, new Vector3(0.5f, high, 0.5f), yaw);
            for (int i = 0; i < branches.Length; i++)
            {
                var d = Solid.Dir(yaw + i * 130f);
                float l = 2.5f - i * 0.35f;
                Lines.Add(new Line { A = at + d * 0.22f + Vector3.up * branches[i], B = at + d * l + Vector3.up * (branches[i] + 0.25f), Kind = LineKind.Branch });
            }
        }

        /// <summary>A small house for a spirit, under a roof of its own. Its front is the way yaw says.</summary>
        protected void Shrine(Vector3 at, float yaw)
        {
            Prop("Shrine", at, new Vector3(2.2f, 2.1f, 1.8f), yaw, Stuff.Wood);
            foreach (int s in new[] { -1, 1 })
                Solids.Add(Solid.Sheet(In(at, yaw, 0f, 3.05f, 1.7f), In(at, yaw, 0f, 3.05f, -1.4f), In(at, yaw, s * 1.9f, 1.9f, 1.7f), In(at, yaw, s * 1.9f, 1.9f, -1.4f), 0.2f, Stuff.Tile));
        }

        /// <summary>A beam under a roof that has no ceiling, to cross a room unseen. a and b: along its top.</summary>
        protected void Beam(Vector3 a, Vector3 b)
        {
            Vector3 way = b - a, u = way.normalized;
            Prop("Beam", (a + b) * 0.5f, new Vector3(way.magnitude, 0.26f, 0.22f), Mathf.Atan2(-way.z, way.x) * Mathf.Rad2Deg);
            var p = Props[Props.Count - 1];
            Block(p.At, p.Yaw, -p.Size.x * 0.5f, -0.26f, -0.11f, p.Size.x * 0.5f, 0f, 0.11f, Stuff.Wood);
            Thin();
            Lines.Add(new Line { A = a + u * 0.2f, B = b - u * 0.2f, Kind = LineKind.Beam });
        }

        /// <summary>As high as a room goes that has no ceiling.</summary>
        protected static float Under(House h) => h.Top + House.Sheet - h.Eave * h.Pitch + (Mathf.Min(h.Wide, h.Deep) * 0.5f + h.Eave) * h.Pitch - 0.5f;

        /// <summary>A post with a lantern on its arm, which points the way yaw says.</summary>
        protected void LampPost(Vector3 at, float yaw, float high, bool lit)
        {
            Prop("LampPost", at, new Vector3(0.16f, high, 0.75f), yaw);
            Solids.Add(Solid.Post(at, 0.08f, 0.07f, high, 6, Stuff.Wood));
            Thin();
            Vector3 l = In(at, yaw, 0f, high - 0.65f, 0.65f);
            Lamp(LampKind.Hanging, l.x, l.y, l.z, -1, lit);
        }

        /// <summary>Boards on posts, down to foot. With a lot of air under them only the boards and the posts are in the way.</summary>
        protected void Deck(float x0, float x1, float z0, float z1, float y, float foot)
        {
            bool airy = y - foot > 1.7f;
            Box(x0, airy ? y - 0.2f : foot, z0, x1, y, z1, Stuff.Wood);
            if (airy) foreach (float x in new[] { x0 + 0.15f, x1 - 0.15f }) foreach (float z in new[] { z0 + 0.15f, z1 - 0.15f }) Solids.Add(Solid.Post(new Vector3(x, foot, z), 0.13f, 0.12f, y - 0.2f - foot, 6, Stuff.Wood));
            Prop("Deck", new Vector3((x0 + x1) * 0.5f, y, (z0 + z1) * 0.5f), new Vector3(x1 - x0, y - foot, z1 - z0), 0f);
        }

        /// <summary>Something to hold on to along an edge, and to jump over.</summary>
        protected void Railing(Vector3 a, Vector3 b)
        {
            Vector3 way = b - a, side = Vector3.Cross(Vector3.up, way).normalized * 0.05f, up = Vector3.up * 0.82f;
            Solids.Add(Open(Solid.Sheet(a - side + up, a + side + up, b - side + up, b + side + up, 0.82f, Stuff.Wood), true));
            Thin();
            Prop("Railing", (a + b) * 0.5f, new Vector3(way.magnitude, 0.82f, 0.1f), Mathf.Atan2(-way.z, way.x) * Mathf.Rad2Deg);
        }

        /// <summary>A flat boat to hop across on; or with a mat roof, to hop up on.</summary>
        protected void Boat(Vector3 at, float yaw, bool cabin)
        {
            Prop(cabin ? "Barge" : "Boat", at, new Vector3(1.35f, 0.46f, 5.2f), yaw);
            Block(at, yaw, -0.62f, -0.4f, -2.2f, 0.62f, 0.2f, 2.2f, Stuff.Wood);
            foreach (int s in new[] { -1, 1 })
            {
                Block(at, yaw, s * 0.66f - 0.06f, -0.3f, -2f, s * 0.66f + 0.06f, 0.46f, 2f, Stuff.Wood);
                Thin();
            }
            if (!cabin) return;
            var arc = new Vector3[14];
            for (int i = 0; i < 7; i++)
                for (int s = 0; s < 2; s++) arc[i * 2 + s] = In(at, yaw, Mathf.Cos(Mathf.PI * i / 6f) * 0.756f, 0.5f + Mathf.Sin(Mathf.PI * i / 6f), s == 0 ? -1.1f : 1.1f);
            Solids.Add(Solid.Hull(Stuff.Straw, arc));
        }

        /// <summary>A roof on nothing but posts.</summary>
        protected void Canopy(int x, int z, int wide, int deep, float y, float eave, float pitch, RoofKind roof = RoofKind.Hip) =>
            Roofs(new House { X = x, Z = z, Wide = wide, Deep = deep, Floor = y, High = 0f, Eave = eave, Pitch = pitch, Roof = roof, Lofty = true });

        // ------------------------------------------------------------------ small tools

        /// <summary>The last thing built is only wide enough for one foot before the other.</summary>
        protected void Thin() => Solids[Solids.Count - 1].Thin = true;

        protected static Solid Open(Solid s, bool open) { s.Open = open; return s; }

        /// <summary>A place seen from something that stands at a spot, turned by yaw: x to its right, z ahead.</summary>
        protected static Vector3 In(Vector3 at, float yaw, float x, float y, float z) => at + Solid.Dir(yaw + 90f) * x + Vector3.up * y + Solid.Dir(yaw) * z;

        protected void Box(float x0, float y0, float z0, float x1, float y1, float z1, Stuff stuff) => Solids.Add(Solid.Box(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), stuff));

        /// <summary>A box in the measures of something that stands turned.</summary>
        protected void Block(Vector3 at, float yaw, float x0, float y0, float z0, float x1, float y1, float z1, Stuff stuff) => Solids.Add(Solid.Hull(stuff,
            In(at, yaw, x0, y0, z0), In(at, yaw, x1, y0, z0), In(at, yaw, x0, y1, z0), In(at, yaw, x1, y1, z0),
            In(at, yaw, x0, y0, z1), In(at, yaw, x1, y0, z1), In(at, yaw, x0, y1, z1), In(at, yaw, x1, y1, z1)));

        protected void Prop(string name, Vector3 at, Vector3 size, float yaw) => Props.Add(new Prop { Name = name, At = at, Size = size, Yaw = yaw });

        /// <summary>One that is in the way.</summary>
        protected void Prop(string name, Vector3 at, Vector3 size, float yaw, Stuff stuff)
        {
            Prop(name, at, size, yaw);
            bool round = name == "Barrel" || name == "Well" || name == "Toro" || name == "Dummy" || name == "Burner";
            Solids.Add(round ? Solid.Post(at, size.x * 0.5f, size.x * 0.5f, size.y, 8, stuff) : Solid.Turned(at, size, yaw, stuff));
        }

        protected int Room(House h, int u0, int v0, int u1, int v1, float top = 0f) => Room(Houses.IndexOf(h), u0, v0, u1, v1, top);

        protected int Room(int house, int u0, int v0, int u1, int v1, float top = 0f)
        {
            var h = Houses[house];
            Rooms.Add(new Room { House = house, Min = new Vector3(h.X + u0, h.Floor, h.Z + v0), Max = new Vector3(h.X + u1, top > 0f ? top : h.Top, h.Z + v1) });
            return Rooms.Count - 1;
        }

        protected void Lamp(LampKind kind, float x, float y, float z, int room, bool lit)
        {
            // y is where a hanging one hangs; the others stand there, and burn a little higher.
            float up = kind == LampKind.Floor ? 0.42f : 0f;
            Lamps.Add(new Lamp { Kind = kind, At = new Vector3(x, y + up, z), Room = room, Lit = lit, Reach = kind == LampKind.Stone || kind == LampKind.Afloat ? 6f : room < 0 ? 7f : 10f });
        }
    }
}
