using UnityEngine;

namespace Spy.Sim
{
    /// <summary>
    /// One player's view: the eye goes round the island and up and down, a ring moves over the picture, and holding a button looks
    /// closely at what is under the ring. The ring stays where it is then, and the picture grows around it.
    /// </summary>
    public sealed class Lens
    {
        const float Open = 24f, Depth = 16f; // narrow and from afar, like a toy on a table
        const float Reach = 0.985f, Bottom = -0.66f; // how far the ring gets: not onto the list

        public float Yaw, Pitch = 34f, Zoom = 1f;
        /// <summary>The ring, from -1 to 1 across the picture. y is up.</summary>
        public Vector2 Ring;
        float spin, tip, push;
        /// <summary>Wide by high of the picture.</summary>
        public float Aspect = 1.78f;

        public void Reset(float yaw) { Yaw = yaw; Pitch = 34f; Zoom = 1f; Ring = Vector2.zero; spin = tip = push = 0f; }

        /// <summary>A key pushes it as hard at once as in the end, a mouse doesn't. So with keys it starts slowly: easing.</summary>
        public void Read(Vector2 move, Vector2 look, bool closely, bool easing, float dt)
        {
            float k = 1f - Mathf.Exp(-dt * 9f), slow = 1f / Mathf.Pow(Zoom, 0.75f);
            Zoom = Mathf.Lerp(Zoom, closely ? Rules.Near : 1f, 1f - Mathf.Exp(-dt * 12f));

            // The ring. 10 degrees are 100 pixels of a mouse.
            push = easing && look.sqrMagnitude > 0f ? Mathf.MoveTowards(push, 1f, dt * 1.7f) : 0f;
            float gain = 0.0185f * (easing ? 0.10f + 0.55f * push * push : 0.9f) / Mathf.Pow(Zoom, 0.6f);
            Vector2 to = Ring + new Vector2(look.x / Aspect, look.y) * gain;
            Ring = new Vector2(Mathf.Clamp(to.x, -Reach, Reach), Mathf.Clamp(to.y, Bottom, Reach));

            // Pushed on past the edge of the picture, it takes the island along
            spin = Mathf.Lerp(spin, move.x * Rules.Spin * slow, k);
            tip = Mathf.Lerp(tip, move.y * Rules.Tip * slow, k);
            Vector2 over = to - Ring;
            Yaw = Mathf.Repeat(Yaw - spin * dt - over.x * Aspect * 75f * slow, 360f);
            Pitch = Mathf.Clamp(Pitch + tip * dt + over.y * 40f * slow, Rules.Lowest, Rules.Highest);
        }

        // ---------------------------------------------------------------- what it sees

        static readonly Vector3 middle = new Vector3(0f, 0.6f, 0f);
        /// <summary>Far enough away for all of the island to fit between the score and the list.</summary>
        float Far => Mathf.Max(17.6f / Aspect, 17.8f) / (2f * Tall);
        static readonly float Tall = Mathf.Tan(Open * 0.5f * Mathf.Deg2Rad);
        const float Up = 0.10f; // the list takes the bottom of the picture

        void Axes(out Vector3 ahead, out Vector3 right, out Vector3 up)
        {
            float y = Yaw * Mathf.Deg2Rad, p = Pitch * Mathf.Deg2Rad;
            ahead = new Vector3(-Mathf.Sin(y) * Mathf.Cos(p), -Mathf.Sin(p), -Mathf.Cos(y) * Mathf.Cos(p));
            right = new Vector3(-Mathf.Cos(y), 0f, Mathf.Sin(y));
            up = Vector3.Cross(ahead, right);
        }

        public Vector3 Eye { get { Axes(out var ahead, out _, out _); return middle - ahead * Far; } }

        /// <summary>From the world to the eye, which looks along -z as cameras do.</summary>
        public Matrix4x4 View
        {
            get
            {
                Axes(out var a, out var r, out var u);
                Vector3 e = middle - a * Far;
                var m = Matrix4x4.identity;
                m.m00 = r.x; m.m01 = r.y; m.m02 = r.z; m.m03 = -Vector3.Dot(r, e);
                m.m10 = u.x; m.m11 = u.y; m.m12 = u.z; m.m13 = -Vector3.Dot(u, e);
                m.m20 = -a.x; m.m21 = -a.y; m.m22 = -a.z; m.m23 = Vector3.Dot(a, e);
                return m;
            }
        }

        /// <summary>From the eye to the picture, the way OpenGL counts it.</summary>
        public Matrix4x4 Projection
        {
            get
            {
                float n = Far - Depth, f = Far + Depth, h = Zoom / Tall;
                var m = Matrix4x4.zero;
                m.m00 = h / Aspect; m.m02 = -Shift.x;
                m.m11 = h; m.m12 = -Shift.y;
                m.m22 = -(f + n) / (f - n); m.m23 = -2f * f * n / (f - n);
                m.m32 = -1f;
                return m;
            }
        }

        /// <summary>Where the middle of the island's picture ends up. Whatever is under the ring stays there as it grows.</summary>
        Vector2 Shift => new Vector2(Ring.x * (1f - Zoom), Ring.y * (1f - Zoom) + Up * Zoom);

        /// <summary>Out from the eye through a place in the picture.</summary>
        public Vector3 Way(Vector2 at)
        {
            Axes(out var a, out var r, out var u);
            return (a + r * ((at.x - Shift.x) * Tall * Aspect / Zoom) + u * ((at.y - Shift.y) * Tall / Zoom)).normalized;
        }

        /// <summary>Where in the picture something is, -1 to 1.</summary>
        public Vector2 Spot(Vector3 world)
        {
            Axes(out var a, out var r, out var u);
            Vector3 v = world - (middle - a * Far);
            float z = Mathf.Max(0.1f, Vector3.Dot(v, a));
            return new Vector2(Vector3.Dot(v, r) / (z * Tall * Aspect) * Zoom + Shift.x, Vector3.Dot(v, u) / (z * Tall) * Zoom + Shift.y);
        }

        /// <summary>How big something this wide looks in the middle of the island, in halves of the picture's height.</summary>
        public float Seen(float wide) => wide / (Far * Tall) * Zoom;

        // ---------------------------------------------------------------- for the other machine

        public const int Size = 5;
        public void Save(float[] d, int at) { d[at] = Yaw; d[at + 1] = Pitch; d[at + 2] = Zoom; d[at + 3] = Ring.x; d[at + 4] = Ring.y; }

        /// <summary>Towards what the other machine says, k of the way.</summary>
        public void Follow(float[] d, int at, float k)
        {
            for (int i = 0; i < Size; i++) if (float.IsNaN(d[at + i]) || float.IsInfinity(d[at + i])) return;
            Yaw = Mathf.Repeat(Mathf.LerpAngle(Yaw, d[at], k), 360f);
            Pitch = Mathf.Clamp(Mathf.Lerp(Pitch, d[at + 1], k), Rules.Lowest, Rules.Highest);
            Zoom = Mathf.Clamp(Mathf.Lerp(Zoom, d[at + 2], k), 1f, Rules.Near);
            Ring = new Vector2(Mathf.Clamp(Mathf.Lerp(Ring.x, d[at + 3], k), -1f, 1f), Mathf.Clamp(Mathf.Lerp(Ring.y, d[at + 4], k), -1f, 1f));
        }
    }
}
