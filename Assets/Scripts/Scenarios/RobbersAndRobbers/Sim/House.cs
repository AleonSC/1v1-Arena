using System.Collections.Generic;
using UnityEngine;

namespace Robbers.Sim
{
    public enum Room { Kitchen, Dining, Library, Bedroom, Gallery, Vault, Music, Living, Hall, Billiards, Outside }

    /// <summary>What there is to steal. The view has a model for each, by the same name.</summary>
    public enum Kind { Cash, Candle, Trophy, Silver, Book, Jewels, Bottle, Metronome, Egg, Teapot, Candelabra, Vase, Violin, Picture, Gold, Television, Bust, Globe, Clock, Harp, Painting, Diamond }

    /// <summary>One thing to steal, and where it belongs.</summary>
    public readonly struct Piece
    {
        public readonly Kind Kind;
        public readonly Vector2 At;
        /// <summary>How high it stands or hangs, and which way it looks. Only for the eye.</summary>
        public readonly float High, Turn;
        public readonly int Worth;
        public Piece(Kind kind, float x, float y, float high, int worth, float turn = 0f) { Kind = kind; At = new Vector2(x, y); High = high; Worth = worth; Turn = turn; }

        /// <summary>Of what fits into a sack: see Rules.Sack.</summary>
        public int Weight => Kind <= Kind.Teapot ? 1 : Kind <= Kind.Picture ? 2 : Kind == Kind.Diamond ? 2 : Kind == Kind.Gold ? 3 : 4;
        /// <summary>Too big for the sack: it is carried in both arms, one at a time.</summary>
        public bool Big => Kind >= Kind.Television && Kind != Kind.Diamond;
        public float Takes => Kind == Kind.Diamond ? 1.1f : Weight == 1 ? 0.3f : Weight == 2 ? 0.7f : 1.15f;
    }

    /// <summary>A piece of wall between two doors or corners. Along: it runs along x, at this y.</summary>
    public readonly struct Wall
    {
        public readonly bool Along;
        public readonly float At, From, To;
        public Wall(bool along, float at, float from, float to) { Along = along; At = at; From = from; To = to; }
    }

    public readonly struct Block
    {
        public readonly float X0, Y0, X1, Y1;
        /// <summary>High enough to hide behind: the light of a torch ends there.</summary>
        public readonly bool Cover;
        public Block(float x0, float y0, float x1, float y1, bool cover = false) { X0 = x0; Y0 = y0; X1 = x1; Y1 = y1; Cover = cover; }
        public static Block Mid(float x, float y, float w, float d, bool cover = false) => new Block(x - w * 0.5f, y - d * 0.5f, x + w * 0.5f, y + d * 0.5f, cover);
    }

    /// <summary>
    /// The mansion: x to the east, y to the north, metres. Art/RobbersAndRobbers/pack.py builds its models after the doors in this file, and
    /// after the mock-up's plan (Art/RobbersAndRobbers/source/house.py), which the furniture here goes by too.
    /// </summary>
    public static class House
    {
        public const float Left = -12f, Right = 12f, Front = -8f, Back = 8f;
        /// <summary>As far as anybody can walk.</summary>
        public const float West = -16.6f, East = 16.6f, South = -10.9f, North = 9f;

