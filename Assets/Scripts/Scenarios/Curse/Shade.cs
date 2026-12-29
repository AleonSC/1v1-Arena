using System.Collections.Generic;
using Cursed.Sim;
using UnityEngine;

namespace Cursed
{
    /// <summary>
    /// Shadows, worked out here rather than by Unity: there are more lamps in the house than it could cast shadows from.
    /// Whatever has been left on doesn't move, so what each of those can see is worked out once (Bake). The lights of the players' cameras do: every frame, Look
    /// goes round each of them and measures how far their light gets. Plain arrays, so it can work on another thread.
    /// </summary>
    public static class Shade
    {
        // As in CurseLit.cginc.
        public const int Tile = 128, Across = 4, Size = Tile * Across, Angles = 1024;
        /// <summary>How far a lamp's map reaches to each side, and a player's light.</summary>
        public const float Reach = 8f, CarryReach = 6f;

        // ---------------------------------------------------------------- the lamps

        /// <summary>
        /// For each lamp a tile that shows the house from above. r: how much of the lamp can be seen from a spot on the
        /// floor there, g: from a metre up, a: from above most furniture. b: the door its light comes through, if it's in another
        /// room (15 for each, 0 = none).
        /// </summary>
        public static Color32[] Bake()
        {
            var map = new Color32[Size * Size];
            System.Threading.Tasks.Parallel.For(0, House.Lamps.Length, i => Bake(i, map));
            return map;
        }

        static void Bake(int index, Color32[] map)
        {
            var lamp = House.Lamps[index];
            var at = new Vector2(lamp.At.x, lamp.At.z);
            var near = new List<Solid>();
            foreach (var s in House.Walls) if (Close(s, at, Reach + 1f)) near.Add(s);
            int walls = near.Count;
            foreach (var s in House.Solids) if (Close(s, at, Reach + 1f) && !(House.Meet(s, at, new Vector2(1e-5f, 0f)) < 1f && s.High > lamp.At.y)) near.Add(s);
            var room = House.Rooms[(int)lamp.Room];
            float wide = lamp.Kind == LampKind.Television ? 0.22f : 0.11f;
            const int rays = 8;
            int x0 = index % Across * Tile, y0 = index / Across * Tile;
            var from = new Vector2[rays];
            for (int k = 0; k < rays; k++) { float a = k * 2.39996f, r = wide * Mathf.Sqrt((k + 0.5f) / rays); from[k] = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }

            for (int y = 0; y < Tile; y++)
                for (int x = 0; x < Tile; x++)
                {
                    var p = at + new Vector2((x + 0.5f) / Tile * 2f - 1f, (y + 0.5f) / Tile * 2f - 1f) * Reach;
                    if ((p - at).sqrMagnitude > Reach * Reach * 1.05f || Mathf.Abs(p.x) > House.East || Mathf.Abs(p.y) > House.North) continue;
                    int low = 0, high = 0, over = 0;
                    for (int k = 0; k < rays; k++)
                    {
                        var d = p - from[k];
                        bool l = true, h = true, o = true;
                        for (int s = 0; s < near.Count && (l || h || o); s++)
                        {
                            float enter = House.Meet(near[s], from[k], d, out float leave);
                            if (enter >= 1f) continue;
                            if (s < walls) { l = h = o = false; break; }
                            float top = near[s].High;
                            // The ray is lowest where it leaves.
                            if (l && Mathf.Lerp(lamp.At.y, 0.02f, leave) < top) l = false;
                            if (h && Mathf.Min(Mathf.Lerp(lamp.At.y, 1f, leave), Mathf.Lerp(lamp.At.y, 1f, enter)) < top) h = false;
                            if (o && Mathf.Min(Mathf.Lerp(lamp.At.y, 2f, leave), Mathf.Lerp(lamp.At.y, 2f, enter)) < top) o = false;
                        }
                        if (l) low++;
                        if (h) high++;
                        if (o) over++;
                    }
                    int door = -1;
                    if ((low > 0 || high > 0 || over > 0) && (p.x < room.Min.x || p.x > room.Max.x || p.y < room.Min.y || p.y > room.Max.y)) door = Through(at, p, room);
                    map[(y0 + y) * Size + x0 + x] = new Color32((byte)(low * 255 / rays), (byte)(high * 255 / rays), (byte)((door + 1) * 15), (byte)(over * 255 / rays));
                }
        }

        /// <summary>The door in this room's walls that the line from a to b goes out by.</summary>
        static int Through(Vector2 a, Vector2 b, Room room)
        {
            int best = -1;
            float near = float.MaxValue;
            for (int i = 0; i < House.Doors.Length; i++)
            {
                var d = House.Doors[i];
                float along = d.Across ? (d.At.x - a.x) / (b.x - a.x) : (d.At.y - a.y) / (b.y - a.y);
                if (!(along > 0f && along < 1f)) continue;
                var p = Vector2.Lerp(a, b, along);
                float off = Mathf.Abs(d.Across ? p.y - d.At.y : p.x - d.At.x);
                if (off < House.DoorHalf + 0.1f && along < near) { near = along; best = i; }
            }
            return best;
        }

        static bool Close(in Solid s, Vector2 p, float reach)
        {
            float x = Mathf.Max(0f, Mathf.Abs(p.x - s.At.x) - s.Half.x), y = Mathf.Max(0f, Mathf.Abs(p.y - s.At.y) - s.Half.y);
            return x * x + y * y < reach * reach;
        }

