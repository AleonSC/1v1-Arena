using UnityEngine;

namespace Gap.Sim
{
    /// <summary>A table of three by three whose halves mirror each other: how easily something turns, or gives way at a spot.</summary>
    public struct Give
    {
        public float XX, YY, ZZ, XY, XZ, YZ;

        public static Vector3 operator *(in Give g, Vector3 v) => new Vector3(
            g.XX * v.x + g.XY * v.y + g.XZ * v.z, g.XY * v.x + g.YY * v.y + g.YZ * v.z, g.XZ * v.x + g.YZ * v.y + g.ZZ * v.z);

        public static Give operator +(in Give a, in Give b) => new Give { XX = a.XX + b.XX, YY = a.YY + b.YY, ZZ = a.ZZ + b.ZZ, XY = a.XY + b.XY, XZ = a.XZ + b.XZ, YZ = a.YZ + b.YZ };

        /// <summary>`own` along the thing's own three axes, as the world sees it.</summary>
        public static Give Turned(Vector3 own, Quaternion q)
        {
            Vector3 x = q * Vector3.right, y = q * Vector3.up, z = q * Vector3.forward;
            return new Give
            {
                XX = own.x * x.x * x.x + own.y * y.x * y.x + own.z * z.x * z.x,
                YY = own.x * x.y * x.y + own.y * y.y * y.y + own.z * z.y * z.y,
                ZZ = own.x * x.z * x.z + own.y * y.z * y.z + own.z * z.z * z.z,
                XY = own.x * x.x * x.y + own.y * y.x * y.y + own.z * z.x * z.y,
                XZ = own.x * x.x * x.z + own.y * y.x * y.z + own.z * z.x * z.z,
                YZ = own.x * x.y * x.z + own.y * y.y * y.z + own.z * z.y * z.z,
            };
        }

        /// <summary>How much a spot `r` from the middle gives way to a push there: by turning, and `light` by moving.</summary>
        public static Give At(float light, in Give ease, Vector3 r)
        {
            // light * 1 - [r] ease [r]
            Vector3 a = new Vector3(0f, r.z, -r.y), b = new Vector3(-r.z, 0f, r.x), c = new Vector3(r.y, -r.x, 0f); // r crossed into x, y and z
            Vector3 ea = ease * a, eb = ease * b, ec = ease * c;
            return new Give
            {
                XX = light + Vector3.Dot(a, ea), YY = light + Vector3.Dot(b, eb), ZZ = light + Vector3.Dot(c, ec),
                XY = Vector3.Dot(a, eb), XZ = Vector3.Dot(a, ec), YZ = Vector3.Dot(b, ec),
            };
        }

        /// <summary>What it takes to get `v` out of it.</summary>
        public Vector3 Solve(Vector3 v)
        {
            Vector3 a = new Vector3(XX, XY, XZ), b = new Vector3(XY, YY, YZ), c = new Vector3(XZ, YZ, ZZ), bc = Vector3.Cross(b, c);
            float det = Vector3.Dot(a, bc);
            if (Mathf.Abs(det) < 1e-18f) return Vector3.zero;
            det = 1f / det;
            return new Vector3(Vector3.Dot(v, bc), Vector3.Dot(a, Vector3.Cross(v, c)), Vector3.Dot(a, Vector3.Cross(b, v))) * det;
        }
    }

    /// <summary>Something solid. A body is put together of hulls round its balance point.</summary>
    public sealed class Body
    {
        public const int MostShapes = 6;

        /// <summary>Its place in the world's list, and which of the things that have had that place it is.</summary>
        public int Slot, Turn;
        public bool Here;
        /// <summary>Rock: nothing moves it.</summary>
        public bool Still => Light == 0f;
        public bool Asleep;
        public Vector3 At, Going, Spin;
        public Quaternion Face = Quaternion.identity;
        /// <summary>One over its weight, and one over how hard it is to turn round each of its own axes.</summary>
        public float Light;
        public Vector3 Nimble;
        public float Mass => Light > 0f ? 1f / Light : 0f;
        public float Rough = 0.6f, Bounce, Drag = 0.02f, SpinDrag = 0.4f;
        public Shape[] Shapes = new Shape[0];
        public Vector3 Low, High;
        /// <summary>For whoever owns it: which player this is (1 or 2), or which kind of junk.</summary>
        public int Player, Tag;

        internal Give Ease;
        internal Vector3 Was, Moved;
        internal Quaternion FaceWas, Swung;
        internal float Rest;
        internal int Island;

        public Vector3 GoingAt(Vector3 spot) => Going + Vector3.Cross(Spin, spot - At);
        public Vector3 Out(Vector3 own) => At + Face * own;
        public Vector3 Own(Vector3 spot) => Geo.Back(Face) * (spot - At);

        public void Place()
        {
            if (Shapes.Length == 0) { Low = High = At; return; }
            foreach (var s in Shapes) s.Place(At, Face);
            Low = Shapes[0].Low;
            High = Shapes[0].High;
            for (int i = 1; i < Shapes.Length; i++) { Low = Vector3.Min(Low, Shapes[i].Low); High = Vector3.Max(High, Shapes[i].High); }
            Ease = Give.Turned(Nimble, Face);
        }

        public void Wake() { Asleep = false; Rest = 0f; }
        /// <summary>A knock at a spot, in kilos times metres a second.</summary>
        public void Knock(Vector3 push, Vector3 spot)
        {
            if (Still) return;
            Wake();
            Going += push * Light;
            Spin += Ease * Vector3.Cross(spot - At, push);
        }
        internal void Push(Vector3 p, Vector3 r) { Going += p * Light; Spin += Ease * Vector3.Cross(r, p); }
        internal void Pull(Vector3 p, Vector3 r) { Going -= p * Light; Spin -= Ease * Vector3.Cross(r, p); }
        /// <summary>How far the spot that started `r` from the middle has got since the step began.</summary>
        internal Vector3 Drift(Vector3 r) => Moved + Swung * r - r;
    }

    /// <summary>
    /// A spring as the solver likes it, after Erin Catto's "soft constraints": it is told how fast it swings and how soon it
    /// calms down instead of how stiff it is, so it can never be too stiff for the step.
    /// </summary>
    public struct Spring
    {
        public float Rate, Hold, Leak;
        public Spring(float hertz, float calm, float h)
        {
            float w = 2f * Mathf.PI * hertz, a1 = 2f * calm + h * w, a2 = h * w * a1, a3 = 1f / (1f + a2);
            Rate = w / a1;
            Hold = a2 * a3;
            Leak = a3;
        }
        public static readonly Spring Rigid = new Spring { Hold = 1f };
    }
}