        static readonly float[,] rooms = { { -12, 3, -6, 8 }, { -6, 3, 0, 8 }, { 0, 3, 6, 8 }, { 6, 3, 12, 8 }, { -12, -2.5f, -3, 3 }, { -3, -2.5f, 3, 3 }, { 3, -2.5f, 12, 3 }, { -12, -8, -5, -2.5f }, { -5, -8, 3.5f, -2.5f }, { 3.5f, -8, 12, -2.5f } };
        public const int Rooms = 10;
        public static Vector2 Middle(Room r) => new Vector2((rooms[(int)r, 0] + rooms[(int)r, 2]) * 0.5f, (rooms[(int)r, 1] + rooms[(int)r, 3]) * 0.5f);
        public static Rect Size(Room r) => Rect.MinMaxRect(rooms[(int)r, 0], rooms[(int)r, 1], rooms[(int)r, 2], rooms[(int)r, 3]);
        public static Room RoomAt(Vector2 p)
        {
            for (int i = 0; i < Rooms; i++) if (p.x > rooms[i, 0] && p.x <= rooms[i, 2] && p.y > rooms[i, 1] && p.y <= rooms[i, 3]) return (Room)i;
            return Room.Outside;
        }
        static readonly string[] names = { "kitchen", "dining room", "library", "bedroom", "gallery", "vault", "music room", "living room", "hall", "billiard room", "garden" };
        public static string RoomName(Room r) => names[(int)r];
        public static bool Inside(Vector2 p) => p.x > Left && p.x < Right && p.y > Front && p.y < Back;

        /// <summary>Which way the wall runs that a door is in, where that is, and from where to where the door goes. pack.py reads these lines.</summary>
        public static readonly Wall[] Doors =
        {
            new Wall(false, -5f, -6.4f, -4.2f), // living room, hall
            new Wall(false, 3.5f, -6.2f, -4.6f), // hall, billiards
            new Wall(true, -2.5f, -10.3f, -8.7f), // living room, gallery
            new Wall(true, 3f, -10.2f, -8.6f), // gallery, kitchen
            new Wall(true, 3f, -5.3f, -3.7f), // gallery, dining room
            new Wall(false, -6f, 3.4f, 5f), // kitchen, dining room
            new Wall(false, 0f, 3.6f, 5.2f), // dining room, library
            new Wall(false, 6f, 5f, 6.6f), // library, bedroom
            new Wall(true, -2.5f, 7.6f, 9.2f), // billiards, music room
            new Wall(true, 3f, 3.8f, 5.4f), // music room, library
            new Wall(true, 3f, 8.8f, 10.4f), // music room, bedroom
            new Wall(true, -8f, -1.8f, 0.2f), // the front door
            new Wall(false, -12f, -0.6f, 1f), // the west door
            new Wall(false, 12f, -0.2f, 1.4f), // the east door
        };
        public const int FrontDoor = 11;
        /// <summary>The vault's round door, in the north wall of the hall.</summary>
        public static readonly Wall Safe = new Wall(true, -2.5f, -0.95f, 0.95f);
        public static readonly Vector2 Dial = new Vector2(0f, -3.15f);
        /// <summary>Across the way to the diamond.</summary>
        public static readonly float[] Beams = { -2.05f, -1.35f, -0.65f };
        public const float BeamHalf = 2.24f;

        /// <summary>Where each of the two starts, and brings what they have.</summary>
        public static readonly Vector2[] Cars = { new Vector2(-15f, -7.2f), new Vector2(15f, -7.2f) };
        public static readonly Vector2[] Starts = { new Vector2(-13.75f, -7.5f), new Vector2(13.75f, -7.5f) };
        /// <summary>Whoever is caught goes out by the front door, and lands here.</summary>
        public static readonly Vector2 Sill = new Vector2(-0.8f, -7.7f);
        public static readonly Vector2[] Lawn = { new Vector2(-2.9f, -10.3f), new Vector2(1.3f, -10.3f) };

        public static readonly Vector2[] Armours = { new Vector2(-2.2f, -3.05f), new Vector2(2f, -3.05f), new Vector2(-3.6f, 0.9f), new Vector2(-3.6f, -1.3f) };
        /// <summary>Where the telephone is, by room. The vault has none.</summary>
        public static readonly Vector2[] Phones = { new Vector2(-11.3f, 4.4f), new Vector2(-0.45f, 6.9f), new Vector2(3.7f, 5.1f), new Vector2(11.5f, 5.4f), new Vector2(-7.6f, -1.8f), new Vector2(-3.35f, -7.4f), new Vector2(3.5f, 2.2f), new Vector2(-6.95f, -2.9f), new Vector2(-3.35f, -7.4f), new Vector2(11.3f, -6.4f) };
        public static readonly float[] PhoneHigh = { 0.93f, 0.72f, 0.78f, 0.85f, 0.77f, 0.78f, 0.72f, 1.23f, 0.78f, 1.02f };

