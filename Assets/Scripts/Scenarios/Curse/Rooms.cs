using System;
using System.Collections.Generic;
using Cursed.Sim;
using UnityEngine;

namespace Cursed
{
    /// <summary>Builds the house: walls, doors, windows, lamps and all the furniture in House.Pieces.</summary>
    public static class Rooms
    {
        /// <summary>How a room is done up.</summary>
        sealed class Style
        {
            public Color Paper, Wood, Floor, Curtain, Rug;
            public Stuff Ground = Stuff.Boards;
            public float Tile = 0.5f, RugX, RugZ;
            public Vector2 RugAt;
            public bool Panels, Beams, Tiled;
        }

        static Color C(float r, float g, float b) => new Color(r, g, b);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static readonly Color Walnut = C(0.33f, 0.235f, 0.17f), Oak = C(0.48f, 0.37f, 0.265f), Black = C(0.13f, 0.10f, 0.09f), White = C(0.74f, 0.70f, 0.62f), Brass = C(0.80f, 0.60f, 0.30f), Iron = C(0.24f, 0.24f, 0.25f), Sheet = C(0.80f, 0.77f, 0.70f), Marble = C(0.80f, 0.77f, 0.72f);

        static readonly Style[] Styles =
        {
            new Style { Paper = C(0.20f, 0.34f, 0.25f), Wood = Walnut, Floor = Oak, Curtain = C(0.15f, 0.27f, 0.19f), Panels = true, Beams = true, Rug = C(0.36f, 0.15f, 0.125f), RugAt = new Vector2(-12.2f, 7.4f), RugX = 0.85f, RugZ = 1.5f },
            new Style { Paper = C(0.45f, 0.17f, 0.155f), Wood = Walnut, Floor = C(0.43f, 0.32f, 0.23f), Curtain = C(0.33f, 0.10f, 0.105f), Panels = true, Rug = C(0.22f, 0.20f, 0.36f), RugAt = new Vector2(1f, 7f), RugX = 2.9f, RugZ = 1.65f },
            new Style { Paper = C(0.58f, 0.57f, 0.46f), Wood = C(0.40f, 0.45f, 0.38f), Curtain = C(0.6f, 0.55f, 0.42f), Ground = Stuff.Tiles, Floor = C(0.66f, 0.62f, 0.50f), Tile = 0.34f, Tiled = true },
            new Style { Paper = C(0.24f, 0.33f, 0.47f), Wood = C(0.60f, 0.56f, 0.48f), Floor = Oak, Curtain = C(0.17f, 0.23f, 0.37f), Rug = C(0.30f, 0.17f, 0.34f), RugAt = new Vector2(-11.5f, 0f), RugX = 1.35f, RugZ = 1.9f },
            new Style { Paper = C(0.45f, 0.36f, 0.22f), Wood = Walnut, Floor = C(0.41f, 0.30f, 0.215f), Curtain = C(0.4f, 0.1f, 0.1f), Panels = true, Beams = true, Rug = C(0.38f, 0.14f, 0.13f), RugAt = new Vector2(-3.4f, 0.6f), RugX = 1.0f, RugZ = 2.1f },
            new Style { Paper = C(0.40f, 0.40f, 0.44f), Wood = C(0.56f, 0.54f, 0.50f), Curtain = C(0.33f, 0.33f, 0.37f), Ground = Stuff.Tiles, Floor = Marble, Tile = 0.85f },
            new Style { Paper = C(0.64f, 0.44f, 0.42f), Wood = C(0.66f, 0.62f, 0.55f), Floor = C(0.52f, 0.42f, 0.32f), Curtain = C(0.58f, 0.46f, 0.36f), Rug = C(0.35f, 0.42f, 0.44f), RugAt = new Vector2(-10f, -6.9f), RugX = 1.5f, RugZ = 1.2f },
            new Style { Paper = C(0.40f, 0.42f, 0.32f), Wood = Walnut, Curtain = C(0.3f, 0.12f, 0.10f), Ground = Stuff.Tiles, Floor = Marble, Tile = 0.62f, Panels = true, Rug = C(0.40f, 0.12f, 0.10f), RugAt = new Vector2(-0.5f, -9.0f), RugX = 0.8f, RugZ = 0.55f },
            new Style { Paper = C(0.38f, 0.27f, 0.42f), Wood = C(0.44f, 0.30f, 0.20f), Floor = C(0.42f, 0.32f, 0.235f), Curtain = C(0.29f, 0.17f, 0.31f), Rug = C(0.32f, 0.12f, 0.20f), RugAt = new Vector2(9.4f, -6.7f), RugX = 1.9f, RugZ = 1.5f },
        };

        /// <summary>One room with everything in it.</summary>
        public static Carpenter Build(int room)
        {
            var c = new Carpenter();
            var r = House.Rooms[room];
            var s = Styles[room];
            var mid = r.Middle;
            Vector2 half = (r.Max - r.Min) / 2f;

            // Floor and ceiling.
            c.Put(V(mid.x, 0f, mid.y));
            c.Use(s.Ground, s.Floor, s.Ground == Stuff.Tiles ? 0.62f : 0.5f, s.Tile);
            c.Panel(Vector3.zero, V(half.x, 0f, 0f), V(0f, 0f, half.y), Vector3.up, r.Min.x, r.Min.y, r.Max.x, r.Max.y);
            c.Use(Stuff.Plaster, C(0.56f, 0.52f, 0.45f), 0.05f);
            if (room == (int)Place.Hall)
            {
                // The stairs go up through it.
                Vector2 a = new Vector2(0.45f, -0.95f) - mid, b = new Vector2(2.75f, 0.95f) - mid;
                Lid(c, -half.x, a.x, -half.y, half.y); Lid(c, b.x, half.x, -half.y, half.y);
                Lid(c, a.x, b.x, -half.y, a.y); Lid(c, a.x, b.x, b.y, half.y);
                c.Use(Stuff.Wallpaper, s.Paper, 0.1f);
                float up = House.Tall + 0.9f;
                c.Panel(V((a.x + b.x) / 2f, up, a.y), V((b.x - a.x) / 2f, 0f, 0f), V(0f, 0.9f, 0f), Vector3.forward);
                c.Panel(V((a.x + b.x) / 2f, up, b.y), V((b.x - a.x) / 2f, 0f, 0f), V(0f, 0.9f, 0f), Vector3.back);
                c.Panel(V(a.x, up, (a.y + b.y) / 2f), V(0f, 0f, (b.y - a.y) / 2f), V(0f, 0.9f, 0f), Vector3.right);
                c.Panel(V(b.x, up, (a.y + b.y) / 2f), V(0f, 0f, (b.y - a.y) / 2f), V(0f, 0.9f, 0f), Vector3.left);
                c.Use(Stuff.Plain, C(0.02f, 0.02f, 0.02f), 0f);
                c.Panel(V((a.x + b.x) / 2f, House.Tall + 1.8f, (a.y + b.y) / 2f), V((b.x - a.x) / 2f, 0f, 0f), V(0f, 0f, (b.y - a.y) / 2f), Vector3.down);
            }
            else Lid(c, -half.x, half.x, -half.y, half.y);
            if (s.Beams)
            {
                c.Use(Stuff.Wood, Make(s.Wood, 0.75f), 0.25f);
                bool x = half.x > half.y;
                int n = Mathf.RoundToInt((x ? half.x : half.y) / 0.9f);
                for (int i = 1; i < n; i++)
                {
                    float at = ((float)i / n * 2f - 1f) * (x ? half.x : half.y);
                    if (room == (int)Place.Hall && at + mid.x > 0.3f && at + mid.x < 2.9f) continue;
                    c.Box(x ? V(at, House.Tall - 0.07f, 0f) : V(0f, House.Tall - 0.07f, at), x ? V(0.13f, 0.16f, half.y * 2f) : V(half.x * 2f, 0.16f, 0.13f), 0.012f);
                }
            }
            if (s.RugX > 0f)
            {
                c.Put(V(s.RugAt.x, 0.012f, s.RugAt.y));
                c.Use(Stuff.Rug, s.Rug, s.RugZ / 4f, s.RugX);
                c.Panel(Vector3.zero, V(s.RugX, 0f, 0f), V(0f, 0f, s.RugZ), Vector3.up, -s.RugX, -s.RugZ, s.RugX, s.RugZ);
            }

            for (int side = 0; side < 4; side++) Wall(c, room, side, r, s);
            if (room == (int)Place.Hall)
            {
                c.Place = Pose.None;
                foreach (var d in House.Doors) Frame(c, d);
            }
            for (int i = 0; i < House.Pieces.Length; i++)
            {
                var p = House.Pieces[i];
                if (House.RoomAt(p.At) != room) continue;
                c.Put(V(p.At.x, 0f, p.At.y), p.Turn * 90f);
                Furnish(c, p, i, s);
            }
            for (int i = 0; i < House.Lamps.Length; i++) if ((int)House.Lamps[i].Room == room) Light(c, i);
            Clutter(c, (Place)room);
            return c;
        }

        static Color Make(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k);
        static void Lid(Carpenter c, float x0, float x1, float z0, float z1) =>
            c.Panel(V((x0 + x1) / 2f, House.Tall, (z0 + z1) / 2f), V((x1 - x0) / 2f, 0f, 0f), V(0f, 0f, (z1 - z0) / 2f), Vector3.down, x0, z0, x1, z1);

        // ---------------------------------------------------------------- walls

        struct Hole { public float At, Half, Low, High; public bool Door; }

        const float Skirt = 0.2f, Panel = 0.88f, Crown = 0.17f;

        /// <summary>Everything on the inside of one wall. Side: 0 north, 1 east, 2 south, 3 west.</summary>
        static void Wall(Carpenter c, int room, int side, Room r, Style s)
        {
            // x runs along the wall, z into the room.
            bool x = side % 2 == 0;
            float line = side == 0 ? r.Max.y : side == 1 ? r.Max.x : side == 2 ? r.Min.y : r.Min.x, inward = side < 2 ? -1f : 1f;
            float from = x ? r.Min.x : r.Min.y, to = x ? r.Max.x : r.Max.y;
            line += inward * House.WallHalf; from += House.WallHalf; to -= House.WallHalf;
            c.Place = x ? new Pose { At = V(0f, 0f, line), X = Vector3.right, Y = Vector3.up, Z = V(0f, 0f, inward) } : new Pose { At = V(line, 0f, 0f), X = Vector3.forward, Y = Vector3.up, Z = V(inward, 0f, 0f) };

            var holes = new List<Hole>();
            foreach (var d in House.Doors)
                if (d.Across != x && Mathf.Abs((x ? d.At.y : d.At.x) - line) < 0.2f && (x ? d.At.x : d.At.y) > from && (x ? d.At.x : d.At.y) < to)
                    holes.Add(new Hole { At = x ? d.At.x : d.At.y, Half = House.DoorHalf, High = House.DoorTall, Door = true });
            bool outside = Mathf.Abs(line) > (x ? House.North : House.East) - 0.2f;
            if (outside)
                foreach (var w in House.Windows)
                    if (w.Wall == side && w.Along > from && w.Along < to) holes.Add(new Hole { At = w.Along, Half = House.WindowHalf, Low = House.WindowLow, High = House.WindowHigh });
            holes.Sort((a, b) => a.At.CompareTo(b.At));

            float low = s.Panels ? Panel : Skirt, top = House.Tall - Crown;
            float start = from;
            c.Use(Stuff.Wallpaper, s.Paper, 0.12f);
            for (int i = 0; i <= holes.Count; i++)
            {
                float end = i < holes.Count ? holes[i].At - holes[i].Half : to;
                Paper(c, s, start, end, low, top);
                if (i == holes.Count) break;
                var h = holes[i];
                Paper(c, s, end, h.At + h.Half, h.High, top);
                if (!h.Door) Paper(c, s, end, h.At + h.Half, low, h.Low);
                start = h.At + h.Half;
            }

            // The woodwork along the bottom stops for doors, and only for them.
            start = from;
            for (int i = 0; i <= holes.Count; i++)
            {
                if (i < holes.Count && !holes[i].Door) continue;
                float end = i < holes.Count ? holes[i].At - holes[i].Half - 0.1f : to;
                if (end - start > 0.05f) Woodwork(c, s, start, end);
                if (i < holes.Count) start = holes[i].At + holes[i].Half + 0.1f;
            }
            c.Use(Stuff.Wood, s.Wood, 0.35f);
            float w2 = (from + to) / 2f, len = to - from;
            c.Box(V(w2, House.Tall - 0.035f, 0.06f), V(len, 0.07f, 0.12f), 0.015f);
            c.Box(V(w2, House.Tall - 0.105f, 0.035f), V(len, 0.08f, 0.07f), 0.02f);
            c.Box(V(w2, House.Tall - 0.16f, 0.015f), V(len, 0.035f, 0.035f), 0.01f);

            foreach (var h in holes) if (!h.Door) Window(c, s, h, room);
            Hang(c, room, side, from, to, holes);
        }

        static void Paper(Carpenter c, Style s, float x0, float x1, float y0, float y1)
        {
            if (x1 - x0 < 0.01f || y1 - y0 < 0.01f) return;
            c.Use(Stuff.Wallpaper, s.Paper, 0.12f);
            if (s.Tiled && y0 < 1.6f)
            {
                // White tiles up to shoulder height.
                float m = Mathf.Min(y1, 1.62f);
                c.Use(Stuff.Tiles, C(0.62f, 0.62f, 0.56f), 0.75f, -0.155f);
                c.Panel(V((x0 + x1) / 2f, (y0 + m) / 2f, 0f), V((x1 - x0) / 2f, 0f, 0f), V(0f, (m - y0) / 2f, 0f), Vector3.forward, x0, y0, x1, m);
                if (y1 <= m) return;
                c.Use(Stuff.Wood, s.Wood, 0.4f);
                c.Box(V((x0 + x1) / 2f, m, 0.015f), V(x1 - x0, 0.05f, 0.03f), 0.01f);
                y0 = m;
                c.Use(Stuff.Wallpaper, s.Paper, 0.12f);
            }
            c.Panel(V((x0 + x1) / 2f, (y0 + y1) / 2f, 0f), V((x1 - x0) / 2f, 0f, 0f), V(0f, (y1 - y0) / 2f, 0f), Vector3.forward, x0, y0, x1, y1);
        }