        // ---------------------------------------------------------------- the players' lights

        /// <summary>Light doesn't get over anything taller than this.</summary>
        const float Tall = 1.3f;

        /// <summary>
        /// Goes all the way round a light. For each angle, in row `row` of a picture as wide as Angles. r: 1 / how far to the
        /// nearest wall or tall thing. b: how tall the nearest low thing is, and a and g: 1 / how far to where it starts and ends. Light from below its top goes up over it.
        /// </summary>
        public static void Look(Vector3 light, float[] shut, Vector4[] into, int row)
        {
            var at = new Vector2(light.x, light.z);
            int start = row * Angles;
            for (int i = 0; i < Angles; i++) into[start + i] = new Vector4(1f / 30f, 0f, 0f, 0f);
            foreach (var s in House.Walls) if (Close(s, at, CarryReach)) Mark(s, at, true, into, start);
            foreach (var s in House.Solids) if (Close(s, at, CarryReach)) Mark(s, at, s.High > Tall, into, start);
            for (int i = 0; i < House.Doors.Length; i++)
            {
                if ((House.Doors[i].At - at).sqrMagnitude > CarryReach * CarryReach) continue;
                for (int side = -1; side <= 1; side += 2) { Leaf(i, side, shut[i], out var a, out var b); Mark(a, b, at, into, start); }
            }
        }

        /// <summary>One of a double door's leaves, from its hinge to its edge. They open into room A.</summary>
        public static void Leaf(int door, int side, float shut, out Vector2 hinge, out Vector2 edge)
        {
            var d = House.Doors[door];
            Vector2 along = d.Across ? new Vector2(0f, 1f) : new Vector2(1f, 0f), into = Into(door);
            float a = (1f - shut) * 98f * Mathf.Deg2Rad;
            hinge = d.At + along * side * (House.DoorHalf - 0.03f) + into * 0.07f;
            edge = hinge + (along * -side * Mathf.Cos(a) + into * Mathf.Sin(a)) * (House.DoorHalf - 0.04f);
        }

        /// <summary>The way a door's leaves swing.</summary>
        public static Vector2 Into(int door)
        {
            var d = House.Doors[door];
            var to = House.Rooms[(int)d.A].Middle - d.At;
            return d.Across ? new Vector2(Mathf.Sign(to.x), 0f) : new Vector2(0f, Mathf.Sign(to.y));
        }

        static void Mark(in Solid s, Vector2 at, bool tall, Vector4[] into, int start)
        {
            // The angles it can be at.
            var to = s.At - at;
            int from = 0, count = Angles;
            float reach = s.Round ? s.Half.x : s.Half.magnitude;
            if (to.magnitude > reach + 0.01f)
            {
                float middle = Mathf.Atan2(to.y, to.x), least = 0f, most = 0f;
                if (s.Round) { most = Mathf.Asin(Mathf.Min(1f, reach / to.magnitude)); least = -most; }
                else
                    for (int c = 0; c < 4; c++)
                    {
                        float x = to.x + ((c & 1) == 0 ? -s.Half.x : s.Half.x), y = to.y + ((c & 2) == 0 ? -s.Half.y : s.Half.y);
                        float off = Mathf.DeltaAngle(middle * Mathf.Rad2Deg, Mathf.Atan2(y, x) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                        least = Mathf.Min(least, off); most = Mathf.Max(most, off);
                    }
                from = Mathf.FloorToInt((middle + least) / (Mathf.PI * 2f) * Angles) - 1;
                count = Mathf.CeilToInt((most - least) / (Mathf.PI * 2f) * Angles) + 3;
            }
            for (int k = 0; k < count && k < Angles; k++)
            {
                int i = ((from + k) % Angles + Angles) % Angles;
                float a = (i + 0.5f) * Mathf.PI * 2f / Angles;
                float enter = House.Meet(s, at, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * CarryReach, out float leave);
                if (enter >= 1f) continue;
                enter = 1f / Mathf.Max(enter * CarryReach, 0.05f); leave = 1f / Mathf.Max(leave * CarryReach, 0.05f);
                var v = into[start + i];
                if (tall) v.x = Mathf.Max(v.x, enter);
                else if (enter > v.w) { v.w = enter; v.y = leave; v.z = s.High; }
                into[start + i] = v;
            }
        }

        /// <summary>A door leaf.</summary>
        static void Mark(Vector2 a, Vector2 b, Vector2 at, Vector4[] into, int start)
        {
            Vector2 p = a - at, q = b - at, along = b - a;
            float first = Mathf.Atan2(p.y, p.x), span = Mathf.DeltaAngle(first * Mathf.Rad2Deg, Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            if (span < 0f) { first += span; span = -span; }
            int from = Mathf.CeilToInt(first / (Mathf.PI * 2f) * Angles - 0.5f), count = Mathf.FloorToInt(span / (Mathf.PI * 2f) * Angles) + 1;
            for (int k = 0; k < count; k++)
            {
                int i = ((from + k) % Angles + Angles) % Angles;
                float t = (i + 0.5f) * Mathf.PI * 2f / Angles, x = Mathf.Cos(t), y = Mathf.Sin(t), cross = x * along.y - y * along.x;
                if (Mathf.Abs(cross) < 1e-5f) continue;
                float far = (p.x * along.y - p.y * along.x) / cross;
                if (far < 0.05f) continue;
                into[start + i].x = Mathf.Max(into[start + i].x, 1f / far);
            }
        }
    }
}