        /// <summary>Everything that stands in the way, apart from walls.</summary>
        public static readonly Block[] Furniture =
        {
            // Hall: the table by the wall, armour, and where a guard sleeps
            Block.Mid(-3.35f, -6.95f, 0.6f, 1.62f, true), Block.Mid(-2.2f, -3.05f, 0.62f, 0.62f), Block.Mid(2f, -3.05f, 0.62f, 0.62f), Block.Mid(2.55f, -4.55f, 0.55f, 0.55f), Block.Mid(2.75f, -6.7f, 0.45f, 0.45f),
            Block.Mid(2.8f, -7.4f, 0.5f, 0.5f), Block.Mid(-4.3f, -7.3f, 0.5f, 0.5f),
            // Living room: sofa, armchair, low table, chimney, television
            Block.Mid(-8.6f, -7.35f, 2.4f, 0.9f, true), Block.Mid(-11.2f, -5.2f, 0.8f, 0.84f, true), Block.Mid(-9.7f, -5.85f, 1.6f, 0.75f), Block.Mid(-6.6f, -2.85f, 1.9f, 0.62f), Block.Mid(-11.55f, -3.3f, 0.6f, 1f), Block.Mid(-5.7f, -7.3f, 0.5f, 0.5f), Block.Mid(-10.6f, -7.5f, 0.3f, 0.3f),
            // Billiards: the table, the bar and its stools
            Block.Mid(8f, -5.5f, 2.9f, 1.65f, true), Block.Mid(11.3f, -5.4f, 0.8f, 2.75f, true), Block.Mid(10.5f, -6.3f, 0.36f, 0.36f), Block.Mid(10.5f, -5.4f, 0.36f, 0.36f), Block.Mid(10.5f, -4.5f, 0.36f, 0.36f), Block.Mid(4.2f, -7.3f, 0.5f, 0.5f),
            // Gallery
            Block.Mid(-10.9f, 1.95f, 0.52f, 0.52f, true), Block.Mid(-7f, 1.95f, 0.52f, 0.52f, true), Block.Mid(-5.6f, -1.8f, 0.52f, 0.52f, true), Block.Mid(-11.2f, -1.7f, 0.52f, 0.52f, true), Block.Mid(-7.7f, -1.8f, 0.52f, 0.52f, true), Block.Mid(-8.7f, 0.1f, 1.5f, 0.5f), Block.Mid(-3.6f, 0.9f, 0.62f, 0.62f), Block.Mid(-3.6f, -1.3f, 0.62f, 0.62f),
            // Vault
            Block.Mid(0f, 0.6f, 0.95f, 0.95f, true), Block.Mid(-2.55f, 0.3f, 0.6f, 4.6f), Block.Mid(2.55f, 0.3f, 0.6f, 4.6f), Block.Mid(-1.5f, 2.5f, 0.8f, 0.55f), Block.Mid(1.5f, 2.5f, 0.8f, 0.55f),
            // Music room: the piano, its bench, the harp, chairs
            new Block(6.3f, -0.35f, 8.85f, 1.15f, true), Block.Mid(5.85f, 0.4f, 0.4f, 0.8f), Block.Mid(10.95f, 2.2f, 0.95f, 0.35f), Block.Mid(9.9f, -0.75f, 0.42f, 0.42f), Block.Mid(10.8f, -0.75f, 0.42f, 0.42f), Block.Mid(10.1f, -1.6f, 0.42f, 0.42f), Block.Mid(11f, -1.6f, 0.42f, 0.42f), Block.Mid(3.6f, -2f, 0.5f, 0.5f), Block.Mid(3.45f, 2.2f, 0.45f, 0.45f),
            // Kitchen: sideboards, refrigerator, the table in the middle
            new Block(-11.9f, 7.23f, -6.1f, 7.9f, true), new Block(-11.95f, 3.95f, -11.28f, 7.3f, true), Block.Mid(-6.55f, 7.35f, 0.85f, 0.9f), Block.Mid(-8.8f, 5.4f, 2.4f, 1.2f, true),
            // Dining room: the table counts with its chairs, but only the table hides anybody
            new Block(-4.45f, 4.55f, -1.55f, 6.85f), new Block(-4.65f, 5.1f, -1.35f, 6.3f, true), Block.Mid(-0.45f, 6.9f, 0.5f, 0.5f),
            // Library: shelves, ladder, desk, chair, globe
            new Block(0.25f, 7.45f, 5.75f, 7.9f), new Block(2f, 6.95f, 2.4f, 7.45f), Block.Mid(3.1f, 5.4f, 1.85f, 1f, true), Block.Mid(3f, 6.2f, 0.44f, 0.44f), Block.Mid(1f, 6.5f, 0.8f, 0.8f, true),
            // Bedroom: the bed, the chest of drawers, an armchair
            new Block(8.4f, 5.5f, 10.4f, 7.8f, true), Block.Mid(11.6f, 4.9f, 0.6f, 1.6f, true), Block.Mid(7f, 3.9f, 0.8f, 0.8f, true),
            // Garden: hedges, urns, trees in pots, and the two cars
            new Block(-12.4f, -9.4f, -2.6f, -8.6f), new Block(1f, -9.4f, 12.4f, -8.6f), new Block(-13.6f, -6.8f, -13f, -6.2f), new Block(-13.6f, -3.9f, -13f, -3.3f), new Block(-13.6f, 3.9f, -13f, 4.5f), new Block(-13.6f, 6.7f, -13f, 7.3f),
            new Block(13f, -6.8f, 13.6f, -6.2f), new Block(13f, -3.9f, 13.6f, -3.3f), new Block(13f, 3.9f, 13.6f, 4.5f), new Block(13f, 6.7f, 13.6f, 7.3f), new Block(-15.85f, -8.8f, -14.25f, -5.6f), new Block(14.25f, -8.8f, 15.85f, -5.6f),
        };

