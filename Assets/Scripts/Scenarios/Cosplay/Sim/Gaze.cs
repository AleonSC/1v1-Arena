using UnityEngine;

namespace Cosplay.Sim
{
    /// <summary>
    /// One player on the balcony: where they look, and how far their phone is zoomed in. The phone always shows the middle of what
    /// they see, only bigger.
    /// </summary>
    public sealed class Gaze
    {
        public float Yaw, Pitch, Zoom = 3f;
        /// <summary>Where the picture on the whole screen looks: see Turn.</summary>
        public float ViewYaw, ViewPitch;
        float want = 3f, push;

        public void Reset(float yaw) { Yaw = yaw + 2f; Pitch = -11f; Zoom = want = 3f; push = 0f; ViewYaw = yaw; ViewPitch = Level; }

        /// <summary>
        /// look: degrees to turn, right and up. zoom: closer or further, in notches of the wheel. A key or a stick pushes as hard at
        /// once as in the end, so with `easing` it starts slowly.
        /// </summary>
        public void Read(Vector2 look, float zoom, bool easing, float dt)
        {
            want = Mathf.Clamp(want * Mathf.Pow(1.22f, zoom), Rules.ZoomFrom, Rules.ZoomTo);
            Zoom = Mathf.Lerp(Zoom, want, 1f - Mathf.Exp(-dt * 14f));
            push = easing && look.sqrMagnitude > 0f ? Mathf.MoveTowards(push, 1f, dt * 1.6f) : 0f;
            // The closer the phone looks, the slower it goes: it is what one aims with
            float gain = 0.62f * Mathf.Pow(2f / Zoom, 0.8f) * (easing ? 0.22f + 0.55f * push * push : 1f);
            Yaw = Mathf.Clamp(Yaw + look.x * gain, -Rules.Aside, Rules.Aside);
            Pitch = Mathf.Clamp(Pitch + look.y * gain, Rules.Down, Rules.Up);
        }

        const float Level = -9.6f; // where it looks when it doesn't have to look anywhere else: the crowd below, and the lamps above

        /// <summary>
        /// The view follows the phone only as far as it must to keep it in sight, between the list on the left and the phone on the right.
        /// So the hall stands still most of the time.
        /// </summary>
        public void Turn(float dt)
        {
            float k = 1f - Mathf.Exp(-dt * 9f);
            ViewYaw = Mathf.Lerp(ViewYaw, Mathf.Clamp(ViewYaw, Yaw - 8f, Yaw + 13f), k);
            ViewPitch = Mathf.Lerp(ViewPitch, Mathf.Clamp(Level, Pitch - 9f, Pitch + 9f), k);
        }

        /// <summary>How many degrees of the hall the phone shows from top to bottom.</summary>
        public float Tall => Rules.PhoneTall / Zoom;

        public static Vector3 Way(float yaw, float pitch)
        {
            float y = yaw * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(y) * Mathf.Cos(p), Mathf.Sin(p), Mathf.Cos(y) * Mathf.Cos(p));
        }

        void Axes(out Vector3 ahead, out Vector3 right, out Vector3 up) => Axes(Yaw, Pitch, out ahead, out right, out up);
        static void Axes(float yaw, float pitch, out Vector3 ahead, out Vector3 right, out Vector3 up)
        {
            float y = yaw * Mathf.Deg2Rad;
            ahead = Way(yaw, pitch); right = new Vector3(Mathf.Cos(y), 0f, -Mathf.Sin(y)); up = Vector3.Cross(ahead, right);
        }

        /// <summary>Where in a picture this many degrees tall something is: from the middle, in parts of its height. z: how far ahead.</summary>
        public Vector3 Spot(Vector3 fromEye, float tall)
        {
            Axes(out var a, out var r, out var u);
            float z = Vector3.Dot(fromEye, a), k = 2f * Mathf.Tan(tall * 0.5f * Mathf.Deg2Rad) * Mathf.Max(0.1f, z);
            return new Vector3(Vector3.Dot(fromEye, r) / k, Vector3.Dot(fromEye, u) / k, z);
        }

