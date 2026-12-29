using UnityEngine;

namespace Toys.Sim
{
    /// <summary>
    /// The wooden railway in the bedroom: a square loop with round corners, clockwise. `far` is how many metres along it something is,
    /// from the middle of its far end.
    /// </summary>
    public static class Rails
    {
        public const float Centre = -0.55f, HalfX = 0.55f, HalfY = 0.52f, Corner = 0.30f;
        const float Top = HalfX - Corner, Side = HalfY - Corner, Bend = Corner * Mathf.PI / 2f;
        public const float Length = 4f * Top + 4f * Side + 4f * Bend;
        /// <summary>How far from the middle of the track nobody is in the way any more.</summary>
        public const float Clear = 0.115f;

        /// <summary>The engine's middle to that of its first wagon, one wagon to the next; half as wide and as long as they are; and how high their floor is.</summary>
        public const float Coupling = 0.240f, Between = 0.235f, Wide = 0.066f, EngineLong = 0.110f, WagonLong = 0.108f;
        public const int Wagons = 2, Seats = 6;

        /// <summary>Where that is, and which way a train looks there.</summary>
        public static Vector2 At(float far, out float yaw)
        {
            far = Mathf.Repeat(far, Length);
            // The far end's right half, a corner, the right side, and so on. The second half of the loop is the first one turned round.
            bool round = far >= Length * 0.5f;
            if (round) far -= Length * 0.5f;
            Vector2 p;
            if (far < Top) { p = new Vector2(far, HalfY); yaw = 90f; }
            else if ((far -= Top) < Bend) { float a = far / Corner; p = new Vector2(Top + Mathf.Sin(a) * Corner, Side + Mathf.Cos(a) * Corner); yaw = 90f + a * Mathf.Rad2Deg; }
            else if ((far -= Bend) < 2f * Side) { p = new Vector2(HalfX, Side - far); yaw = 180f; }
            else if ((far -= 2f * Side) < Bend) { float a = far / Corner; p = new Vector2(Top + Mathf.Cos(a) * Corner, -Side - Mathf.Sin(a) * Corner); yaw = 180f + a * Mathf.Rad2Deg; }
            else { p = new Vector2(Top - (far - Bend), -HalfY); yaw = 270f; }
            if (round) { p = -p; yaw += 180f; }
            yaw = Mathf.Repeat(yaw, 360f);
            return new Vector2(Field.Mid + p.x, Centre + p.y);
        }

        /// <summary>How far p is from the middle of the track, and the way further off it. Inside is below 0 if it's in the loop.</summary>
        public static float Off(Vector2 p, out Vector2 way)
        {
            float d = Inside(p, out way);
            if (d < 0f) way = -way;
            return Mathf.Abs(d);
        }

        public static float Inside(Vector2 p, out Vector2 way)
        {
            Vector2 q = new Vector2(p.x - Field.Mid, p.y - Centre), a = new Vector2(Mathf.Abs(q.x) - Top, Mathf.Abs(q.y) - Side), sign = new Vector2(Mathf.Sign(q.x), Mathf.Sign(q.y));
            if (a.x > 0f && a.y > 0f) { float far = Mathf.Max(1e-5f, a.magnitude); way = new Vector2(a.x / far * sign.x, a.y / far * sign.y); return far - Corner; }
            way = a.x > a.y ? new Vector2(sign.x, 0f) : new Vector2(0f, sign.y);
            return Mathf.Max(a.x, a.y) - Corner;
        }

        /// <summary>Where the engine is when the train waits. 0 is on the right, 1 on the left: its two wagons stand next to the station.</summary>
        public static float Stop(int n) => Length * (0.25f + 0.5f * n) + Coupling + Between * 0.5f;

        /// <summary>One of its seats, when the engine is at `far`: three in each wagon.</summary>
        public static Vector2 Seat(float far, int seat, out float yaw)
        {
            int wagon = seat / 3, n = seat % 3;
            var middle = At(far - Coupling - wagon * Between, out yaw);
            return middle + Field.Turned(new Vector2(n == 1 ? 0.024f : -0.022f, (1 - n) * 0.052f), yaw);
        }
    }
}