        public const int Prize = 0;
        public static readonly Piece[] Pieces =
        {
            new Piece(Kind.Diamond, 0f, 0.6f, 0.98f, 6000),
            new Piece(Kind.Gold, -1.5f, 2.45f, 0.39f, 1600), new Piece(Kind.Gold, 1.5f, 2.45f, 0.39f, 1600),
            // Hall
            new Piece(Kind.Candle, -3.35f, -6.6f, 0.78f, 250), new Piece(Kind.Clock, -4.2f, -2.85f, 0f, 2400, 180f), new Piece(Kind.Picture, -3.2f, -2.62f, 0.72f, 700, 180f), new Piece(Kind.Picture, 2.95f, -2.62f, 0.72f, 700, 180f),
            // Living room
            new Piece(Kind.Trophy, -6.2f, -2.9f, 1.23f, 600), new Piece(Kind.Cash, -9.45f, -5.8f, 0.4f, 400), new Piece(Kind.Television, -11.5f, -3.3f, 0.5f, 1500, 90f), new Piece(Kind.Cash, -9.1f, -7.2f, 0.52f, 300),
            // Gallery
            new Piece(Kind.Painting, -7.9f, 2.88f, 0.34f, 2600, 180f), new Piece(Kind.Picture, -11.2f, 2.88f, 0.55f, 800, 180f), new Piece(Kind.Picture, -6.2f, 2.88f, 0.55f, 900, 180f), new Piece(Kind.Egg, -7f, 1.95f, 0.77f, 1800), new Piece(Kind.Bust, -10.9f, 1.95f, 0.77f, 1500, 180f),
            new Piece(Kind.Vase, -5.6f, -1.8f, 0.77f, 900), new Piece(Kind.Vase, -11.2f, -1.7f, 0.77f, 900),
            // Kitchen
            new Piece(Kind.Silver, -8.2f, 5.3f, 0.89f, 750), new Piece(Kind.Teapot, -9.4f, 5.45f, 0.89f, 450), new Piece(Kind.Silver, -10.4f, 7.5f, 0.93f, 700), new Piece(Kind.Bottle, -7.6f, 7.5f, 0.93f, 400),
            // Dining room
            new Piece(Kind.Candelabra, -4.3f, 5.7f, 0.77f, 1000), new Piece(Kind.Candelabra, -1.7f, 5.7f, 0.77f, 1000), new Piece(Kind.Painting, -3f, 7.88f, 0.34f, 2300, 180f),
            // Library
            new Piece(Kind.Book, 2.55f, 5.35f, 0.78f, 900), new Piece(Kind.Globe, 0.75f, 3.7f, 0f, 1500), new Piece(Kind.Cash, 4.85f, 7.4f, 1.12f, 800), new Piece(Kind.Candle, 3.75f, 5.6f, 0.78f, 250),
            // Bedroom
            new Piece(Kind.Jewels, 11.5f, 4.55f, 0.85f, 1700), new Piece(Kind.Cash, 8.85f, 7.1f, 0.72f, 600), new Piece(Kind.Picture, 11.88f, 6.8f, 0.55f, 800, -90f),
            // Music room
            new Piece(Kind.Harp, 10.95f, 2.2f, 0f, 2400, 180f), new Piece(Kind.Violin, 9.9f, -0.75f, 0.5f, 1000), new Piece(Kind.Metronome, 6.75f, 0.2f, 0.92f, 350), new Piece(Kind.Picture, 6.6f, 2.88f, 0.55f, 800, 180f), new Piece(Kind.Trophy, 3.45f, 2.05f, 0.72f, 450),
            // Billiards
            new Piece(Kind.Trophy, 11.25f, -4.7f, 1.02f, 600), new Piece(Kind.Bottle, 11.2f, -5.5f, 1.02f, 450), new Piece(Kind.Picture, 5.6f, -2.62f, 0.6f, 800, 180f), new Piece(Kind.Picture, 10.6f, -2.62f, 0.6f, 700, 180f), new Piece(Kind.Cash, 7.2f, -5.2f, 0.75f, 400),
        };