        /// <summary>Where on the whole screen the phone points: from the middle, in parts of its height, right and up.</summary>
        public Vector2 Aim
        {
            get
            {
                Axes(ViewYaw, ViewPitch, out var a, out var r, out var u);
                Vector3 way = Way(Yaw, Pitch);
                float k = 2f * Mathf.Tan(Rules.Tall * 0.5f * Mathf.Deg2Rad) * Mathf.Max(0.1f, Vector3.Dot(way, a));
                return new Vector2(Vector3.Dot(way, r) / k, Vector3.Dot(way, u) / k);
            }
        }

        // ---------------------------------------------------------------- who is in the picture

        const float Height = 1.82f, Half = 0.30f; // of anybody, with a hat, and to each side

        /// <summary>
        /// Who a photo taken now would be of, or -1: whoever is in the middle, or somebody from the list if they're nearly there.
        /// big: how much of the picture's height they take up.
        /// </summary>
        public int At(Shoot shoot, out float big)
        {
            var people = shoot.People;
            Vector3 eye = shoot.Venue.Eye;
            Axes(out var a, out _, out _);
            int hit = -1;
            float best = float.MaxValue;
            for (int i = 0; i < people.Length; i++)
            {
                var p = people[i].At;
                float along = p.x * a.x + p.y * a.z;
                if (along <= 0f || along > best) continue;
                float off = Off(shoot, i, out _);
                if (off <= 0f) { hit = i; best = along; }
            }
            if (hit >= 0 && Hidden(shoot, hit)) hit = -1;
            if (hit < 0 || shoot.Entry(hit) < 0)
            {
                float least = Rules.Slack;
                for (int e = 0; e < shoot.List.Length; e++)
                {
                    int i = shoot.List[e];
                    float off = Off(shoot, i, out _);
                    if (shoot.Owner[e] < 0 && off < least && !Hidden(shoot, i)) { least = off; hit = i; }
                }
            }
            big = 0f;
            if (hit >= 0) Off(shoot, hit, out big);
            return hit;
        }

        /// <summary>How far from the middle of the phone's picture they are, in parts of its height. 0: right there.</summary>
        float Off(Shoot shoot, int person, out float big)
        {
            Vector3 from = shoot.At(person) - shoot.Venue.Eye;
            float size = shoot.People[person].Size;
            Vector3 low = Spot(from, Tall), high = Spot(from + Vector3.up * (Height * size), Tall);
            big = new Vector2(high.x - low.x, high.y - low.y).magnitude; // z is how far ahead
            if (low.z < 1f) return float.MaxValue;
            float half = Half * size / (2f * Mathf.Tan(Tall * 0.5f * Mathf.Deg2Rad) * low.z);
            float x = Mathf.Max(0f, Mathf.Abs((low.x + high.x) * 0.5f) - half), y = Mathf.Max(0f, Mathf.Max(low.y, -high.y));
            return Mathf.Sqrt(x * x + y * y);
        }

        /// <summary>Something of the hall is in front of them.</summary>
        static bool Hidden(Shoot shoot, int person)
        {
            Vector3 way = shoot.At(person) + Vector3.up * 1.45f - shoot.Venue.Eye;
            return shoot.Venue.Far(way) < way.magnitude - 0.6f;
        }

        // ---------------------------------------------------------------- for the other machine

        public const int Size = 3;
        public void Save(float[] d, int at) { d[at] = Yaw; d[at + 1] = Pitch; d[at + 2] = Zoom; }

        /// <summary>Towards what the other machine says, k of the way.</summary>
        public void Follow(float[] d, int at, float k)
        {
            for (int i = 0; i < Size; i++) if (float.IsNaN(d[at + i]) || float.IsInfinity(d[at + i])) return;
            Yaw = Mathf.Clamp(Mathf.Lerp(Yaw, d[at], k), -Rules.Aside, Rules.Aside);
            Pitch = Mathf.Clamp(Mathf.Lerp(Pitch, d[at + 1], k), Rules.Down, Rules.Up);
            Zoom = want = Mathf.Clamp(Mathf.Lerp(Zoom, d[at + 2], k), Rules.ZoomFrom, Rules.ZoomTo);
        }
    }
}
