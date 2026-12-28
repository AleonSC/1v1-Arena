using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Where the whole room is seen from, and the bedroom. In front, where a wall is missing, the camera stands outside and looks in through that
    /// gap, and it never shows what's next to the gap, over it or under it: there's nothing there.
    /// </summary>
    public static class Lookout
    {
        /// <summary>How close it gets to the ceiling, and to the near wall once it's inside, where that wall is back in its place.</summary>
        public const float Under = 0.1f, Inside = 0.12f;
        /// <summary>From there on the near wall is shown.</summary>
        public const float Shut = -Floor.Deep + 0.05f;

        /// <summary>Where a wall is missing: from where to where, how high, and how far back.</summary>
        public readonly struct Gap
        {
            public readonly float Left, Right, Tall, At;

            public Gap(float left, float right, float tall, float at) { Left = left; Right = right; Tall = tall; At = at; }
        }

        /// <summary>The living room's, from there on to the right: at the kitchen's end, or at the wall between.</summary>
        public static Gap Front(float left) => new Gap(left, Floor.Wide, Floor.Tall, -Floor.Deep);
        /// <summary>The bedroom's.</summary>
        public static Gap Bedroom => new Gap(Floor.BedLeft, Floor.BedRight, Floor.BedTall, Floor.BedNear);

        /// <summary>How wide and how deep it is next to what it was at first.</summary>
        static float Wider => (Floor.BedRight - Floor.BedLeft) / (Floor.BedRight - Sim.Plan.Start.Left);
        static float Longer => (Floor.BedFar - Floor.BedNear) / (Floor.BedFar - Sim.Plan.Start.Near);

        /// <summary>The bedroom from there: low enough that whoever stands right at the front has their feet in the picture. The same picture as Art/Den/look.py bedroom.</summary>
        public static void Bed(float aspect, out Vector3 at, out Vector3 look, out float fov)
        {
            float mid = (Floor.BedLeft + Floor.BedRight) / 2f;
            at = new Vector3(mid, 1.62f, Floor.BedNear - 2.15f * Wider);
            look = new Vector3(mid, 0.72f, Floor.BedFar - 0.85f);
            fov = Mathf.Clamp(2f * Mathf.Atan(0.76f / aspect) * Mathf.Rad2Deg, 34f, 75f);
            Keep(ref at, ref look, fov, aspect, Bedroom);
        }

        /// <summary>The bedroom for whoever arranges it: from right under the ceiling, to see the floor between the things on it.</summary>
        public static void Above(float aspect, out Vector3 at, out Vector3 look, out float fov)
        {
            float mid = (Floor.BedLeft + Floor.BedRight) / 2f;
            at = new Vector3(mid, Floor.BedTall - Under + 0.5f * (Longer - 1f), Floor.BedNear - 1.45f * Wider);
            look = new Vector3(mid, 0.10f, Floor.BedNear + 1.15f * Longer);
            fov = Mathf.Clamp(2f * Mathf.Atan(0.92f / aspect) * Mathf.Rad2Deg, 48f, 78f);
        }

        /// <summary>
        /// Round the room: outside it in front, and along the other walls on the inside. yaw: how far it's been turned, in degrees. rise: how much
        /// higher it is. mid: where everybody is. front: how far back it goes. roof: how high up.
        /// </summary>
        public static void Orbit(ref Vector3 at, ref Vector3 look, ref float fov, Vector2 mid, float front, float yaw, float rise, float roof)
        {
            float round = Q.Ease(20f, 85f, Mathf.Abs(yaw));
            Vector3 away = at - look, hub = Vector3.Lerp(look, new Vector3(mid.x * 0.5f, 0.80f, mid.y * 0.5f), round);
            float a = yaw * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a), x = away.x * c + away.z * s, z = away.z * c - away.x * s;
            float k = 1f;
            if (x != 0f) k = Mathf.Min(k, ((x > 0f ? 2.6f : -2.6f) - hub.x) / x);
            if (z != 0f) k = Mathf.Min(k, ((z > 0f ? 1.75f : front) - hub.z) / z);
            look = hub;
            at = new Vector3(hub.x + x * k, Mathf.Clamp(at.y + rise, Mathf.Lerp(0.9f, 1.85f, round), Mathf.Lerp(roof, 2.4f, round)), hub.z + z * k);
            fov = Mathf.Lerp(fov, Mathf.Min(68f, fov * 1.42f), round);
        }

        /// <summary>
        /// Brings a camera in front of the gap so close to it that the gap fills the picture, and has it look down a little if it would see
        /// over the ceiling. Turned too far for that, it comes inside.
        /// </summary>
        public static void Keep(ref Vector3 at, ref Vector3 look, float fov, float aspect, in Gap gap)
        {
            if (gap.At - at.z <= -Inside) return;
            var lens = new Aim(at, look, fov, aspect);
            Vector3 to = look - at;
            at.y = Mathf.Min(at.y, gap.Tall - Under);
            at = Closer(at, lens, gap, out float down);
            look = at + (down == lens.Down ? to : new Vector3(lens.Sin * Mathf.Cos(down), -Mathf.Sin(down), lens.Cos * Mathf.Cos(down)) * to.magnitude);
        }

        /// <summary>
        /// How far to the right a camera in front of the gap has to go before that, so that whoever stands next to the gap stays in the picture.
        /// who: the first few of these are the guests it's about.
        /// </summary>
        public static float Aside(Vector3 at, Vector3 look, float fov, float aspect, in Gap gap, Vector2[] who, int few)
        {
            if (few == 0 || gap.At - at.z <= -Inside) return 0f;
            var lens = new Aim(at, look, fov, aspect);
            at.y = Mathf.Min(at.y, gap.Tall - Under);
            float x = at.x;
            for (int i = 0; i < 5; i++) // further along it may have to be closer, and the other way round
                x = Along(Closer(new Vector3(x, at.y, at.z), lens, gap, out float down), down, lens, gap, who, few, at);
            return x - at.x;
        }

        /// <summary>Which way a camera looks, how far down (in radians), and how far its picture goes up and to the side for every metre ahead.</summary>
        readonly struct Aim
        {
            public readonly float Sin, Cos, Down, Up, Side;

            public Aim(Vector3 at, Vector3 look, float fov, float aspect)
            {
                Vector3 to = look - at;
                float level = Mathf.Max(1e-4f, Mathf.Sqrt(to.x * to.x + to.z * to.z));
                Sin = to.x / level; Cos = to.z / level; Down = Mathf.Atan2(-to.y, level);
                Up = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad); Side = Up * aspect;
            }
        }

        /// <summary>The same place, as far towards the gap as it has to be. down: how far down it looks there.</summary>
        static Vector3 Closer(Vector3 at, in Aim lens, in Gap gap, out float down)
        {
            down = lens.Down;
            float back = gap.At - at.z, room = Room(at, down, lens, gap);
            if (room <= 0f) { at.z = gap.At + Inside; return at; }
            if (back <= 0f) return at;
            if (Over(at, down, lens, gap) < Mathf.Min(back, room))
            {
                float low = down;
                down = Mathf.Max(down, Mathf.Atan(lens.Up)); // there the top of the picture is level
                for (int i = 0; i < 14; i++)
                {
                    float mid = (low + down) * 0.5f;
                    if (Over(at, mid, lens, gap) < Mathf.Min(back, Room(at, mid, lens, gap))) low = mid; else down = mid;
                }
                room = Room(at, down, lens, gap);
            }
            at.z = gap.At - Mathf.Min(back, room);
            return at;
        }

        /// <summary>
        /// How far along the gap it has to be to see them all: towards them, if they're on the side it has been turned to. from: where it would be
        /// otherwise. The further that is in front of the gap, and the closer it has come since, the more it may move: once it's inside it doesn't.
        /// </summary>
        static float Along(Vector3 at, float down, in Aim lens, in Gap gap, Vector2[] who, int few, Vector3 from)
        {
            float way = lens.Sin < 0f ? 1f : -1f, c = Mathf.Cos(down), s = Mathf.Sin(down), turn = Mathf.Abs(lens.Sin), most = lens.Side * 0.86f, a = lens.Cos - most * turn * c, x = from.x * way;
            if (a < 0.05f) return from.x; // they're in it anyway
            for (int i = 0; i < few; i++)
            {
                float edge = ((who[i].y - at.z) * (turn + most * lens.Cos * c) + most * (at.y - 0.7f) * s) / a;
                x = Mathf.Min(x, who[i].x * way + Mathf.Max(edge, 2.2f)); // closer than that they'd be under the picture
            }
            float reach = (2f * (at.z - from.z) + 4f * Mathf.Max(0f, gap.At - from.z)) * Mathf.Min(1f, turn * 4f);
            return Mathf.Max(x, from.x * way - reach) * way;
        }

        /// <summary>One corner of the picture: how far to the right and how far up it goes for every metre towards the TV's wall. False if it doesn't go there.</summary>
        static bool Corner(float right, float up, float down, in Aim lens, out float x, out float y)
        {
            float s = Mathf.Sin(down), c = Mathf.Cos(down), ahead = c + up * s, z = ahead * lens.Cos - right * lens.Sin;
            x = (ahead * lens.Sin + right * lens.Cos) / z;
            y = (up * c - s) / z;
            return z > 1e-3f;
        }

        /// <summary>How far from the gap nothing next to it or under it is to be seen. 0: nowhere.</summary>
        static float Room(Vector3 at, float down, in Aim lens, in Gap gap)
        {
            float most = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                if (!Corner(i % 2 == 0 ? -lens.Side : lens.Side, i < 2 ? -lens.Up : lens.Up, down, lens, out float x, out float y)) return 0f;
                if (x < 0f) most = Mathf.Min(most, (at.x - gap.Left) / -x);
                if (x > 0f) most = Mathf.Min(most, (gap.Right - at.x) / x);
                if (y < 0f) most = Mathf.Min(most, at.y / -y);
            }
            return most;
        }

        /// <summary>And nothing over it.</summary>
        static float Over(Vector3 at, float down, in Aim lens, in Gap gap)
        {
            float most = float.MaxValue;
            for (int i = 0; i < 2; i++)
                if (Corner(i == 0 ? -lens.Side : lens.Side, lens.Up, down, lens, out _, out float y) && y > 0f) most = Mathf.Min(most, (gap.Tall - at.y) / y);
            return most;
        }
    }
}