        /// <summary>Where a guard sleeps, and the rounds of the other three.</summary>
        public static readonly Vector2 Bed = new Vector2(2.55f, -4.55f);
        public const float BedTurn = 215f;
        public static readonly Vector2[][] Rounds =
        {
            new[] { new Vector2(2.1f, -5.1f) },
            new[] { new Vector2(-7.2f, -4.6f), new Vector2(-9.5f, -3.6f), new Vector2(-9.4f, -0.9f), new Vector2(-9.4f, 3.9f), new Vector2(-10.6f, 6.4f), new Vector2(-6.7f, 4.2f), new Vector2(-5.2f, 4.0f), new Vector2(-4.5f, 2f), new Vector2(-9.4f, -0.9f), new Vector2(-9.5f, -3.6f) },
            new[] { new Vector2(8.5f, -1.6f), new Vector2(9.7f, 2f), new Vector2(9.5f, 4.4f), new Vector2(7.5f, 6f), new Vector2(5f, 6.4f), new Vector2(4.6f, 4f), new Vector2(4.6f, 1.6f), new Vector2(4.8f, -1.2f), new Vector2(8.4f, -1.6f), new Vector2(8.4f, -3.7f), new Vector2(5.4f, -6.8f), new Vector2(8.4f, -3.7f) },
            new[] { new Vector2(-0.8f, -5.4f), new Vector2(4.8f, -5.4f), new Vector2(8.4f, -3.6f), new Vector2(8.4f, -1.4f), new Vector2(9.7f, 1.7f), new Vector2(4.6f, 1.8f), new Vector2(4.6f, 4.2f), new Vector2(-0.9f, 4.3f), new Vector2(-4.5f, 3.9f), new Vector2(-4.5f, 1.4f), new Vector2(-9.5f, -1.2f), new Vector2(-9.5f, -3.6f), new Vector2(-6.4f, -5.3f) },
        };