        static void Woodwork(Carpenter c, Style s, float x0, float x1)
        {
            float mid = (x0 + x1) / 2f, len = x1 - x0;
            c.Use(Stuff.Wood, s.Wood, 0.4f);
            c.Box(V(mid, Skirt / 2f, 0.012f), V(len, Skirt, 0.034f), 0.008f);
            c.Box(V(mid, 0.02f, 0.03f), V(len, 0.04f, 0.03f), 0.012f);
            if (!s.Panels) return;
            c.Panel(V(mid, (Skirt + Panel) / 2f, 0.006f), V(len / 2f, 0f, 0f), V(0f, (Panel - Skirt) / 2f, 0f), Vector3.forward, 0f, 0f, len, Panel - Skirt);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.62f));
            float step = len / n;
            for (int i = 0; i < n; i++)
            {
                float at = x0 + (i + 0.5f) * step;
                c.Box(V(at, 0.54f, 0.012f), V(step - 0.16f, 0.46f, 0.03f), 0.012f);
                c.Box(V(at - step / 2f, 0.54f, 0.012f), V(0.07f, 0.68f, 0.026f), 0.006f);
            }
            c.Box(V(x1, 0.54f, 0.012f), V(0.07f, 0.68f, 0.026f), 0.006f);
            c.Box(V(mid, Panel - 0.01f, 0.025f), V(len, 0.05f, 0.05f), 0.014f);
            c.Box(V(mid, Panel - 0.055f, 0.014f), V(len, 0.035f, 0.03f), 0.008f);
        }

        static void Window(Carpenter c, Style s, Hole h, int room)
        {
            float x0 = h.At - h.Half, x1 = h.At + h.Half, mid = (h.Low + h.High) / 2f, tall = (h.High - h.Low) / 2f;
            var place = c.Place;
            c.Use(Stuff.Window, White, 0.8f);
            c.Panel(V(h.At, mid, -0.17f), V(h.Half, 0f, 0f), V(0f, tall, 0f), Vector3.forward, -h.Half, 0f, h.Half, tall * 2f);
            c.Use(Stuff.Wood, s.Wood, 0.35f);
            // The sides of the hole, then the bars. CurseMoonlight draws the same ones on the floor.
            c.Panel(V(x0, mid, -0.08f), V(0f, 0f, 0.1f), V(0f, tall, 0f), Vector3.right);
            c.Panel(V(x1, mid, -0.08f), V(0f, 0f, 0.1f), V(0f, tall, 0f), Vector3.left);
            c.Panel(V(h.At, h.High, -0.08f), V(h.Half, 0f, 0f), V(0f, 0f, 0.1f), Vector3.down);
            c.Panel(V(h.At, h.Low, -0.08f), V(h.Half, 0f, 0f), V(0f, 0f, 0.1f), Vector3.up);
            for (int i = 0; i <= 2; i++) c.Box(V(Mathf.Lerp(x0, x1, i / 2f), mid, -0.14f), V(0.05f, tall * 2f, 0.045f), 0.008f);
            for (int i = 0; i <= 3; i++) c.Box(V(h.At, Mathf.Lerp(h.Low, h.High, i / 3f), -0.14f), V(h.Half * 2f, 0.045f, 0.04f), 0.008f);
            for (int side = -1; side <= 1; side += 2) c.Box(V(h.At + side * (h.Half + 0.05f), mid + 0.02f, 0.012f), V(0.1f, tall * 2f + 0.16f, 0.035f), 0.01f);
            c.Box(V(h.At, h.High + 0.07f, 0.016f), V(h.Half * 2f + 0.26f, 0.12f, 0.05f), 0.014f);
            c.Box(V(h.At, h.Low - 0.02f, 0.05f), V(h.Half * 2f + 0.28f, 0.045f, 0.13f), 0.014f);
            // Curtains, half drawn and not the same on both sides.
            if (room == (int)Place.Kitchen) return;
            c.Use(Stuff.Metal, Brass, 0.55f);
            c.Bar(V(x0 - 0.42f, h.High + 0.26f, 0.1f), V(x1 + 0.42f, h.High + 0.26f, 0.1f), 0.014f);
            for (int k = -1; k <= 1; k += 2) c.Ball(V(h.At + k * (h.Half + 0.45f), h.High + 0.26f, 0.1f), V(0.03f, 0.03f, 0.03f), 8, 6);
            for (int side = -1; side <= 1; side += 2)
            {
                float seed = h.At * 3.1f + side + room, wide = 0.36f + 0.18f * Carpenter.Odd(seed, 1f), foot = 0.03f + 0.05f * Carpenter.Odd(seed, 2f), at = h.At + side * (h.Half + 0.36f - wide / 2f), hang = h.High + 0.25f;
                int folds = 5;
                c.Use(Stuff.Cloth, s.Curtain, 0f, 0.25f);
                c.Skin(folds * 6, 10, false, (u, v) =>
                {
                    float y = Mathf.Lerp(foot + 0.02f * Mathf.Sin(u * 17f + seed), hang, v), pinch = 1f - 0.2f * Mathf.Exp(-Mathf.Pow((v - 0.42f) * 5f, 2f));
                    float fold = Mathf.Sin(u * folds * Mathf.PI * 2f + seed + 0.6f * Mathf.Sin(v * 5f + seed)) * Mathf.Lerp(0.055f, 0.022f, v * v);
                    return V(at + (u - 0.5f) * wide * pinch + 0.01f * Mathf.Sin(v * 9f + u * 4f), y, 0.105f + fold);
                }, null, wide * 2f, hang, both: true);
            }
            c.Place = place;
        }

        /// <summary>The lining of a doorway and the boards round it, on both sides.</summary>
        static void Frame(Carpenter c, Doorway d)
        {
            c.Place = d.Across ? new Pose { At = V(d.At.x, 0f, d.At.y), X = Vector3.forward, Y = Vector3.up, Z = Vector3.right } : new Pose { At = V(d.At.x, 0f, d.At.y), X = Vector3.right, Y = Vector3.up, Z = Vector3.forward };
            c.Use(Stuff.Wood, Walnut, 0.42f);
            float w = House.DoorHalf, h = House.DoorTall;
            for (int k = -1; k <= 1; k += 2)
            {
                c.Box(V(k * (w + 0.012f), h / 2f, 0f), V(0.03f, h, 0.25f), 0.004f);
                for (int z = -1; z <= 1; z += 2)
                {
                    c.Box(V(k * (w + 0.055f), h / 2f + 0.03f, z * 0.133f), V(0.12f, h + 0.06f, 0.035f), 0.01f);
                    c.Box(V(k * (w + 0.055f), 0.12f, z * 0.14f), V(0.14f, 0.24f, 0.045f), 0.01f);
                }
            }
            c.Box(V(0f, h + 0.012f, 0f), V(w * 2f, 0.03f, 0.25f), 0.004f);
            for (int z = -1; z <= 1; z += 2)
            {
                c.Box(V(0f, h + 0.07f, z * 0.135f), V(w * 2f + 0.26f, 0.13f, 0.04f), 0.012f);
                c.Box(V(0f, h + 0.15f, z * 0.145f), V(w * 2f + 0.34f, 0.04f, 0.07f), 0.012f);
            }
            c.Box(V(0f, 0.006f, 0f), V(w * 2f, 0.018f, 0.26f), 0.006f);
        }

        /// <summary>Pictures wherever a wall has room for one.</summary>
        static void Hang(Carpenter c, int room, int side, float from, float to, List<Hole> holes)
        {
            if (room == (int)Place.Kitchen) return;
            float every = room == (int)Place.Gallery ? 1.25f : 2.1f;
            int n = Mathf.FloorToInt((to - from) / every);
            for (int i = 0; i < n; i++)
            {
                float at = from + (to - from) * (i + 0.5f) / n, seed = room * 31 + side * 7 + i, w = 0.24f + 0.13f * Carpenter.Odd(seed, 1f), h = w * 1.3f, y = 1.72f + 0.12f * Carpenter.Odd(seed, 2f);
                float which = Carpenter.Odd(seed, 3f);
                if (which > 0.8f) (w, h) = (h, w);
                bool free = Carpenter.Odd(seed, 4f) < 0.8f;
                foreach (var o in holes) free &= Mathf.Abs(o.At - at) > o.Half + w + (o.Door ? 0.22f : 0.45f);
                var spot = c.Place.Out(V(at, 0f, 0.3f));
                foreach (var p in House.Solids) free &= p.High < 1.35f || !(Mathf.Abs(p.At.x - spot.x) < p.Half.x + w + 0.25f && Mathf.Abs(p.At.y - spot.z) < p.Half.y + w + 0.25f);
                foreach (var l in House.Lamps) free &= (new Vector2(l.At.x, l.At.z) - new Vector2(spot.x, spot.z)).magnitude > w + 0.45f;
                if (!free) continue;
                var wall = c.Place;
                c.Place = wall.On(Pose.Turn(V(at, y, 0.03f), -2.5f, 0f, (Carpenter.Odd(seed, 5f) - 0.5f) * 7f));
                c.Use(Stuff.Portrait, White, 0.25f, which);
                // Some walls run the other way round.
                bool flip = Vector3.Dot(Vector3.Cross(wall.Y, wall.Z), wall.X) > 0f;
                c.Panel(V(0f, 0f, 0.012f), V(w, 0f, 0f), V(0f, h, 0f), Vector3.forward, flip ? 1f : 0f, 0f, flip ? 0f : 1f, 1f);
                c.Use(Stuff.Metal, C(0.52f, 0.37f, 0.16f), 0.4f);
                for (int k = -1; k <= 1; k += 2)
                {
                    c.Box(V(k * (w + 0.02f), 0f, 0.015f), V(0.055f, h * 2f + 0.09f, 0.045f), 0.014f);
                    c.Box(V(0f, k * (h + 0.02f), 0.015f), V(w * 2f + 0.09f, 0.055f, 0.045f), 0.014f);
                }
                c.Place = wall;
            }
        }

        // ---------------------------------------------------------------- doors

        /// <summary>A door's leaf. Its hinge is at the origin and it reaches along x.</summary>
        public static Carpenter Leaf()
        {
            var c = new Carpenter();
            float w = House.DoorHalf - 0.04f, h = House.DoorTall - 0.03f;
            c.Use(Stuff.Wood, Make(Walnut, 0.92f), 0.42f);
            c.Box(V(w / 2f, h / 2f + 0.012f, 0f), V(w, h, 0.034f), 0.004f);
            foreach (float x in new[] { 0.055f, w - 0.055f }) c.Box(V(x, h / 2f + 0.012f, 0f), V(0.11f, h, 0.05f), 0.006f);
            foreach (var (y, tall) in new[] { (0.13f, 0.24f), (0.98f, 0.16f), (h - 0.06f, 0.13f) }) c.Box(V(w / 2f, y, 0f), V(w - 0.2f, tall, 0.05f), 0.006f);
            foreach (var (y, tall) in new[] { (0.575f, 0.5f), (1.62f, 0.98f) })
                for (int z = -1; z <= 1; z += 2) c.Box(V(w / 2f, y, z * 0.016f), V(w - 0.32f, tall, 0.024f), 0.012f);
            c.Use(Stuff.Metal, Brass, 0.6f);
            for (int z = -1; z <= 1; z += 2)
            {
                c.Box(V(w - 0.055f, 1.0f, z * 0.028f), V(0.05f, 0.19f, 0.008f), 0.003f);
                c.Bar(V(w - 0.055f, 1.02f, z * 0.03f), V(w - 0.055f, 1.02f, z * 0.07f), 0.011f);
                c.Ball(V(w - 0.055f, 1.02f, z * 0.085f), V(0.03f, 0.03f, 0.024f), 10, 7);
            }
            return c;
        }

        // ---------------------------------------------------------------- lamps

        static void Flame(Carpenter c, Vector3 at, float tall, float which)
        {
            c.Use(Stuff.Flame, White, 0f, which);
            float r = tall * 0.19f;
            c.Skin(8, 8, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, wide = r * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.62f)), 0.9f);
                return at + V(Mathf.Cos(a) * wide, v * tall, Mathf.Sin(a) * wide);
            });
        }

        static void Candle(Carpenter c, Vector3 at, float tall, float radius, int lamp)
        {
            c.Use(Stuff.Glow, C(0.62f, 0.52f, 0.36f), 0.3f, lamp);
            c.Lathe(at, 8, radius, 0f, radius * 0.96f, tall * 0.8f, radius * 1.04f, tall * 0.97f, radius * 0.5f, tall, 0.001f, tall - 0.003f);
            c.Use(Stuff.Plain, C(0.02f, 0.02f, 0.02f), 0f);
            c.Bar(at + V(0f, tall, 0f), at + V(0f, tall + 0.012f, 0f), 0.0015f, 4);
            Flame(c, at + V(0f, tall + 0.004f, 0f), 0.062f, 2f + lamp);
        }

        static void Light(Carpenter c, int i)
        {
            var l = House.Lamps[i];
            var at = l.At;
            c.Place = Pose.None;
            switch (l.Kind)
            {
                case LampKind.Chandelier:
                    c.Use(Stuff.Metal, C(0.42f, 0.31f, 0.16f), 0.5f);
                    c.Bar(at + V(0f, 0.02f, 0f), V(at.x, House.Tall, at.z), 0.012f, 6);
                    c.Lathe(at, 12, 0.001f, -0.24f, 0.03f, -0.21f, 0.02f, -0.17f, 0.06f, -0.12f, 0.035f, -0.04f, 0.05f, 0.02f, 0.015f, 0.09f);
                    c.Lathe(V(at.x, House.Tall - 0.05f, at.z), 12, 0.02f, 0f, 0.07f, 0.03f, 0.08f, 0.05f);
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI / 4f + 0.2f;
                        Vector3 o = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), tip = at + o * 0.46f + V(0f, 0.01f, 0f);
                        c.Use(Stuff.Metal, C(0.42f, 0.31f, 0.16f), 0.5f);
                        c.Bend(new[] { at + V(0f, -0.08f, 0f), at + o * 0.2f + V(0f, -0.17f, 0f), at + o * 0.42f + V(0f, -0.1f, 0f), tip }, new[] { 0.013f, 0.011f, 0.01f, 0.009f }, 6);
                        c.Lathe(tip, 10, 0.01f, 0f, 0.04f, 0.012f, 0.042f, 0.016f, 0.016f, 0.016f);
                        Candle(c, tip + V(0f, 0.014f, 0f), 0.07f + 0.05f * Carpenter.Odd(k, i), 0.012f, i);
                        // Glass drops.
                        c.Use(Stuff.Metal, C(0.8f, 0.85f, 0.9f), 0.85f);
                        c.Ball(tip + V(0f, -0.06f, 0f), V(0.009f, 0.026f, 0.009f), 6, 5);
                    }
                    break;
                case LampKind.Hanging:
                    c.Use(Stuff.Metal, Iron, 0.5f);
                    c.Bar(at + V(0f, 0.2f, 0f), V(at.x, House.Tall, at.z), 0.008f, 6);
                    c.Lathe(at, 16, 0.24f, 0.02f, 0.245f, 0.025f, 0.2f, 0.08f, 0.09f, 0.14f, 0.05f, 0.16f, 0.045f, 0.22f, 0.01f, 0.23f);
                    c.Use(Stuff.Glow, C(0.95f, 0.85f, 0.62f), 0.7f, i);
                    c.Lathe(at, 14, 0.001f, -0.13f, 0.05f, -0.12f, 0.1f, -0.06f, 0.11f, 0f, 0.085f, 0.05f, 0.05f, 0.09f);
                    break;
                case LampKind.Table:
                case LampKind.Standing:
                    float foot = l.Kind == LampKind.Standing ? 0f : at.y - 0.42f;
                    c.Use(Stuff.Metal, Brass, 0.5f);
                    c.Lathe(V(at.x, foot, at.z), 14, 0.12f, 0f, 0.12f, 0.015f, 0.1f, 0.03f, 0.03f, 0.05f, 0.022f, 0.1f, l.Kind == LampKind.Standing ? 0.016f : 0.045f, (at.y - foot) * 0.45f, 0.016f, (at.y - foot) * 0.75f, 0.012f, at.y - foot + 0.1f);
                    c.Use(Stuff.Glow, l.Room == Place.Nursery ? C(0.95f, 0.6f, 0.5f) : C(0.9f, 0.7f, 0.42f), 0.1f, i);
                    float wide = l.Kind == LampKind.Standing ? 0.23f : 0.15f;
                    c.Skin(30, 5, true, (u, v) =>
                    {
                        float a = u * Mathf.PI * 2f, r = Mathf.Lerp(wide, wide * 0.55f, Mathf.Pow(v, 0.8f)) * (1f + 0.025f * Mathf.Sin(a * 15f));
                        return V(at.x + Mathf.Cos(a) * r, at.y - 0.1f + v * 0.24f, at.z + Mathf.Sin(a) * r);
                    }, null, 1f, 1f, both: true);
                    break;
                case LampKind.Sconce:
                    // Out from the nearest wall.
                    var room = House.Rooms[(int)l.Room];
                    float w = at.x - room.Min.x, e = room.Max.x - at.x, s = at.z - room.Min.y, n = room.Max.y - at.z, least = Mathf.Min(Mathf.Min(w, e), Mathf.Min(s, n));
                    var way = least == w ? Vector3.left : least == e ? Vector3.right : least == s ? Vector3.back : Vector3.forward;
                    var back = at + way * (least - House.WallHalf - 0.005f) + V(0f, -0.14f, 0f);
                    var across = Vector3.Cross(Vector3.up, way);
                    c.Use(Stuff.Metal, C(0.5f, 0.37f, 0.18f), 0.55f);
                    c.Tube(new[] { back + V(0f, -0.14f, 0f), back, back + V(0f, 0.14f, 0f) }, new[] { 0.02f, 0.05f, 0.02f }, 10, 0.35f, way);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        var tip = at + across * k * 0.11f + V(0f, -0.13f, 0f);
                        c.Use(Stuff.Metal, C(0.5f, 0.37f, 0.18f), 0.55f);
                        c.Bend(new[] { back, back - way * 0.06f + across * k * 0.05f + V(0f, -0.08f, 0f), tip + V(0f, -0.06f, 0f), tip }, new[] { 0.01f, 0.009f, 0.008f, 0.008f }, 6);
                        c.Lathe(tip, 10, 0.008f, 0f, 0.036f, 0.01f, 0.038f, 0.014f, 0.014f, 0.014f);
                        Candle(c, tip + V(0f, 0.012f, 0f), 0.09f + 0.04f * Carpenter.Odd(i, k + 3f), 0.012f, i);
                    }
                    break;
                case LampKind.Fire:
                    var hearth = V(-13.56f, 0.1f, at.z);
                    for (int k = 0; k < 5; k++)
                    {
                        c.Use(Stuff.Wood, C(0.10f, 0.07f, 0.05f), 0.05f);
                        float z = (k - 2) * 0.03f;
                        c.Bar(hearth + V(0.04f - 0.05f * (k % 2), 0.04f + 0.035f * k, -0.24f + z), hearth + V(-0.04f + 0.05f * (k % 2), 0.05f + 0.03f * k, 0.24f + z), 0.042f, 7, 0.036f);
                    }
                    for (int k = 0; k < 9; k++) Flame(c, hearth + V(0.05f * (Carpenter.Odd(k, 1f) - 0.3f), 0.1f + 0.05f * Carpenter.Odd(k, 2f), (k - 4) * 0.052f), 0.16f + 0.24f * Carpenter.Odd(k, 3f) * (1f - Mathf.Abs(k - 4) * 0.14f), 2f + i);
                    break;
            }
        }

        // ---------------------------------------------------------------- furniture. Backs to +z, fronts to -z.

        static void Furnish(Carpenter c, Piece p, int number, Style s)
        {
            float w = p.Half.x, d = p.Half.y, h = p.High;
            void Wood(Color k, float gloss = 0.45f) => c.Use(Stuff.Wood, k, gloss);
            void Knob(float x, float y, float z) { c.Use(Stuff.Metal, Brass, 0.55f); c.Ball(V(x, y, z), V(0.017f, 0.017f, 0.02f), 8, 6); }
            void Turned(float x, float z, float tall, float r) => c.Lathe(V(x, 0f, z), 10, r * 0.55f, 0f, r * 0.75f, tall * 0.05f, r * 0.55f, tall * 0.12f, r, tall * 0.45f, r * 0.6f, tall * 0.7f, r * 0.95f, tall * 0.78f, r * 0.95f, tall);
            void Drawer(float x, float y, float wide, float tall, Color k) { Wood(k); c.Box(V(x, y, -d - 0.004f), V(wide, tall, 0.022f), 0.008f); Knob(x, y, -d - 0.03f); }

            switch (p.Kind)
            {
                case Thing.Shelf:
                {
                    Wood(Walnut);
                    bool island = Mathf.Abs(p.At.x) < 13f;
                    for (int k = -1; k <= 1; k += 2) c.Box(V(k * (w - 0.02f), h / 2f, 0f), V(0.045f, h, d * 2f), 0.006f);
                    c.Box(V(0f, h - 0.01f, 0f), V(w * 2f + 0.06f, 0.05f, d * 2f + 0.05f), 0.012f);
                    c.Box(V(0f, 0.05f, 0f), V(w * 2f, 0.1f, d * 2f - 0.02f), 0.006f);
                    c.Box(V(0f, h / 2f, island ? 0f : d - 0.02f), V(w * 2f - 0.06f, h - 0.06f, 0.02f), 0.003f);
                    c.Box(V(0f, h / 2f, 0f), V(0.035f, h, d * 2f - 0.01f), 0.005f);
                    for (int row = 0; row < 7; row++)
                    {
                        float y = 0.1f + row * 0.315f;
                        Wood(Walnut);
                        c.Box(V(0f, y, 0f), V(w * 2f - 0.05f, 0.026f, d * 2f - 0.01f), 0.004f);
                        if (row == 6) continue;
                        for (int face = -1; face <= (island ? 1 : -1); face += 2)
                            for (int half = -1; half <= 1; half += 2)
                            {
                                c.Use(Stuff.Books, White, 0.3f, number + row * 0.37f + half * 0.21f + face);
                                c.Panel(V(half * (w / 2f - 0.005f), y + 0.155f, face * (d - 0.055f)), V(w / 2f - 0.03f, 0f, 0f), V(0f, 0.142f, 0f), V(0f, 0f, face), 0f, 0f, w - 0.06f, 0.284f);
                            }
                    }
                    break;
                }
                case Thing.Desk:
                    Wood(Walnut, 0.55f);
                    c.Box(V(0f, h - 0.02f, 0f), V(w * 2f, 0.04f, d * 2f), 0.01f);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        Wood(Walnut); c.Box(V(k * (w - 0.2f), h / 2f - 0.02f, 0f), V(0.36f, h - 0.08f, d * 2f - 0.06f), 0.008f);
                        for (int n = 0; n < 3; n++) Drawer(k * (w - 0.2f), 0.17f + n * 0.22f, 0.3f, 0.19f, Walnut);
                    }
                    c.Use(Stuff.Cloth, C(0.12f, 0.22f, 0.15f)); c.Panel(V(0f, h + 0.002f, -0.05f), V(w - 0.12f, 0f, 0f), V(0f, 0f, d - 0.1f), Vector3.up);
                    c.Use(Stuff.Plain, C(0.75f, 0.68f, 0.52f)); c.Box(V(0.2f, h + 0.008f, -0.08f), V(0.21f, 0.008f, 0.29f), 0.001f); c.Box(V(-0.34f, h + 0.012f, -0.02f), V(0.2f, 0.014f, 0.27f), 0.001f);
                    Book(c, V(-0.42f, h + 0.03f, 0.14f), 20f, C(0.35f, 0.08f, 0.07f)); Book(c, V(-0.4f, h + 0.075f, 0.13f), -12f, C(0.1f, 0.16f, 0.28f));
                    Chair(c, V(0.05f, 0f, -d - 0.05f), 168f, Walnut, C(0.14f, 0.24f, 0.17f));
                    break;
                case Thing.Armchair:
                    Padded(c, w, d, h, C(0.17f, 0.30f, 0.21f), 1);
                    break;
                case Thing.Sofa:
                    Padded(c, w, d, h, C(0.35f, 0.14f, 0.17f), 2);
                    break;
                case Thing.Globe:
                    Wood(Walnut, 0.5f);
                    for (int k = 0; k < 3; k++) { float a = k * 2.094f; c.Bend(new[] { V(Mathf.Cos(a) * 0.3f, 0f, Mathf.Sin(a) * 0.3f), V(Mathf.Cos(a) * 0.12f, 0.16f, Mathf.Sin(a) * 0.12f), V(Mathf.Cos(a) * 0.05f, 0.4f, Mathf.Sin(a) * 0.05f), V(Mathf.Cos(a) * 0.28f, 0.72f, Mathf.Sin(a) * 0.28f) }, new[] { 0.03f, 0.022f, 0.026f, 0.018f }, 7); }
                    Ring(c, V(0f, 0.74f, 0f), 0.31f, 0.022f);
                    c.Use(Stuff.Metal, Brass, 0.55f); c.Bar(V(-0.14f, 0.47f, 0f), V(0.14f, 1.05f, 0f), 0.008f);
                    c.Use(Stuff.Plain, White, 0.5f);
                    c.Skin(28, 18, true, (u, v) => { float a = v * Mathf.PI, b = u * Mathf.PI * 2f; return V(Mathf.Sin(a) * Mathf.Cos(b) * 0.265f, 0.76f - Mathf.Cos(a) * 0.265f, Mathf.Sin(a) * Mathf.Sin(b) * 0.265f); },
                        (u, v) => { float land = Mathf.Sin(u * 19f + 2f * Mathf.Sin(v * 9f)) + Mathf.Sin(v * 14f + 3f * Mathf.Sin(u * 12.566f)); var k = land > 0.35f ? C(0.45f, 0.34f, 0.18f) : C(0.17f, 0.25f, 0.24f); k.a = 0.55f; return k; }, 1.6f, 0.8f);
                    break;
                case Thing.DiningTable:
                {
                    float t = 0.52f; // half as deep as the table top: the chairs stand round it
                    Wood(Walnut, 0.62f);
                    c.Box(V(0f, h - 0.022f, 0f), V(w * 2f - 0.15f, 0.045f, t * 2f), 0.014f);
                    c.Box(V(0f, h - 0.09f, 0f), V(w * 2f - 0.45f, 0.1f, t * 2f - 0.2f), 0.006f);
                    foreach (float x in new[] { -1.75f, 0f, 1.75f }) for (int k = -1; k <= 1; k += 2) Turned(x, k * (t - 0.14f), h - 0.05f, 0.05f);
                    c.Use(Stuff.Cloth, C(0.62f, 0.56f, 0.47f)); // a runner, laid for guests who never came
                    c.Panel(V(0f, h + 0.003f, 0f), V(w - 0.25f, 0f, 0f), V(0f, 0f, 0.2f), Vector3.up);
                    for (int n = 0; n < 4; n++)
                        for (int k = -1; k <= 1; k += 2)
                        {
                            float x = -1.56f + n * 1.04f;
                            bool pulled = n == 2 && k < 0;
                            if (n == 1 && k > 0) continue; // one is missing
                            Chair(c, V(x + (pulled ? 0.12f : 0f), 0f, k * (pulled ? 0.84f : 0.68f)), (k > 0 ? 0f : 180f) + (pulled ? 28f : 5f * (Carpenter.Odd(n, k) - 0.5f)), Walnut, C(0.42f, 0.11f, 0.11f));
                            c.Use(Stuff.Plain, C(0.72f, 0.70f, 0.64f), 0.75f); c.Lathe(V(x, h, k * 0.36f), 16, 0.08f, 0.002f, 0.13f, 0.016f, 0.132f, 0.02f, 0.085f, 0.008f, 0.001f, 0.007f);
                            c.Use(Stuff.Metal, C(0.7f, 0.7f, 0.68f), 0.6f); c.Bar(V(x + 0.17f, h + 0.006f, k * 0.28f), V(x + 0.17f, h + 0.006f, k * 0.45f), 0.006f, 5); c.Bar(V(x - 0.17f, h + 0.006f, k * 0.28f), V(x - 0.17f, h + 0.006f, k * 0.45f), 0.006f, 5);
                            c.Use(Stuff.Metal, C(0.55f, 0.6f, 0.62f), 0.85f); c.Lathe(V(x + 0.14f, h, k * 0.21f), 10, 0.034f, 0.002f, 0.006f, 0.008f, 0.005f, 0.08f, 0.032f, 0.105f, 0.036f, 0.16f, 0.034f, 0.16f, 0.03f, 0.108f, 0.001f, 0.1f);
                        }
                    foreach (float x in new[] { -0.75f, 0.8f }) { c.Use(Stuff.Metal, C(0.62f, 0.6f, 0.56f), 0.65f); c.Lathe(V(x, h, 0f), 12, 0.07f, 0f, 0.07f, 0.012f, 0.02f, 0.03f, 0.013f, 0.2f, 0.03f, 0.22f, 0.03f, 0.23f, 0.013f, 0.23f); c.Use(Stuff.Plain, C(0.6f, 0.55f, 0.45f)); c.Lathe(V(x, h + 0.23f, 0f), 8, 0.012f, 0f, 0.013f, 0.09f, 0.004f, 0.1f); }
                    Bowl(c, V(0f, h, 0f));
                    break;
                }
                case Thing.Sideboard:
                    Wood(Walnut);
                    c.Box(V(0f, h / 2f + 0.03f, 0f), V(w * 2f, h - 0.1f, d * 2f - 0.03f), 0.01f); c.Box(V(0f, h - 0.02f, 0f), V(w * 2f + 0.06f, 0.04f, d * 2f + 0.03f), 0.012f);
                    for (int k = -1; k <= 1; k += 2) for (int z = -1; z <= 1; z += 2) Turned(k * (w - 0.08f), z * (d - 0.07f), 0.12f, 0.035f);
                    for (int n = 0; n < 3; n++) { Drawer((n - 1) * 0.7f, h - 0.14f, 0.64f, 0.14f, Walnut); Wood(Walnut); c.Box(V((n - 1) * 0.7f, 0.42f, -d - 0.002f), V(0.62f, 0.5f, 0.02f), 0.01f); c.Box(V((n - 1) * 0.7f, 0.42f, -d - 0.012f), V(0.42f, 0.32f, 0.02f), 0.01f); Knob((n - 1) * 0.7f + 0.25f, 0.45f, -d - 0.03f); }
                    c.Use(Stuff.Metal, C(0.62f, 0.6f, 0.56f), 0.65f); c.Lathe(V(-0.7f, h, 0f), 14, 0.06f, 0f, 0.05f, 0.02f, 0.09f, 0.08f, 0.1f, 0.14f, 0.05f, 0.22f, 0.035f, 0.26f, 0.05f, 0.28f);
                    Bowl(c, V(0.1f, h, 0f)); Vase(c, V(0.8f, h, 0f), C(0.16f, 0.2f, 0.32f), true);
                    break;
                case Thing.Cabinet:
                    Wood(Walnut);
                    c.Box(V(0f, 0.42f, 0f), V(w * 2f, 0.8f, d * 2f - 0.02f), 0.01f); c.Box(V(0f, 0.84f, 0f), V(w * 2f + 0.04f, 0.04f, d * 2f + 0.02f), 0.012f);
                    for (int k = -1; k <= 1; k += 2) { Wood(Walnut); c.Box(V(k * w / 2f, 0.42f, -d - 0.004f), V(w - 0.08f, 0.66f, 0.022f), 0.01f); c.Box(V(k * w / 2f, 0.42f, -d - 0.014f), V(w - 0.28f, 0.46f, 0.02f), 0.01f); Knob(k * 0.06f, 0.46f, -d - 0.035f); Wood(Walnut); c.Box(V(k * (w - 0.025f), 1.46f, 0.02f), V(0.05f, 1.22f, d * 2f - 0.08f), 0.008f); }
                    c.Box(V(0f, 1.46f, d - 0.03f), V(w * 2f - 0.06f, 1.22f, 0.02f), 0.003f); c.Box(V(0f, h - 0.03f, 0.01f), V(w * 2f + 0.06f, 0.08f, d * 2f - 0.02f), 0.02f);
                    for (int n = 0; n < 3; n++)
                    {
                        float y = 0.87f + n * 0.4f;
                        Wood(Walnut); c.Box(V(0f, y, 0.02f), V(w * 2f - 0.08f, 0.022f, d * 2f - 0.1f), 0.004f);
                        for (int k = 0; k < 5; k++)
                        {
                            float x = -0.5f + k * 0.25f, o = Carpenter.Odd(k + n * 5, number);
                            if (o < 0.18f) continue;
                            c.Use(Stuff.Plain, o > 0.6f ? C(0.7f, 0.68f, 0.62f) : C(0.35f, 0.42f, 0.52f), 0.75f);
                            if (o > 0.72f) c.Put(c.Place); // plates stand up against the back
                            if (o > 0.55f) { var keep = c.Place; c.Place = keep.On(V(x, y + 0.13f, d - 0.08f), -80f); c.Lathe(Vector3.zero, 16, 0.07f, 0f, 0.115f, 0.014f, 0.117f, 0.018f, 0.07f, 0.007f, 0.001f, 0.006f); c.Place = keep; }
                            else c.Lathe(V(x, y + 0.01f, 0.02f), 12, 0.03f, 0f, 0.055f, 0.04f, 0.06f, 0.09f, 0.057f, 0.09f, 0.05f, 0.045f, 0.001f, 0.02f);
                        }
                    }
                    break;
                case Thing.Counter:
                {
                    Wood(s.Wood, 0.35f); c.Box(V(0f, 0.46f, 0.01f), V(w * 2f, 0.8f, d * 2f - 0.05f), 0.008f);
                    c.Use(Stuff.Plain, C(0.52f, 0.48f, 0.40f), 0.55f); c.Box(V(0f, h - 0.02f, 0f), V(w * 2f + 0.04f, 0.05f, d * 2f + 0.03f), 0.012f);
                    for (int n = 0; n < 9; n++)
                    {
                        float x = -w + 0.345f + n * 0.69f;
                        if (n % 3 == 1) { for (int k = 0; k < 3; k++) Drawer(x, 0.22f + k * 0.24f, 0.6f, 0.21f, s.Wood); continue; }
                        Wood(s.Wood, 0.35f); c.Box(V(x, 0.46f, -d + 0.02f), V(0.62f, 0.7f, 0.024f), 0.008f); c.Box(V(x, 0.46f, -d + 0.01f), V(0.42f, 0.5f, 0.02f), 0.01f); Knob(x + (n % 2 == 0 ? 0.26f : -0.26f), 0.7f, -d);
                    }
                    // A sink with a tap that drips, jars, pots and knives.
                    c.Use(Stuff.Metal, C(0.6f, 0.6f, 0.58f), 0.6f); c.Box(V(-1.4f, h + 0.012f, -0.02f), V(0.72f, 0.02f, 0.5f), 0.008f);
                    c.Use(Stuff.Plain, C(0.03f, 0.03f, 0.03f), 0.6f); c.Box(V(-1.4f, h + 0.015f, -0.02f), V(0.62f, 0.02f, 0.4f), 0.004f);
                    c.Use(Stuff.Metal, Brass, 0.65f); c.Bend(new[] { V(-1.4f, h, 0.24f), V(-1.4f, h + 0.24f, 0.24f), V(-1.4f, h + 0.3f, 0.12f), V(-1.4f, h + 0.2f, 0.05f) }, new[] { 0.016f, 0.014f, 0.013f, 0.015f }, 8);
                    for (int n = 0; n < 6; n++) { float x = 0.3f + n * 0.2f, o = Carpenter.Odd(n, 5f); c.Use(Stuff.Plain, Color.Lerp(C(0.62f, 0.55f, 0.42f), C(0.34f, 0.2f, 0.14f), o), 0.6f); c.Lathe(V(x, h, 0.16f), 12, 0.06f, 0f, 0.07f, 0.03f, 0.07f, 0.12f + 0.08f * o, 0.05f, 0.15f + 0.08f * o, 0.055f, 0.155f + 0.08f * o, 0.055f, 0.18f + 0.08f * o, 0.015f, 0.19f + 0.08f * o, 0.015f, 0.21f + 0.08f * o, 0.001f, 0.215f + 0.08f * o); }
                    Wood(Oak); c.Box(V(2.2f, h + 0.02f, -0.05f), V(0.5f, 0.03f, 0.32f), 0.008f);
                    c.Use(Stuff.Metal, C(0.75f, 0.75f, 0.76f), 0.75f); c.Box(V(2.18f, h + 0.045f, -0.06f), V(0.28f, 0.004f, 0.05f), 0.001f); c.Use(Stuff.Wood, Black); c.Box(V(2.39f, h + 0.05f, -0.06f), V(0.13f, 0.02f, 0.03f), 0.006f);
                    c.Use(Stuff.Plain, C(0.36f, 0.02f, 0.02f), 0.9f); c.Panel(V(2.1f, h + 0.037f, -0.07f), V(0.13f, 0f, 0f), V(0f, 0f, 0.05f), Vector3.up);
                    break;
                }
                case Thing.Stove:
                    c.Use(Stuff.Metal, C(0.12f, 0.12f, 0.13f), 0.45f);
                    c.Box(V(0f, h / 2f, 0f), V(w * 2f, h - 0.12f, d * 2f - 0.04f), 0.02f); c.Box(V(0f, h - 0.04f, 0f), V(w * 2f + 0.05f, 0.05f, d * 2f + 0.03f), 0.012f);
                    for (int k = -1; k <= 1; k += 2) { for (int z = -1; z <= 1; z += 2) { c.Bar(V(k * (w - 0.08f), 0f, z * (d - 0.08f)), V(k * (w - 0.1f), 0.1f, z * (d - 0.1f)), 0.025f); c.Lathe(V(k * 0.26f, h - 0.015f, z * 0.17f), 16, 0.13f, 0f, 0.13f, 0.012f, 0.1f, 0.012f, 0.1f, 0.006f, 0.001f, 0.006f); } c.Box(V(k * 0.27f, 0.48f, -d + 0.01f), V(0.46f, 0.52f, 0.03f), 0.012f); c.Bar(V(k * 0.27f - 0.14f, 0.66f, -d - 0.03f), V(k * 0.27f + 0.14f, 0.66f, -d - 0.03f), 0.01f); }
                    c.Bar(V(0.3f, h, 0.26f), V(0.3f, House.Tall, 0.26f), 0.075f, 14);
                    c.Use(Stuff.Metal, C(0.55f, 0.3f, 0.18f), 0.6f); c.Lathe(V(-0.26f, h + 0.01f, 0.17f), 16, 0.11f, 0f, 0.13f, 0.02f, 0.13f, 0.16f, 0.135f, 0.165f, 0.12f, 0.18f, 0.02f, 0.2f, 0.02f, 0.22f, 0.001f, 0.225f);
                    break;
                case Thing.KitchenTable:
                    Wood(Oak, 0.25f); c.Box(V(0f, h - 0.03f, 0f), V(w * 2f, 0.06f, d * 2f), 0.014f); c.Box(V(0f, h - 0.12f, 0f), V(w * 2f - 0.2f, 0.12f, d * 2f - 0.2f), 0.006f); c.Box(V(0f, 0.22f, 0f), V(w * 2f - 0.16f, 0.03f, d * 2f - 0.16f), 0.006f);
                    for (int k = -1; k <= 1; k += 2) for (int z = -1; z <= 1; z += 2) c.Box(V(k * (w - 0.09f), h / 2f - 0.03f, z * (d - 0.09f)), V(0.09f, h - 0.06f, 0.09f), 0.012f);
                    c.Use(Stuff.Metal, C(0.6f, 0.34f, 0.2f), 0.55f); c.Lathe(V(-0.6f, 0.235f, 0.05f), 16, 0.16f, 0f, 0.18f, 0.03f, 0.18f, 0.2f, 0.19f, 0.21f, 0.17f, 0.21f, 0.165f, 0.03f, 0.001f, 0.025f);
                    Bowl(c, V(0.5f, h, 0.1f));
                    c.Use(Stuff.Cloth, C(0.6f, 0.56f, 0.48f)); c.Skin(14, 8, false, (u, v) => V(-0.6f + u * 0.5f, h + 0.012f + 0.02f * Mathf.Sin(u * 13f + v * 7f) * Mathf.Sin(v * 9f), -0.35f + v * 0.4f), null, 0.5f, 0.4f);
                    // Pans, hung over it on a rack.
                    c.Use(Stuff.Metal, Iron, 0.4f);
                    for (int k = -1; k <= 1; k += 2) { c.Bar(V(-1f, 2.42f, k * 0.28f), V(1f, 2.42f, k * 0.28f), 0.011f); c.Bar(V(k * 0.95f, 2.42f, -0.28f), V(k * 0.95f, 2.42f, 0.28f), 0.011f); c.Bar(V(k * 0.95f, 2.42f, 0f), V(k * 0.95f, House.Tall, 0f), 0.006f, 5); }
                    for (int n = 0; n < 7; n++)
                    {
                        float x = -0.85f + n * 0.28f, r = 0.075f + 0.05f * Carpenter.Odd(n, 7f), z = n % 2 == 0 ? 0.28f : -0.28f;
                        if (Mathf.Abs(x) < 0.3f) z = Mathf.Sign(z) * 0.28f;
                        var keep = c.Place;
                        c.Use(Stuff.Metal, n % 3 == 0 ? Iron : C(0.62f, 0.34f, 0.2f), 0.55f);
                        c.Bar(V(x, 2.42f, z), V(x, 2.2f, z), 0.007f, 6);
                        c.Place = keep.On(V(x, 2.2f - r, z), 90f, 15f * (n - 3));
                        c.Lathe(Vector3.zero, 16, r * 0.8f, 0f, r, 0.045f, r * 0.95f, 0.045f, r * 0.76f, 0.006f, 0.001f, 0.006f);
                        c.Place = keep;
                    }
                    break;
                case Thing.Larder:
                    Wood(s.Wood, 0.35f);
                    c.Box(V(0f, h / 2f, 0.01f), V(w * 2f, h, d * 2f - 0.03f), 0.012f); c.Box(V(0f, h, 0f), V(w * 2f + 0.07f, 0.07f, d * 2f + 0.04f), 0.02f);
                    for (int k = -1; k <= 1; k += 2) for (int n = 0; n < 2; n++) { Wood(s.Wood, 0.35f); c.Box(V(k * w / 2f, 0.55f + n * 1.0f, -d), V(w - 0.07f, 0.92f, 0.026f), 0.01f); c.Box(V(k * w / 2f, 0.55f + n * 1.0f, -d - 0.012f), V(w - 0.27f, 0.7f, 0.02f), 0.012f); Knob(k * 0.06f, 0.6f + n * 0.75f, -d - 0.035f); }
                    break;
                case Thing.Fireplace:
                    Fireplace(c, w, d, h);
                    break;
                case Thing.Piano:
                    Wood(Black, 0.8f);
                    c.Box(V(0f, 0.68f, 0.13f), V(w * 2f, 1.22f, 0.4f), 0.012f); c.Box(V(0f, h - 0.01f, 0.12f), V(w * 2f + 0.05f, 0.035f, 0.46f), 0.01f); c.Box(V(0f, 0.68f, -0.14f), V(w * 2f, 0.09f, 0.42f), 0.01f);
                    for (int k = -1; k <= 1; k += 2) { Wood(Black, 0.8f); c.Box(V(k * (w - 0.03f), 0.78f, -0.15f), V(0.06f, 0.14f, 0.38f), 0.012f); Turned(k * (w - 0.06f), -0.3f, 0.64f, 0.045f); c.Box(V(k * 0.42f, 0.95f, -0.075f), V(0.6f, 0.36f, 0.02f), 0.012f); c.Use(Stuff.Metal, Brass, 0.6f); c.Bend(new[] { V(k * 0.5f, 1.02f, -0.08f), V(k * 0.5f, 0.98f, -0.16f), V(k * 0.5f, 1.05f, -0.18f) }, new[] { 0.01f, 0.008f, 0.012f }, 6); }
                    for (int n = 0; n < 36; n++)
                    {
                        float x = -0.7f + n * 0.04f; // one key is held down
                        c.Use(Stuff.Plain, C(0.72f, 0.67f, 0.54f), 0.6f); c.Box(V(x, 0.737f - (n == 13 ? 0.012f : 0f), -0.24f), V(0.038f, 0.02f, 0.16f), 0.002f);
                        int o = n % 7; if (o == 2 || o == 6) continue;
                        c.Use(Stuff.Plain, C(0.02f, 0.02f, 0.02f), 0.6f); c.Box(V(x + 0.02f, 0.752f, -0.21f), V(0.018f, 0.02f, 0.1f), 0.003f);
                    }
                    c.Use(Stuff.Plain, C(0.72f, 0.66f, 0.5f)); { var keep = c.Place; c.Place = keep.On(V(-0.02f, 0.94f, -0.12f), 12f); c.Box(V(-0.11f, 0f, 0f), V(0.21f, 0.29f, 0.004f), 0.001f); c.Box(V(0.11f, 0f, 0f), V(0.21f, 0.29f, 0.004f), 0.001f); c.Place = keep; }
                    Wood(Black, 0.7f); c.Box(V(0.1f, 0.5f, -0.72f), V(0.62f, 0.05f, 0.32f), 0.012f); c.Use(Stuff.Cloth, C(0.36f, 0.1f, 0.14f)); c.Box(V(0.1f, 0.54f, -0.72f), V(0.58f, 0.05f, 0.29f), 0.02f);
                    for (int k = -1; k <= 1; k += 2) for (int z = -1; z <= 1; z += 2) { Wood(Black, 0.7f); Turned(0.1f + k * 0.26f, -0.72f + z * 0.12f, 0.48f, 0.026f); }
                    break;
                case Thing.SideTable:
                    Wood(Walnut, 0.55f); c.Lathe(V(0f, h - 0.03f, 0f), 20, 0.28f, 0f, 0.3f, 0.01f, 0.3f, 0.025f, 0.28f, 0.03f, 0.28f, 0.03f, 0.001f, 0.03f); Turned(0f, 0f, h - 0.02f, 0.05f);
                    for (int k = 0; k < 3; k++) { float a = k * 2.094f; c.Bend(new[] { V(0f, 0.2f, 0f), V(Mathf.Cos(a) * 0.12f, 0.16f, Mathf.Sin(a) * 0.12f), V(Mathf.Cos(a) * 0.24f, 0.01f, Mathf.Sin(a) * 0.24f) }, new[] { 0.025f, 0.02f, 0.016f }, 7); }
                    Vase(c, V(0f, h, 0f), C(0.42f, 0.16f, 0.12f), true);
                    break;
                case Thing.Stairs:
                    Stairs(c, w, d, s);
                    break;
                case Thing.Clock:
                    Wood(Walnut, 0.55f);
                    c.Box(V(0f, 0.18f, 0f), V(w * 2f, 0.36f, d * 2f), 0.014f); c.Box(V(0f, 0.39f, 0f), V(w * 2f - 0.05f, 0.06f, d * 2f - 0.04f), 0.02f);
                    for (int k = -1; k <= 1; k += 2) c.Box(V(k * 0.17f, 1f, 0f), V(0.09f, 1.2f, d * 2f - 0.1f), 0.01f);
                    c.Box(V(0f, 1f, 0.1f), V(0.34f, 1.2f, 0.1f), 0.004f); c.Box(V(0f, 1.6f, 0f), V(w * 2f - 0.04f, 0.07f, d * 2f - 0.04f), 0.02f);
                    c.Box(V(0f, 1.9f, 0.02f), V(w * 2f - 0.05f, 0.56f, d * 2f - 0.08f), 0.012f); c.Box(V(0f, 2.21f, 0f), V(w * 2f + 0.02f, 0.06f, d * 2f), 0.018f);
                    for (int k = -1; k <= 1; k += 2) { c.Bend(new[] { V(k * 0.29f, 2.24f, -0.12f), V(k * 0.18f, 2.3f, -0.12f), V(k * 0.05f, 2.38f, -0.12f) }, new[] { 0.03f, 0.03f, 0.022f }, 8); }
                    c.Use(Stuff.Metal, Brass, 0.6f); c.Ball(V(0f, 2.36f, -0.12f), V(0.03f, 0.045f, 0.03f), 8, 6);
                    Ring(c, V(0f, 1.9f, -0.165f), 0.225f, 0.016f, upright: true);
                    c.Use(Stuff.Dial, White, 0.5f); c.Panel(V(0f, 1.9f, -0.162f), V(0.22f, 0f, 0f), V(0f, 0.22f, 0f), Vector3.back, -1f, -1f, 1f, 1f);
                    c.Use(Stuff.Metal, Brass, 0.7f); c.Bar(V(-0.045f, 1.52f, -0.03f), V(-0.045f, 0.92f, -0.03f), 0.004f, 5); c.Bar(V(0.05f, 1.52f, 0f), V(0.05f, 1.1f, 0f), 0.003f, 4); c.Bar(V(0.05f, 1.1f, 0f), V(0.05f, 0.9f, 0f), 0.026f, 10);
                    { var keep = c.Place; c.Place = keep.On(V(-0.045f, 0.87f, -0.03f), 90f); c.Lathe(Vector3.zero, 18, 0.001f, -0.012f, 0.05f, -0.01f, 0.06f, 0f, 0.05f, 0.01f, 0.001f, 0.012f); c.Place = keep; }
                    break;
                case Thing.Console:
                    Wood(Walnut, 0.55f); c.Box(V(0f, h - 0.02f, 0f), V(w * 2f, 0.04f, d * 2f), 0.012f); c.Box(V(0f, h - 0.1f, 0.01f), V(w * 2f - 0.08f, 0.13f, d * 2f - 0.06f), 0.006f);
                    for (int k = -1; k <= 1; k += 2) for (int z = -1; z <= 1; z += 2) Turned(k * (w - 0.07f), z * (d - 0.06f), h - 0.1f, 0.035f);
                    Drawer(0f, h - 0.1f, 0.5f, 0.09f, Walnut);
                    Vase(c, V(-0.4f, h, 0f), C(0.2f, 0.28f, 0.24f), true); Book(c, V(0.25f, h + 0.02f, 0f), 14f, C(0.12f, 0.1f, 0.2f));
                    // A mirror that shows nothing.
                    c.Use(Stuff.Plain, C(0.02f, 0.022f, 0.026f), 0.97f); c.Panel(V(0f, 1.6f, d - 0.01f), V(0.36f, 0f, 0f), V(0f, 0.52f, 0f), Vector3.back);
                    c.Use(Stuff.Metal, C(0.5f, 0.36f, 0.16f), 0.45f); for (int k = -1; k <= 1; k += 2) { c.Box(V(k * 0.39f, 1.6f, d - 0.02f), V(0.08f, 1.18f, 0.05f), 0.02f); c.Box(V(0f, 1.6f + k * 0.55f, d - 0.02f), V(0.86f, 0.08f, 0.05f), 0.02f); }
                    break;
                case Thing.Sheeted:
                    Sheeted(c, number);
                    break;
                case Thing.Showcase:
                    Wood(Walnut, 0.5f); c.Box(V(0f, 0.38f, 0f), V(w * 2f, 0.76f, d * 2f), 0.014f);
                    for (int k = -1; k <= 1; k += 2) for (int n = 0; n < 3; n++) c.Box(V((n - 1) * 0.7f, 0.4f, k * (d + 0.004f)), V(0.56f, 0.52f, 0.02f), 0.01f);
                    c.Use(Stuff.Cloth, C(0.32f, 0.07f, 0.08f)); c.Box(V(0f, 0.775f, 0f), V(w * 2f - 0.06f, 0.03f, d * 2f - 0.06f), 0.006f);
                    c.Use(Stuff.Metal, Brass, 0.55f);
                    for (int k = -1; k <= 1; k += 2) { for (int z = -1; z <= 1; z += 2) c.Box(V(k * (w - 0.015f), 0.94f, z * (d - 0.015f)), V(0.02f, 0.34f, 0.02f), 0.003f); c.Box(V(0f, h, k * (d - 0.015f)), V(w * 2f, 0.022f, 0.022f), 0.004f); c.Box(V(k * (w - 0.015f), h, 0f), V(0.022f, 0.022f, d * 2f), 0.004f); }
                    for (int n = 0; n < 4; n++) Mask(c, V(-0.78f + n * 0.52f, 0.83f, 0f), n);
                    break;
                case Thing.Crib:
                    Wood(White, 0.35f); c.Box(V(0f, 0.36f, 0f), V(w * 2f - 0.06f, 0.05f, d * 2f - 0.06f), 0.006f);
                    c.Use(Stuff.Cloth, C(0.62f, 0.58f, 0.52f)); c.Box(V(0f, 0.43f, 0f), V(w * 2f - 0.1f, 0.12f, d * 2f - 0.1f), 0.04f);
                    c.Use(Stuff.Cloth, C(0.45f, 0.24f, 0.24f)); c.Skin(16, 10, false, (u, v) => V(-0.15f + u * 0.8f, 0.5f + 0.09f * Mathf.Exp(-Mathf.Pow((u - 0.35f) * 4f, 2f) - Mathf.Pow((v - 0.5f) * 5f, 2f)) + 0.008f * Mathf.Sin(u * 21f + v * 11f), -0.34f + v * 0.68f), null, 0.8f, 0.7f); // something under the blanket
                    Wood(White, 0.35f);
                    for (int z = -1; z <= 1; z += 2) { c.Box(V(0f, h - 0.02f, z * (d - 0.02f)), V(w * 2f, 0.045f, 0.045f), 0.012f); c.Box(V(0f, 0.3f, z * (d - 0.02f)), V(w * 2f, 0.05f, 0.04f), 0.01f); for (int n = 0; n < 12; n++) if (n != 7 || z > 0) c.Bar(V(-w + 0.1f + n * 0.113f, 0.3f, z * (d - 0.02f)), V(-w + 0.1f + n * 0.113f, h - 0.03f, z * (d - 0.02f)), 0.011f, 6); }
                    for (int k = -1; k <= 1; k += 2) { c.Box(V(k * (w - 0.02f), 0.7f, 0f), V(0.03f, 0.75f, d * 2f - 0.04f), 0.012f); for (int z = -1; z <= 1; z += 2) { c.Box(V(k * (w - 0.02f), h / 2f + 0.03f, z * (d - 0.02f)), V(0.055f, h + 0.04f, 0.055f), 0.012f); c.Ball(V(k * (w - 0.02f), h + 0.08f, z * (d - 0.02f)), V(0.035f, 0.035f, 0.035f), 8, 6); } }
                    // A mobile that turns by itself: see CurseView.
                    break;
                case Thing.SmallBed:
                    Bed(c, w, d, C(0.62f, 0.6f, 0.52f), C(0.36f, 0.46f, 0.5f), White, false);
                    break;
                case Thing.FourPoster:
                    Bed(c, w, d, C(0.66f, 0.62f, 0.55f), C(0.36f, 0.10f, 0.18f), Walnut, true);
                    break;
                case Thing.Horse:
                    Horse(c);
                    break;
                case Thing.Chest:
                    Wood(C(0.32f, 0.42f, 0.46f), 0.25f); c.Box(V(0f, 0.24f, 0f), V(w * 2f, 0.44f, d * 2f), 0.012f); c.Box(V(0f, h - 0.05f, 0f), V(w * 2f + 0.04f, 0.09f, d * 2f + 0.03f), 0.02f);
                    c.Use(Stuff.Metal, Brass, 0.5f); foreach (float x in new[] { -0.34f, 0.34f }) c.Box(V(x, 0.28f, -d - 0.003f), V(0.05f, 0.5f, 0.012f), 0.003f); c.Box(V(0f, 0.42f, -d - 0.008f), V(0.09f, 0.11f, 0.02f), 0.005f);
                    Doll(c, V(0.3f, h, 0.02f), -14f);
                    break;
                case Thing.Dollhouse:
                    Dollhouse(c, w, d);
                    break;
                case Thing.RoundTable:
                    Wood(Walnut, 0.65f); c.Lathe(V(0f, h - 0.05f, 0f), 32, w * 0.9f, 0f, w, 0.012f, w, 0.035f, w * 0.97f, 0.05f, w * 0.97f, 0.05f, 0.001f, 0.05f);
                    c.Lathe(Vector3.zero, 14, 0.16f, 0.1f, 0.1f, 0.18f, 0.06f, 0.24f, 0.11f, 0.38f, 0.05f, 0.55f, 0.09f, 0.7f, 0.2f, h - 0.05f);
                    for (int k = 0; k < 4; k++) { float a = k * Mathf.PI / 2f + 0.78f; c.Bend(new[] { V(0f, 0.2f, 0f), V(Mathf.Cos(a) * 0.22f, 0.16f, Mathf.Sin(a) * 0.22f), V(Mathf.Cos(a) * 0.42f, 0.02f, Mathf.Sin(a) * 0.42f) }, new[] { 0.05f, 0.04f, 0.026f }, 8); }
                    Vase(c, V(0f, h, 0f), C(0.22f, 0.26f, 0.38f), true, 1.5f);
                    break;
                case Thing.CoatStand:
                    Wood(Walnut, 0.5f); c.Lathe(Vector3.zero, 12, 0.2f, 0f, 0.2f, 0.03f, 0.05f, 0.08f, 0.026f, 0.3f, 0.022f, 1.7f, 0.035f, 1.74f, 0.02f, 1.82f, 0.001f, 1.85f);
                    for (int k = 0; k < 5; k++) { float a = k * 1.2566f; c.Bend(new[] { V(0f, 1.6f, 0f), V(Mathf.Cos(a) * 0.12f, 1.62f, Mathf.Sin(a) * 0.12f), V(Mathf.Cos(a) * 0.17f, 1.72f, Mathf.Sin(a) * 0.17f) }, new[] { 0.013f, 0.011f, 0.013f }, 6); }
                    // A long coat and a hat: from the corner of an eye, somebody.
                    c.Use(Stuff.Cloth, C(0.10f, 0.095f, 0.10f));
                    c.Skin(28, 14, true, (u, v) => { float a = u * Mathf.PI * 2f, r = Mathf.Lerp(0.22f, 0.14f, v) * (1f + 0.14f * Mathf.Sin(a * 6f + v * 2f) * (1f - v)) * Mathf.Min(1f, (1.02f - v) * 7f); return V(Mathf.Cos(a) * r * 1.25f, 0.55f + v * 1.1f, Mathf.Sin(a) * r * 0.8f); }, null, 1.2f, 1.1f, both: true);
                    c.Lathe(V(0f, 1.8f, 0f), 18, 0.001f, 0.0f, 0.19f, 0.0f, 0.195f, 0.01f, 0.115f, 0.02f, 0.105f, 0.12f, 0.08f, 0.14f, 0.001f, 0.13f);
                    break;
                case Thing.Bench:
                    Wood(Walnut, 0.45f); c.Box(V(0f, h - 0.05f, 0f), V(w * 2f, 0.045f, d * 2f), 0.01f); for (int k = -1; k <= 1; k += 2) for (int z = -1; z <= 1; z += 2) Turned(k * (w - 0.07f), z * (d - 0.06f), h - 0.06f, 0.035f);
                    c.Use(Stuff.Cloth, C(0.36f, 0.12f, 0.12f)); c.Box(V(0f, h, 0f), V(w * 2f - 0.04f, 0.08f, d * 2f - 0.03f), 0.03f);
                    break;
                case Thing.Wardrobe:
                    Wood(Walnut, 0.5f); c.Box(V(0f, h / 2f, 0.01f), V(w * 2f, h - 0.1f, d * 2f - 0.03f), 0.012f); c.Box(V(0f, h - 0.03f, 0f), V(w * 2f + 0.08f, 0.09f, d * 2f + 0.05f), 0.025f); c.Box(V(0f, 0.05f, 0f), V(w * 2f + 0.04f, 0.1f, d * 2f + 0.01f), 0.015f);
                    c.Use(Stuff.Plain, C(0.004f, 0.004f, 0.004f), 0f); c.Panel(V(0.035f, 1.12f, -d - 0.0065f), V(0.035f, 0f, 0f), V(0f, 0.86f, 0f), Vector3.back); // left ajar
                    for (int k = -1; k <= 1; k += 2)
                    {
                        var keep = c.Place;
                        if (k > 0) c.Place = keep.On(V(w - 0.03f, 0f, -d), 0f, 9f).On(V(-(w - 0.03f), 0f, d));
                        Wood(Walnut, 0.5f); c.Box(V(k * w / 2f, 1.12f, -d - 0.005f), V(w - 0.05f, 1.74f, 0.03f), 0.012f); c.Box(V(k * w / 2f, 1.5f, -d - 0.018f), V(w - 0.26f, 0.78f, 0.025f), 0.014f); c.Box(V(k * w / 2f, 0.62f, -d - 0.018f), V(w - 0.26f, 0.56f, 0.025f), 0.014f); Knob(k * 0.08f, 1.1f, -d - 0.045f);
                        c.Place = keep;
                    }
                    break;
                case Thing.Dresser:
                    Wood(Walnut, 0.5f); c.Box(V(0f, h / 2f + 0.03f, 0f), V(w * 2f, h - 0.12f, d * 2f - 0.02f), 0.01f); c.Box(V(0f, h - 0.02f, 0f), V(w * 2f + 0.05f, 0.04f, d * 2f + 0.03f), 0.012f);
                    for (int k = -1; k <= 1; k += 2) { for (int z = -1; z <= 1; z += 2) { Wood(Walnut); Turned(k * (w - 0.06f), z * (d - 0.06f), 0.1f, 0.035f); } for (int n = 0; n < 3; n++) Drawer(k * w / 2f, 0.22f + n * 0.21f, w - 0.06f, 0.185f, Walnut); }
                    c.Use(Stuff.Plain, C(0.03f, 0.034f, 0.04f), 0.97f);
                    { var keep = c.Place; c.Place = keep.On(V(0f, h + 0.5f, d - 0.08f), 5f); Oval(c, 0.3f, 0.42f); c.Place = keep; }
                    Wood(Walnut, 0.5f); for (int k = -1; k <= 1; k += 2) c.Lathe(V(k * 0.4f, h, d - 0.08f), 8, 0.025f, 0f, 0.016f, 0.1f, 0.02f, 0.5f, 0.012f, 0.62f, 0.02f, 0.65f, 0.001f, 0.68f);
                    c.Use(Stuff.Plain, C(0.6f, 0.42f, 0.42f), 0.8f); c.Lathe(V(-0.45f, h, -0.05f), 12, 0.03f, 0f, 0.05f, 0.03f, 0.045f, 0.07f, 0.014f, 0.1f, 0.014f, 0.13f, 0.024f, 0.14f, 0.001f, 0.17f); c.Use(Stuff.Metal, C(0.7f, 0.68f, 0.62f), 0.6f); c.Box(V(0.3f, h + 0.012f, -0.1f), V(0.24f, 0.02f, 0.06f), 0.008f);
                    break;
                case Thing.Nightstand:
                    Wood(Walnut, 0.5f); c.Box(V(0f, h / 2f + 0.02f, 0f), V(w * 2f - 0.04f, h - 0.1f, d * 2f - 0.03f), 0.01f); c.Box(V(0f, h - 0.02f, 0f), V(w * 2f, 0.04f, d * 2f), 0.012f); Drawer(0f, h - 0.15f, w * 2f - 0.12f, 0.15f, Walnut); Drawer(0f, h - 0.36f, w * 2f - 0.12f, 0.2f, Walnut);
                    for (int k = -1; k <= 1; k += 2) for (int z = -1; z <= 1; z += 2) { Wood(Walnut); Turned(k * (w - 0.05f), z * (d - 0.05f), 0.1f, 0.03f); }
                    break;
            }
        }

        static void Ring(Carpenter c, Vector3 at, float r, float thick, bool upright = false)
        {
            c.Skin(32, 8, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, b = -v * Mathf.PI * 2f, q = r + Mathf.Cos(b) * thick, y = Mathf.Sin(b) * thick;
                return at + (upright ? V(Mathf.Cos(a) * q, Mathf.Sin(a) * q, y) : V(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q));
            }, null, r * 6f, thick * 6f);
        }

        static void Oval(Carpenter c, float w, float h)
        {
            int mid = c.Point(Vector3.zero, Vector3.back, 0f, 0f), first = c.Points.Count;
            for (int i = 0; i <= 28; i++) { float a = i * Mathf.PI / 14f; c.Point(V(Mathf.Cos(a) * w, Mathf.Sin(a) * h, 0f), Vector3.back, 0f, 0f); if (i > 0) c.Triangle(mid, first + i - 1, first + i); }
            c.Use(Stuff.Wood, Walnut, 0.5f);
            c.Skin(28, 6, true, (u, v) => { float a = u * Mathf.PI * 2f, b = -v * Mathf.PI * 2f; return V(Mathf.Cos(a) * (w + 0.02f + Mathf.Cos(b) * 0.025f), Mathf.Sin(a) * (h + 0.02f + Mathf.Cos(b) * 0.025f), Mathf.Sin(b) * 0.02f); });
        }

        static void Book(Carpenter c, Vector3 at, float yaw, Color k)
        {
            var keep = c.Place;
            c.Place = keep.On(at, 0f, yaw);
            c.Use(Stuff.Plain, k, 0.35f);
            for (int y = -1; y <= 1; y += 2) c.Box(V(0f, y * 0.018f, 0f), V(0.16f, 0.004f, 0.22f), 0.001f);
            c.Box(V(-0.078f, 0f, 0f), V(0.006f, 0.038f, 0.22f), 0.002f);
            c.Use(Stuff.Plain, C(0.62f, 0.55f, 0.4f)); c.Box(V(0f, 0f, 0f), V(0.15f, 0.031f, 0.205f), 0.001f);
            c.Place = keep;
        }

        static void Bowl(Carpenter c, Vector3 at)
        {
            c.Use(Stuff.Plain, C(0.55f, 0.52f, 0.46f), 0.7f);
            c.Lathe(at, 18, 0.06f, 0f, 0.07f, 0.02f, 0.14f, 0.07f, 0.16f, 0.1f, 0.155f, 0.1f, 0.13f, 0.07f, 0.06f, 0.035f, 0.001f, 0.03f);
            for (int i = 0; i < 5; i++) { float a = i * 1.3f; c.Use(Stuff.Plain, i % 2 == 0 ? C(0.22f, 0.10f, 0.05f) : C(0.16f, 0.17f, 0.07f), 0.3f); c.Ball(at + V(Mathf.Cos(a) * 0.065f * (i > 0 ? 1f : 0f), 0.08f, Mathf.Sin(a) * 0.065f * (i > 0 ? 1f : 0f)), V(0.042f, 0.038f, 0.042f), 9, 7); }
        }

        /// <summary>With flowers in it that died a while ago.</summary>
        static void Vase(Carpenter c, Vector3 at, Color k, bool flowers, float size = 1f)
        {
            c.Use(Stuff.Plain, k, 0.8f);
            c.Lathe(at, 14, 0.04f * size, 0f, 0.05f * size, 0.01f * size, 0.075f * size, 0.08f * size, 0.06f * size, 0.16f * size, 0.03f * size, 0.21f * size, 0.042f * size, 0.24f * size, 0.036f * size, 0.24f * size, 0.02f * size, 0.2f * size);
            if (!flowers) return;
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, o = Carpenter.Odd(i, at.x * 3f + at.z), far = (0.06f + 0.15f * o) * size, high = (0.42f - 0.16f * o) * size;
                Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), top = at + way * far + V(0f, high, 0f), head = top + way * 0.05f * size + V(0f, -0.05f * size * o, 0f);
                c.Use(Stuff.Plain, C(0.12f, 0.11f, 0.05f), 0.1f);
                c.Bend(new[] { at + V(0f, 0.2f * size, 0f), Vector3.Lerp(at + V(0f, 0.2f * size, 0f), top, 0.5f) + V(0f, 0.03f, 0f), top, head }, new[] { 0.004f, 0.0035f, 0.003f, 0.003f }, 5, 3);
                c.Use(Stuff.Cloth, i % 3 == 0 ? C(0.26f, 0.05f, 0.05f) : C(0.2f, 0.13f, 0.07f), 0f, 0.3f);
                for (int p = 0; p < 6; p++) { float b = p * 1.047f; Vector3 n = V(Mathf.Cos(b), 0.5f, Mathf.Sin(b)); c.Ball(head + n * 0.014f * size, V(0.016f, 0.012f, 0.016f) * size, 6, 4); }
            }
        }

        /// <summary>Its back is towards +z.</summary>
        static void Chair(Carpenter c, Vector3 at, float yaw, Color wood, Color seat)
        {
            var keep = c.Place;
            c.Place = keep.On(at, 0f, yaw);
            c.Use(Stuff.Wood, wood, 0.45f);
            for (int k = -1; k <= 1; k += 2)
            {
                c.Lathe(V(k * 0.18f, 0f, -0.17f), 8, 0.012f, 0f, 0.018f, 0.03f, 0.013f, 0.08f, 0.022f, 0.24f, 0.018f, 0.36f, 0.022f, 0.42f);
                c.Tube(new[] { V(k * 0.18f, 0f, 0.21f), V(k * 0.18f, 0.44f, 0.17f), V(k * 0.185f, 0.75f, 0.2f), V(k * 0.185f, 1.02f, 0.25f) }, new[] { 0.018f, 0.021f, 0.018f, 0.014f }, 8);
                c.Ball(V(k * 0.185f, 1.04f, 0.254f), V(0.02f, 0.028f, 0.02f), 8, 6);
                c.Bar(V(k * 0.18f, 0.2f, -0.17f), V(k * 0.18f, 0.2f, 0.19f), 0.01f, 6);
            }
            c.Box(V(0f, 0.42f, 0f), V(0.42f, 0.05f, 0.4f), 0.012f);
            c.Bar(V(-0.18f, 0.17f, 0f), V(0.18f, 0.17f, 0f), 0.01f, 6);
            c.Bend(new[] { V(-0.185f, 0.97f, 0.24f), V(0f, 1.03f, 0.245f), V(0.185f, 0.97f, 0.24f) }, new[] { 0.022f, 0.036f, 0.022f }, 8, 4, 0.4f, Vector3.forward);
            for (int i = 0; i < 4; i++) c.Bar(V(-0.105f + i * 0.07f, 0.52f, 0.178f), V(-0.105f + i * 0.07f, 0.99f, 0.24f), 0.009f, 6);
            c.Box(V(0f, 0.53f, 0.178f), V(0.34f, 0.035f, 0.022f), 0.006f);
            c.Use(Stuff.Cloth, seat); c.Box(V(0f, 0.455f, -0.005f), V(0.37f, 0.05f, 0.35f), 0.022f);
            c.Place = keep;
        }

        static void Padded(Carpenter c, float w, float d, float h, Color k, int seats)
        {
            c.Use(Stuff.Wood, Walnut, 0.5f);
            for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) c.Lathe(V(x * (w - 0.08f), 0f, z * (d - 0.09f)), 8, 0.015f, 0f, 0.028f, 0.04f, 0.02f, 0.09f, 0.03f, 0.13f);
            c.Box(V(0f, 0.17f, 0f), V(w * 2f - 0.04f, 0.09f, d * 2f - 0.06f), 0.015f);
            c.Use(Stuff.Cloth, k);
            c.Box(V(0f, 0.28f, -0.01f), V(w * 2f - 0.12f, 0.18f, d * 2f - 0.1f), 0.04f);
            float each = (w * 2f - 0.34f) / seats;
            for (int i = 0; i < seats; i++) c.Box(V((i - (seats - 1) / 2f) * each, 0.42f, -0.07f), V(each - 0.01f, 0.14f, d * 2f - 0.3f), 0.05f);
            // A buttoned back that leans, with a curved top.
            c.Skin(30, 12, false, (u, v) =>
            {
                float x = (u - 0.5f) * (w * 2f - 0.08f), y = 0.36f + v * (h - 0.36f) * (0.86f + 0.14f * Mathf.Sin(u * Mathf.PI)), puff = Mathf.Sin(u * Mathf.PI * 4f * seats) * Mathf.Sin(v * Mathf.PI * 3f);
                return V(x, y, d - 0.22f + v * 0.05f - 0.03f * Mathf.Abs(puff) + 0.14f * Mathf.Pow(Mathf.Abs(v * 2f - 1f), 8f));
            }, null, w * 2f, h);
            c.Skin(30, 6, false, (u, v) => { float x = (0.5f - u) * (w * 2f - 0.08f); return V(x, 0.2f + v * (0.16f + (h - 0.36f) * (0.86f + 0.14f * Mathf.Sin(u * Mathf.PI))), d - 0.03f); }, null, w * 2f, h);
            for (int x = -1; x <= 1; x += 2)
            {
                c.Box(V(x * (w - 0.1f), 0.42f, -0.02f), V(0.17f, 0.42f, d * 2f - 0.14f), 0.04f);
                c.Bar(V(x * (w - 0.1f), 0.64f, -d + 0.05f), V(x * (w - 0.1f), 0.66f, d - 0.12f), 0.095f, 12);
                c.Use(Stuff.Wood, Walnut, 0.5f); c.Ball(V(x * (w - 0.1f), 0.64f, -d + 0.035f), V(0.05f, 0.05f, 0.02f), 10, 6); c.Use(Stuff.Cloth, k);
            }
            c.Use(Stuff.Wood, Walnut, 0.5f);
            c.Bend(new[] { V(-w + 0.05f, 0.36f + (h - 0.36f) * 0.86f, d - 0.12f), V(0f, h + 0.02f, d - 0.12f), V(w - 0.05f, 0.36f + (h - 0.36f) * 0.86f, d - 0.12f) }, new[] { 0.025f, 0.04f, 0.025f }, 8, 6);
        }

        static void Fireplace(Carpenter c, float w, float d, float h)
        {
            // Marble round a hole of black brick, and a mirror's frame over it with a portrait in it.
            float a = 0.42f, b = 0.72f; // half as wide as the hole, and how tall
            c.Use(Stuff.Plain, C(0.62f, 0.59f, 0.54f), 0.6f);
            for (int k = -1; k <= 1; k += 2) { c.Box(V(k * (w + a) / 2f, h / 2f - 0.05f, 0f), V(w - a, h - 0.1f, d * 2f - 0.05f), 0.01f); c.Box(V(k * (w - 0.13f), h / 2f - 0.08f, -d + 0.02f), V(0.2f, h - 0.24f, 0.07f), 0.016f); c.Box(V(k * (w - 0.13f), 0.08f, -d + 0.01f), V(0.25f, 0.16f, 0.1f), 0.014f); }
            c.Box(V(0f, (b + h - 0.1f) / 2f, 0f), V(a * 2f, h - 0.1f - b, d * 2f - 0.05f), 0.006f);
            c.Box(V(0f, h - 0.17f, -d + 0.03f), V(w * 2f - 0.1f, 0.16f, 0.05f), 0.012f);
            c.Lathe(V(0f, h - 0.17f, -d + 0.02f), 12, 0.001f, -0.07f, 0.06f, -0.04f, 0.07f, 0f, 0.06f, 0.04f, 0.001f, 0.07f);
            c.Box(V(0f, h - 0.055f, -0.02f), V(w * 2f + 0.06f, 0.04f, d * 2f + 0.03f), 0.012f); c.Box(V(0f, h - 0.015f, -0.03f), V(w * 2f + 0.16f, 0.045f, d * 2f + 0.1f), 0.016f);
            c.Use(Stuff.Plain, C(0.09f, 0.07f, 0.06f), 0.1f);
            c.Panel(V(0f, b / 2f, d - 0.02f), V(a, 0f, 0f), V(0f, b / 2f, 0f), Vector3.back);
            for (int k = -1; k <= 1; k += 2) c.Panel(V(k * a, b / 2f, 0f), V(0f, 0f, d), V(0f, b / 2f, 0f), V(-k, 0f, 0f));
            c.Panel(V(0f, b, 0f), V(a, 0f, 0f), V(0f, 0f, d), Vector3.down);
            c.Use(Stuff.Tiles, C(0.4f, 0.36f, 0.32f), 0.4f, 0.2f); c.Box(V(0f, 0.02f, -d - 0.18f), V(w * 2f, 0.045f, 0.4f), 0.01f);
            c.Use(Stuff.Metal, Iron, 0.4f);
            for (int i = 0; i < 9; i++) c.Bar(V(-0.32f + i * 0.08f, 0.05f, -0.16f), V(-0.32f + i * 0.08f, 0.17f, -0.17f), 0.008f, 5);
            c.Bar(V(-0.36f, 0.17f, -0.17f), V(0.36f, 0.17f, -0.17f), 0.01f, 6);
            c.Use(Stuff.Metal, Brass, 0.6f);
            c.Lathe(V(-0.62f, h + 0.008f, -0.02f), 12, 0.05f, 0f, 0.05f, 0.012f, 0.014f, 0.03f, 0.012f, 0.2f, 0.028f, 0.22f, 0.012f, 0.225f); c.Lathe(V(0.62f, h + 0.008f, -0.02f), 12, 0.05f, 0f, 0.05f, 0.012f, 0.014f, 0.03f, 0.012f, 0.2f, 0.028f, 0.22f, 0.012f, 0.225f);
            c.Use(Stuff.Plain, C(0.62f, 0.57f, 0.46f)); foreach (float x in new[] { -0.62f, 0.62f }) c.Lathe(V(x, h + 0.23f, -0.02f), 8, 0.012f, 0f, 0.013f, 0.07f, 0.004f, 0.08f);
            c.Use(Stuff.Portrait, White, 0.4f, 0.31f); c.Panel(V(0f, 2.15f, d - 0.03f), V(0.42f, 0f, 0f), V(0f, 0.56f, 0f), Vector3.back, 0f, 0f, 1f, 1f);
            c.Use(Stuff.Metal, C(0.55f, 0.39f, 0.17f), 0.45f); for (int k = -1; k <= 1; k += 2) { c.Box(V(k * 0.46f, 2.15f, d - 0.05f), V(0.1f, 1.3f, 0.07f), 0.024f); c.Box(V(0f, 2.15f + k * 0.6f, d - 0.05f), V(1.0f, 0.1f, 0.07f), 0.024f); }
        }

        static void Stairs(Carpenter c, float w, float d, Style s)
        {
            const int steps = 18;
            float rise = House.Tall / steps, tread = (w * 2f - 0.1f) / steps, x0 = -w + 0.05f;
            for (int i = 0; i < steps; i++)
            {
                float y = (i + 1) * rise, x = x0 + (i + 0.5f) * tread;
                c.Use(Stuff.Wood, s.Wood, 0.45f);
                c.Box(V(x - 0.015f, y - 0.018f, 0f), V(tread + 0.03f, 0.036f, d * 2f - 0.06f), 0.01f);
                c.Panel(V(x - tread / 2f + 0.004f, y - rise / 2f - 0.018f, 0f), V(0f, 0f, d - 0.05f), V(0f, rise / 2f, 0f), Vector3.left);
                for (int k = -1; k <= 1; k += 2)
                {
                    c.Use(Stuff.Wood, Make(s.Wood, 0.85f), 0.4f);
                    c.Panel(V(x, y / 2f, k * (d - 0.045f)), V(tread / 2f, 0f, 0f), V(0f, y / 2f, 0f), V(0f, 0f, k), x, 0f, x + tread, y);
                    if (i % 2 == 0 || i == steps - 1) c.Lathe(V(x, y, k * (d - 0.08f)), 7, 0.016f, 0f, 0.022f, 0.05f, 0.012f, 0.12f, 0.02f, 0.4f, 0.012f, 0.62f, 0.017f, 0.82f);
                }
                // The carpet.
                c.Use(Stuff.Cloth, C(0.36f, 0.11f, 0.105f));
                c.Panel(V(x - 0.01f, y + 0.004f, 0f), V(tread / 2f + 0.022f, 0f, 0f), V(0f, 0f, 0.48f), Vector3.up);
                c.Panel(V(x - tread / 2f - 0.034f, y - rise / 2f + 0.004f, 0f), V(0f, 0f, 0.48f), V(0f, rise / 2f, 0f), Vector3.left);
            }
            float slope = Mathf.Atan2(rise, tread) * Mathf.Rad2Deg, long2 = Mathf.Sqrt(rise * rise + tread * tread) * steps;
            var keep = c.Place;
            for (int k = -1; k <= 1; k += 2)
            {
                c.Place = keep.On(V(x0 + steps * tread / 2f, House.Tall / 2f + 0.02f, k * (d - 0.03f)), 0f, 0f, slope);
                c.Use(Stuff.Wood, s.Wood, 0.45f); c.Box(Vector3.zero, V(long2, 0.2f, 0.045f), 0.01f);
                c.Place = keep;
                Vector3 a = V(x0 + tread * 0.3f, rise + 0.84f, k * (d - 0.08f)), b = V(x0 + tread * (steps - 0.5f), House.Tall + 0.84f, k * (d - 0.08f));
                c.Use(Stuff.Wood, Black, 0.6f); c.Bar(a, b, 0.036f, 10);
                c.Lathe(V(x0 + 0.02f, 0f, k * (d - 0.08f)), 12, 0.065f, 0f, 0.065f, 0.22f, 0.045f, 0.26f, 0.055f, 0.6f, 0.04f, 0.95f, 0.06f, 1.02f, 0.06f, 1.1f, 0.03f, 1.13f, 0.055f, 1.2f, 0.045f, 1.26f, 0.001f, 1.29f);
            }
            c.Use(Stuff.Wood, Make(s.Wood, 0.85f), 0.4f);
            c.Panel(V(w - 0.045f, House.Tall / 2f, 0f), V(0f, 0f, d - 0.04f), V(0f, House.Tall / 2f, 0f), Vector3.right);
            for (int i = 0; i < 2; i++) for (int k = 0; k < 3; k++) c.Box(V(w - 0.04f, 0.55f + k * 0.98f, (i - 0.5f) * 0.76f), V(0.03f, 0.8f, 0.6f), 0.012f);
            // Somebody has nailed it shut.
            foreach (var (y, turn) in new[] { (0.62f, 7f), (1.02f, -9f), (1.45f, 4f) })
            {
                c.Place = keep.On(V(x0 - 0.045f + (y - 0.3f) * 0.02f, y, 0f), turn);
                c.Use(Stuff.Wood, C(0.40f, 0.33f, 0.25f), 0.1f); c.Box(Vector3.zero, V(0.028f, 0.17f, d * 2f + 0.1f), 0.004f);
                c.Use(Stuff.Metal, Iron, 0.5f); foreach (float z in new[] { -0.76f, -0.8f, 0.76f, 0.8f }) c.Ball(V(-0.016f, Mathf.Sign(z) * 0.03f, z), V(0.008f, 0.012f, 0.012f), 6, 4);
            }
            c.Place = keep;
        }

        /// <summary>A statue under a dust sheet. In this light, one more person in the room.</summary>
        static void Sheeted(Carpenter c, int seed)
        {
            float lean = (Carpenter.Odd(seed, 1f) - 0.5f) * 0.1f, arm = Carpenter.Odd(seed, 2f), tall = 1.95f + 0.1f * Carpenter.Odd(seed, 3f);
            c.Use(Stuff.Cloth, Sheet, 0f, 0.2f);
            c.Skin(64, 34, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, y = v * tall;
                // Head, shoulders, then folds that open out towards the floor.
                float head = 0.125f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((y - (tall - 0.17f)) / 0.17f, 2f)));
                float body = Mathf.Lerp(0.36f, 0.21f, Mathf.Pow(Mathf.Clamp01(y / 1.45f), 0.8f)) * Mathf.Clamp01(1f - Mathf.Pow(Mathf.Clamp01((y - 1.35f) / 0.3f), 2f));
                float r = Mathf.Max(head, Mathf.Max(body, y < tall - 0.15f ? 0.1f : 0f)), low = 1f - Mathf.Clamp01(y / 1.4f);
                r *= 1f + (0.13f * Mathf.Sin(a * 9f + seed + 1.5f * Mathf.Sin(y * 1.7f)) + 0.07f * Mathf.Sin(a * 17f + seed * 2f + y)) * (0.12f + low) + 0.02f * Mathf.Sin(a * 5f + y * 9f);
                // An arm held up under it.
                float reach = 0.24f * arm * Mathf.Exp(-Mathf.Pow((y - 1.12f) * 3.4f, 2f)) * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(a + 1.3f)), 5f);
                return V(Mathf.Cos(a) * (r * 1.12f + reach) + lean * y, y + 0.012f * Mathf.Sin(a * 9f + seed) * low, Mathf.Sin(a) * (r * 0.92f + reach) - 0.02f * y);
            }, null, 2f, tall);
        }

        static void Mask(Carpenter c, Vector3 at, int n)
        {
            var keep = c.Place;
            c.Place = keep.On(at, -70f, 180f + (n - 1.5f) * 6f);
            var k = n == 0 ? C(0.70f, 0.66f, 0.56f) : n == 1 ? C(0.42f, 0.24f, 0.13f) : n == 2 ? C(0.66f, 0.50f, 0.18f) : C(0.12f, 0.10f, 0.10f);
            c.Use(n == 2 ? Stuff.Metal : Stuff.Plain, k, 0.45f);
            c.Skin(22, 18, true, (u, v) =>
            {
                float a = v * Mathf.PI, b = u * Mathf.PI * 2f, x = Mathf.Sin(a) * Mathf.Cos(b), y = -Mathf.Cos(a), z = Mathf.Sin(a) * Mathf.Sin(b);
                float push = z > 0f ? 0.03f * Mathf.Exp(-(x * x * 40f + (y + 0.05f) * (y + 0.05f) * 9f)) : 0f;
                foreach (int s in new[] { -1, 1 }) if (z > 0f) push -= 0.03f * Mathf.Exp(-(Mathf.Pow((x - s * 0.36f) * 5f, 2f) + Mathf.Pow((y - 0.18f) * 8f, 2f)));
                if (z > 0f) push -= 0.03f * Mathf.Exp(-(Mathf.Pow(x * 4f, 2f) + Mathf.Pow((y + 0.5f) * 9f, 2f)));
                return V(x * 0.095f * (1f - 0.25f * Mathf.Max(0f, -y)), y * 0.135f, z * 0.05f + push);
            }, (u, v) =>
            {
                float a = v * Mathf.PI, b = u * Mathf.PI * 2f, x = Mathf.Sin(a) * Mathf.Cos(b), y = -Mathf.Cos(a), z = Mathf.Sin(a) * Mathf.Sin(b);
                bool hole = z > 0f && (Mathf.Pow((Mathf.Abs(x) - 0.36f) * 6f, 2f) + Mathf.Pow((y - 0.18f) * 11f, 2f) < 1f || Mathf.Pow(x * 4f, 2f) + Mathf.Pow((y + 0.5f) * 10f, 2f) < 1f);
                var q = hole ? C(0.015f, 0.012f, 0.012f) : k; q.a = 0.45f; return q;
            });
            c.Place = keep;
        }

        static void Bed(Carpenter c, float w, float d, Color linen, Color cover, Color wood, bool posts)
        {
            // Its head is at +z.
            c.Use(Stuff.Wood, wood, 0.45f);
            c.Box(V(0f, 0.27f, 0f), V(w * 2f - 0.06f, 0.18f, d * 2f - 0.06f), 0.012f);
            c.Box(V(0f, posts ? 0.85f : 0.65f, d - 0.03f), V(w * 2f - 0.08f, posts ? 1.0f : 0.6f, 0.05f), 0.016f); c.Box(V(0f, 0.45f, -d + 0.03f), V(w * 2f - 0.08f, 0.34f, 0.05f), 0.016f);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    float tall = posts ? 2.3f : z > 0 ? 1.0f : 0.72f;
                    c.Use(Stuff.Wood, wood, 0.45f);
                    c.Lathe(V(x * (w - 0.05f), 0f, z * (d - 0.05f)), 10, 0.045f, 0f, 0.05f, 0.1f, 0.035f, 0.16f, 0.05f, 0.24f, 0.05f, 0.42f, 0.03f, 0.55f, 0.042f, tall * 0.6f, 0.026f, tall - 0.05f, 0.04f, tall, 0.001f, tall + 0.04f);
                }
            c.Use(Stuff.Cloth, linen); c.Box(V(0f, 0.45f, 0f), V(w * 2f - 0.1f, 0.2f, d * 2f - 0.1f), 0.06f);
            int heads = posts ? 2 : 1;
            for (int i = 0; i < heads; i++) c.Ball(V((i - (heads - 1) / 2f) * w * 0.9f, 0.6f, d - 0.3f), V(w * (posts ? 0.42f : 0.72f), 0.09f, 0.19f), 16, 9);
            // Slept in, and thrown back.
            c.Use(Stuff.Cloth, cover);
            c.Skin(36, 26, false, (u, v) =>
            {
                float x = (u - 0.5f) * 2f * (w + 0.03f), z = -d + 0.02f + v * (d * 1.45f) + 0.12f * u, over = Mathf.Max(0f, Mathf.Abs(x) - (w - 0.07f)) * 6f;
                float body = 0.07f * Mathf.Exp(-Mathf.Pow((u - 0.3f) * 7f, 2f)) * Mathf.SmoothStep(0f, 1f, v * 3f) * Mathf.SmoothStep(1f, 0.5f, v);
                return V(x, 0.575f + body + 0.012f * Mathf.Sin(u * 23f + v * 9f) * Mathf.Sin(v * 17f + u * 5f) - over * 0.42f + 0.05f * Mathf.Exp(-Mathf.Pow((v - 0.97f) * 20f, 2f)), z);
            }, null, w * 2f, d * 1.5f, both: true);
            if (!posts) return;
            c.Use(Stuff.Wood, wood, 0.45f);
            for (int k = -1; k <= 1; k += 2) { c.Box(V(0f, 2.3f, k * (d - 0.05f)), V(w * 2f, 0.07f, 0.06f), 0.014f); c.Box(V(k * (w - 0.05f), 2.3f, 0f), V(0.06f, 0.07f, d * 2f), 0.014f); }
            // Torn hangings.
            for (int side = 0; side < 4; side++)
            {
                bool x = side < 2;
                float s = side % 2 == 0 ? 1f : -1f, len = x ? d : w;
                if (side == 3) continue;
                c.Use(Stuff.Cloth, Make(cover, 0.75f), 0f, 0.35f);
                c.Skin(48, 6, false, (u, v) =>
                {
                    float along = (u - 0.5f) * 2f * len, fold = 0.022f * Mathf.Sin(u * 55f), y = 2.28f - (1f - v) * (0.3f + 0.05f * Mathf.Sin(u * 24f) + 0.09f * Carpenter.Odd(Mathf.Floor(u * 16f), side));
                    return x ? V(s * (w - 0.02f) + fold, y, along) : V(along, y, s * (d - 0.02f) + fold);
                }, null, len * 2f, 0.4f, both: true);
                for (int e = -1; e <= 1; e += 2)
                    if (x || side == 2)
                        c.Skin(18, 12, false, (u, v) =>
                        {
                            float wide = 0.34f - 0.1f * Mathf.Sin(v * Mathf.PI), along = e * (len - 0.06f - (u * wide)), fold = 0.03f * Mathf.Sin(u * 24f + v * 3f), y = 0.35f + v * 1.9f;
                            return x ? V(s * (w - 0.03f) + fold, y, along) : V(along, y, s * (d - 0.03f) + fold);
                        }, null, 0.6f, 1.9f, both: true);
            }
        }

        static void Horse(Carpenter c)
        {
            // Along z, its head at -z.
            Color coat = C(0.60f, 0.55f, 0.46f), red = C(0.45f, 0.1f, 0.08f);
            c.Use(Stuff.Wood, red, 0.35f);
            for (int k = -1; k <= 1; k += 2) c.Bend(new[] { V(k * 0.15f, 0.14f, -0.5f), V(k * 0.15f, 0.02f, -0.22f), V(k * 0.15f, 0.02f, 0.22f), V(k * 0.15f, 0.14f, 0.5f) }, new[] { 0.024f, 0.028f, 0.028f, 0.024f }, 8, 5);
            foreach (float z in new[] { -0.26f, 0.26f }) c.Box(V(0f, 0.07f, z), V(0.34f, 0.025f, 0.06f), 0.006f);
            c.Use(Stuff.Wood, coat, 0.35f);
            c.Tube(new[] { V(0f, 0.5f, -0.24f), V(0f, 0.5f, -0.1f), V(0f, 0.49f, 0.1f), V(0f, 0.52f, 0.25f) }, new[] { 0.1f, 0.125f, 0.12f, 0.09f }, 14, 1.1f);
            for (int k = -1; k <= 1; k += 2) { c.Bend(new[] { V(k * 0.06f, 0.46f, -0.2f), V(k * 0.12f, 0.28f, -0.3f), V(k * 0.15f, 0.08f, -0.28f) }, new[] { 0.05f, 0.03f, 0.024f }, 8); c.Bend(new[] { V(k * 0.06f, 0.46f, 0.2f), V(k * 0.12f, 0.28f, 0.27f), V(k * 0.15f, 0.08f, 0.3f) }, new[] { 0.05f, 0.03f, 0.024f }, 8); }
            c.Bend(new[] { V(0f, 0.54f, -0.2f), V(0f, 0.7f, -0.32f), V(0f, 0.84f, -0.36f) }, new[] { 0.09f, 0.065f, 0.055f }, 10);
            c.Bend(new[] { V(0f, 0.87f, -0.32f), V(0f, 0.83f, -0.44f), V(0f, 0.75f, -0.54f) }, new[] { 0.055f, 0.05f, 0.034f }, 10);
            for (int k = -1; k <= 1; k += 2) { c.Tube(new[] { V(k * 0.03f, 0.89f, -0.33f), V(k * 0.045f, 0.97f, -0.32f) }, new[] { 0.018f, 0.001f }, 6); c.Use(Stuff.Plain, C(0.01f, 0.01f, 0.01f), 0.9f); c.Ball(V(k * 0.044f, 0.845f, -0.41f), V(0.012f, 0.014f, 0.014f), 8, 6); c.Use(Stuff.Wood, coat, 0.35f); }
            c.Use(Stuff.Hair, C(0.14f, 0.09f, 0.06f));
            for (int i = 0; i < 16; i++) { float t = i / 15f; var root = Vector3.Lerp(V(0f, 0.92f, -0.33f), V(0f, 0.6f, -0.2f), t); float k = i % 2 == 0 ? 1f : -1f; c.Bend(new[] { root, root + V(k * 0.05f, 0.0f, 0.05f), root + V(k * 0.085f, -0.1f, 0.06f) }, new[] { 0.016f, 0.014f, 0.002f }, 5, 3); }
            for (int i = 0; i < 9; i++) { float o = Carpenter.Odd(i, 2f) - 0.5f; c.Bend(new[] { V(0f, 0.56f, 0.3f), V(o * 0.08f, 0.5f, 0.42f), V(o * 0.16f, 0.24f + 0.08f * o, 0.44f) }, new[] { 0.018f, 0.018f, 0.003f }, 5, 4); }
            c.Use(Stuff.Cloth, red); c.Skin(16, 8, false, (u, v) => { float a = (u - 0.5f) * 2.6f; return V(Mathf.Sin(a) * 0.137f, 0.49f + Mathf.Cos(a) * 0.145f, -0.1f + v * 0.22f); }, null, 0.4f, 0.22f, both: true);
            c.Use(Stuff.Wood, red, 0.35f); c.Bar(V(-0.12f, 0.8f, -0.33f), V(0.12f, 0.8f, -0.33f), 0.012f);
        }

        static void Doll(Carpenter c, Vector3 at, float yaw)
        {
            var keep = c.Place;
            c.Place = keep.On(at, 0f, yaw);
            c.Use(Stuff.Cloth, C(0.46f, 0.36f, 0.44f));
            c.Skin(20, 8, true, (u, v) => { float a = u * Mathf.PI * 2f, r = Mathf.Lerp(0.09f, 0.03f, Mathf.Sqrt(v)) * (1f + 0.1f * Mathf.Sin(a * 8f) * (1f - v)); return V(Mathf.Cos(a) * r, v * 0.2f, Mathf.Sin(a) * r); }, null, 0.4f, 0.2f);
            c.Use(Stuff.Plain, C(0.72f, 0.62f, 0.54f), 0.7f); c.Ball(V(0f, 0.25f, 0f), V(0.045f, 0.052f, 0.046f), 12, 9);
            for (int k = -1; k <= 1; k += 2) { c.Use(Stuff.Plain, C(0.72f, 0.62f, 0.54f), 0.7f); c.Bend(new[] { V(k * 0.035f, 0.17f, 0f), V(k * 0.075f, 0.12f, -0.03f), V(k * 0.07f, 0.06f, -0.08f) }, new[] { 0.014f, 0.011f, 0.011f }, 6); c.Bar(V(k * 0.03f, 0.03f, -0.05f), V(k * 0.04f, 0.01f, -0.17f), 0.014f); c.Use(Stuff.Plain, C(0.01f, 0.01f, 0.01f), 0.95f); c.Ball(V(k * 0.017f, 0.257f, -0.041f), V(0.0085f, 0.01f, 0.006f), 8, 6); }
            c.Use(Stuff.Hair, C(0.2f, 0.1f, 0.05f)); for (int i = 0; i < 22; i++) { float a = i * Mathf.PI / 11f; if (Mathf.Sin(a) < -0.75f) continue; c.Bend(new[] { V(0f, 0.3f, 0f), V(Mathf.Cos(a) * 0.046f, 0.28f, Mathf.Sin(a) * 0.046f), V(Mathf.Cos(a) * 0.056f, 0.19f, Mathf.Sin(a) * 0.054f) }, new[] { 0.012f, 0.012f, 0.004f }, 5, 3); }
            c.Place = keep;
        }

        static void Dollhouse(Carpenter c, float w, float d)
        {
            c.Use(Stuff.Wood, C(0.5f, 0.36f, 0.24f), 0.3f); c.Box(V(0f, 0.2f, 0f), V(w * 2f, 0.04f, d * 2f), 0.008f); for (int k = -1; k <= 1; k += 2) for (int z = -1; z <= 1; z += 2) c.Box(V(k * (w - 0.04f), 0.1f, z * (d - 0.04f)), V(0.04f, 0.2f, 0.04f), 0.006f);
            c.Use(Stuff.Wood, C(0.58f, 0.52f, 0.46f), 0.25f); c.Box(V(0f, 0.5f, 0.02f), V(w * 2f - 0.1f, 0.56f, d * 2f - 0.12f), 0.004f);
            float front = -d + 0.078f;
            for (int row = 0; row < 2; row++)
                for (int k = -2; k <= 2; k++)
                {
                    if (row == 0 && k == 0) { c.Use(Stuff.Wood, C(0.3f, 0.09f, 0.08f), 0.4f); c.Box(V(0f, 0.31f, front), V(0.1f, 0.17f, 0.014f), 0.003f); continue; }
                    bool lit = row == 1 && k == 1; // somebody's in
                    c.Use(lit ? Stuff.Glow : Stuff.Plain, lit ? C(0.9f, 0.55f, 0.2f) : C(0.02f, 0.025f, 0.03f), 0.8f, 9f);
                    c.Panel(V(k * 0.165f, 0.37f + row * 0.26f, front - 0.004f), V(0.04f, 0f, 0f), V(0f, 0.055f, 0f), Vector3.back);
                    c.Use(Stuff.Wood, White, 0.3f); c.Box(V(k * 0.165f, 0.37f + row * 0.26f, front - 0.006f), V(0.006f, 0.12f, 0.006f), 0.001f); c.Box(V(k * 0.165f, 0.37f + row * 0.26f, front - 0.006f), V(0.09f, 0.006f, 0.006f), 0.001f); c.Box(V(k * 0.165f, 0.305f + row * 0.26f, front - 0.008f), V(0.11f, 0.012f, 0.02f), 0.002f);
                }
            c.Use(Stuff.Wood, C(0.2f, 0.2f, 0.24f), 0.2f);
            var keep = c.Place;
            for (int k = -1; k <= 1; k += 2) { c.Place = keep.On(V(0f, 0.93f, k * 0.125f + 0.02f), k * 48f); c.Box(Vector3.zero, V(w * 2f, 0.018f, 0.38f), 0.004f); c.Place = keep; }
            c.Use(Stuff.Wood, C(0.58f, 0.52f, 0.46f), 0.25f);
            for (int k = -1; k <= 1; k += 2) { float x = k * (w - 0.05f); int a = c.Point(V(x, 0.78f, -d + 0.08f), V(k, 0f, 0f), 0f, 0f), b = c.Point(V(x, 0.78f, d - 0.04f), V(k, 0f, 0f), 0.4f, 0f), e = c.Point(V(x, 1.05f, 0.02f), V(k, 0f, 0f), 0.2f, 0.3f); c.Triangle(a, b, e); }
            c.Use(Stuff.Plain, C(0.35f, 0.16f, 0.12f)); c.Box(V(0.3f, 1.05f, 0.08f), V(0.07f, 0.2f, 0.07f), 0.004f);
        }

        /// <summary>What lies about, and what's on the walls that a rule can't put there.</summary>
        static void Clutter(Carpenter c, Place room)
        {
            c.Place = Pose.None;
            switch (room)
            {
                case Place.Foyer:
                {
                    // The front door: two heavy leaves, a chain and a padlock. Nobody's leaving.
                    float z = -House.North + House.WallHalf;
                    c.Put(V(-0.5f, 0f, z));
                    c.Use(Stuff.Wood, Make(Walnut, 0.8f), 0.5f);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        c.Box(V(k * 0.5f, 1.2f, 0.03f), V(0.98f, 2.4f, 0.06f), 0.01f);
                        foreach (var (y, h) in new[] { (0.45f, 0.62f), (1.55f, 1.3f) }) c.Box(V(k * 0.5f, y, 0.065f), V(0.66f, h, 0.03f), 0.016f);
                        c.Box(V(k * 1.08f, 1.26f, 0.05f), V(0.2f, 2.52f, 0.12f), 0.016f);
                        c.Use(Stuff.Metal, Iron, 0.5f); c.Skin(18, 7, true, (u, v) => { float a = u * Mathf.PI * 2f, b = -v * Mathf.PI * 2f, q = 0.07f + Mathf.Cos(b) * 0.011f; return V(k * 0.2f + Mathf.Cos(a) * q, 1.05f + Mathf.Sin(a) * q, 0.1f + Mathf.Sin(b) * 0.011f); });
                        c.Use(Stuff.Wood, Make(Walnut, 0.8f), 0.5f);
                    }
                    c.Box(V(0f, 2.55f, 0.06f), V(2.5f, 0.2f, 0.16f), 0.02f);
                    c.Use(Stuff.Metal, Iron, 0.55f);
                    for (int s = 0; s < 3; s++)
                        for (int i = 0; i < 15; i++)
                        {
                            float t = i / 14f, x = Mathf.Lerp(-0.62f, 0.62f, t), y = 1.05f + (s - 1) * 0.13f * (1f - 2f * t) - 0.12f * Mathf.Sin(t * Mathf.PI) + (s == 1 ? 0.02f : 0f);
                            var keep = c.Place;
                            c.Place = keep.On(V(x, y, 0.13f + s * 0.012f), i % 2 * 90f, 0f, (s - 1) * -12f);
                            c.Skin(10, 5, true, (u, v) => { float a = u * Mathf.PI * 2f, b = -v * Mathf.PI * 2f; return V(Mathf.Cos(a) * (0.05f + Mathf.Cos(b) * 0.01f), Mathf.Sin(a) * (0.03f + Mathf.Cos(b) * 0.01f), Mathf.Sin(b) * 0.01f); });
                            c.Place = keep;
                        }
                    c.Use(Stuff.Metal, Brass, 0.55f); c.Box(V(0f, 0.8f, 0.17f), V(0.13f, 0.12f, 0.045f), 0.012f);
                    break;
                }
                case Place.Library:
                    for (int i = 0; i < 9; i++) { float a = i * 2.1f; Book(c, V(-9.4f + 0.45f * Mathf.Cos(a) * Carpenter.Odd(i, 4f), 0.022f + (i > 6 ? 0.04f : 0f), 6.2f + 1.4f * (Carpenter.Odd(i, 5f) - 0.3f)), i * 57f, Carpenter.Odd(i, 6f) > 0.5f ? C(0.3f, 0.09f, 0.07f) : C(0.09f, 0.14f, 0.2f)); }
                    break;
                case Place.Nursery:
                    // Bricks that spell nothing good.
                    for (int i = 0; i < 9; i++) { c.Put(V(-8.4f + 0.7f * Carpenter.Odd(i, 1f), 0.05f, -6.1f - 0.8f * Carpenter.Odd(i, 2f)), i * 37f); c.Use(Stuff.Wood, i % 3 == 0 ? C(0.5f, 0.16f, 0.13f) : i % 3 == 1 ? C(0.2f, 0.32f, 0.42f) : C(0.56f, 0.46f, 0.2f), 0.35f); c.Box(Vector3.zero, V(0.09f, 0.09f, 0.09f), 0.006f); }
                    c.Put(V(-6.9f, 0f, -5.9f)); c.Use(Stuff.Plain, C(0.45f, 0.13f, 0.12f), 0.6f); c.Ball(V(0f, 0.11f, 0f), V(0.11f, 0.11f, 0.11f), 18, 12);
                    break;
                case Place.Dining:
                    c.Put(V(-2.6f, 0f, 5.2f)); // the chair that's missing at the table
                    { var keep = c.Place; c.Place = keep.On(V(0f, 0.21f, 0f), 90f, 35f); Chair(c, V(0f, 0f, 0f), 0f, Walnut, C(0.42f, 0.11f, 0.11f)); c.Place = keep; }
                    break;
            }
        }
    }
}