        // ---------------------------------------------------------------- what follows from all that

        /// <summary>The walls without their doors, by themselves; the vault's door is Safe.</summary>
        public static readonly Wall[] Walls = MakeWalls();
        /// <summary>All that is solid, walls and the posts of the doors included.</summary>
        public static readonly Block[] Solid = MakeSolid();
        static readonly Block[] covers = System.Array.FindAll(Furniture, b => b.Cover);
        const float Thick = 0.13f, Post = 0.17f;

        static Wall[] MakeWalls()
        {
            var all = new List<Wall>();
            for (int axis = 0; axis < 2; axis++)
            {
                bool along = axis == 1;
                int i = along ? 1 : 0; // which of a room's numbers say where such a wall is
                var at = new SortedSet<float>();
                for (int r = 0; r < Rooms; r++) { at.Add(rooms[r, i]); at.Add(rooms[r, i + 2]); }
                foreach (float c in at)
                {
                    var cuts = new SortedSet<float>();
                    for (int r = 0; r < Rooms; r++) if (rooms[r, i] == c || rooms[r, i + 2] == c) { cuts.Add(rooms[r, 1 - i]); cuts.Add(rooms[r, 3 - i]); }
                    foreach (var d in Doors) if (d.Along == along && d.At == c) { cuts.Add(d.From); cuts.Add(d.To); }
                    if (along && c == Safe.At) { cuts.Add(Safe.From); cuts.Add(Safe.To); }
                    float last = float.NaN;
                    foreach (float v in cuts)
                    {
                        float m = (last + v) * 0.5f, a = last;
                        last = v;
                        if (float.IsNaN(a)) continue;
                        Vector2 low = along ? new Vector2(m, c - 0.1f) : new Vector2(c - 0.1f, m), high = along ? new Vector2(m, c + 0.1f) : new Vector2(c + 0.1f, m);
                        if (RoomAt(low) == RoomAt(high) || along && c == Safe.At && m > Safe.From && m < Safe.To) continue;
                        bool door = false;
                        foreach (var d in Doors) door |= d.Along == along && d.At == c && m > d.From && m < d.To;
                        if (!door) all.Add(new Wall(along, c, a, v));
                    }
                }
            }
            return all.ToArray();
        }

        static Block[] MakeSolid()
        {
            var all = new List<Block>();
            const float t = 0.13f, p = 0.17f;
            foreach (var w in Walls) all.Add(w.Along ? new Block(w.From - t, w.At - t, w.To + t, w.At + t) : new Block(w.At - t, w.From - t, w.At + t, w.To + t));
            foreach (var d in Doors) foreach (float e in new[] { d.From, d.To }) all.Add(d.Along ? Block.Mid(e, d.At, p * 2f, p * 2f) : Block.Mid(d.At, e, p * 2f, p * 2f));
            all.AddRange(Furniture);
            return all.ToArray();
        }

        /// <summary>Moves somebody this big out of everything solid.</summary>
        public static Vector2 Clear(Vector2 p, float r, bool open)
        {
            for (int round = 0; round < 3; round++)
            {
                bool any = false;
                foreach (var b in Solid) any |= Out(ref p, r, b);
                if (!open) any |= Out(ref p, r, new Block(Safe.From, Safe.At - Thick, Safe.To, Safe.At + Thick));
                if (!any) break;
            }
            return new Vector2(Mathf.Clamp(p.x, West, East), Mathf.Clamp(p.y, South, North));
        }

        static bool Out(ref Vector2 p, float r, in Block b)
        {
            if (p.x <= b.X0 - r || p.x >= b.X1 + r || p.y <= b.Y0 - r || p.y >= b.Y1 + r) return false;
            float x = Mathf.Clamp(p.x, b.X0, b.X1), y = Mathf.Clamp(p.y, b.Y0, b.Y1);
            var off = new Vector2(p.x - x, p.y - y);
            float far = off.magnitude;
            if (far >= r) return false;
            if (far > 1e-5f) { p = new Vector2(x, y) + off * (r / far); return true; }
            // Right inside: out by the nearest side
            float l = p.x - b.X0, h = b.X1 - p.x, d = p.y - b.Y0, u = b.Y1 - p.y, least = Mathf.Min(Mathf.Min(l, h), Mathf.Min(d, u));
            if (least == l) p.x = b.X0 - r; else if (least == h) p.x = b.X1 + r; else if (least == d) p.y = b.Y0 - r; else p.y = b.Y1 + r;
            return true;
        }

        public static bool Free(Vector2 p, float r, bool open)
        {
            if (p.x < West || p.x > East || p.y < South || p.y > North) return false;
            foreach (var b in Solid) if (Out(ref p, r, b)) return false;
            return open || !Out(ref p, r, new Block(Safe.From, Safe.At - Thick, Safe.To, Safe.At + Thick));
        }

        /// <summary>How far one sees from here this way before there is a wall, or, with cover, something to hide behind.</summary>
        public static float Ray(Vector2 from, Vector2 way, float far, bool cover, bool open)
        {
            foreach (var w in Walls) far = Hit(from, way, far, w, 0.12f);
            if (!open) far = Hit(from, way, far, Safe, 0f);
            if (cover) foreach (var b in covers) far = Hit(from, way, far, b);
            return far;
        }

        static float Hit(Vector2 from, Vector2 way, float far, in Wall w, float more)
        {
            float u = w.Along ? way.y : way.x, at = w.Along ? from.y : from.x;
            if (Mathf.Abs(u) < 1e-7f) return far;
            float t = (w.At - at) / u;
            if (t <= 1e-5f || t >= far) return far;
            float hit = w.Along ? from.x + way.x * t : from.y + way.y * t;
            return hit >= w.From - more && hit <= w.To + more ? t : far;
        }

        static float Hit(Vector2 from, Vector2 way, float far, in Block b)
        {
            // Whoever leans over it sees past it
            if (from.x > b.X0 - 0.05f && from.x < b.X1 + 0.05f && from.y > b.Y0 - 0.05f && from.y < b.Y1 + 0.05f) return far;
            float a = 0f, z = far;
            for (int i = 0; i < 2; i++)
            {
                float v = i == 0 ? way.x : way.y, p = i == 0 ? from.x : from.y, lo = i == 0 ? b.X0 : b.Y0, hi = i == 0 ? b.X1 : b.Y1;
                if (Mathf.Abs(v) < 1e-7f) { if (p < lo || p > hi) return far; continue; }
                float t0 = (lo - p) / v, t1 = (hi - p) / v;
                if (t0 > t1) { float s = t0; t0 = t1; t1 = s; }
                a = Mathf.Max(a, t0); z = Mathf.Min(z, t1);
            }
            return a <= z && a > 1e-5f ? Mathf.Min(far, a) : far;
        }

        /// <summary>Nothing is between these two.</summary>
        public static bool Sees(Vector2 a, Vector2 b, bool cover, bool open)
        {
            var d = b - a;
            float far = d.magnitude;
            return far < 0.01f || Ray(a, d / far, far, cover, open) >= far - 0.001f;
        }
    }
}
