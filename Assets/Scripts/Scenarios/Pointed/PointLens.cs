using UnityEngine;

namespace Pointed
{
    /// <summary>One look at the hall. Places on the screen are like Controls.Pointer: from its middle, 1 is as high as the screen.</summary>
    public sealed class PointLens
    {
        /// <summary>The picture is about this many dots high.</summary>
        public const int Rows = 360;

        public Vector3 Eye, Ahead;
        public Matrix4x4 View, Projection;
        /// <summary>The picture in dots, how many screen pixels one is, and how many go on the height of the screen.</summary>
        public int Wide, High, Dot;
        public float Tall;

        PointLens(int width, int height)
        {
            Dot = Mathf.Max(1, Mathf.RoundToInt(height / (float)Rows));
            Wide = (width + Dot - 1) / Dot; Wide += Wide & 1;
            High = (height + Dot - 1) / Dot; High += High & 1;
            Tall = height / (float)Dot;
        }
        PointLens() { }

        void Look(Vector3 right, Vector3 up)
        {
            View = Matrix4x4.identity;
            View.SetRow(0, new Vector4(right.x, right.y, right.z, -Vector3.Dot(right, Eye)));
            View.SetRow(1, new Vector4(up.x, up.y, up.z, -Vector3.Dot(up, Eye)));
            View.SetRow(2, new Vector4(-Ahead.x, -Ahead.y, -Ahead.z, Vector3.Dot(Ahead, Eye)));
        }

        const float Side = 0.6123724f; // cos 30 / the root of 2: from 30 degrees up, and across a corner
        /// <summary>Which way is right on the seeker's screen, and which way is down, a metre each on it.</summary>
        public static readonly Vector2 Right = new Vector2(0.7071068f, 0.7071068f), Down = new Vector2(1.4142136f, -1.4142136f);

        /// <summary>The seeker's. at: what is in the middle, zoom: how many dots a metre is.</summary>
        public static PointLens Seeker(Vector2 at, float zoom, int width, int height)
        {
            var l = new PointLens(width, height) { Eye = new Vector3(at.x + 130f * Side, 65f, at.y - 130f * Side), Ahead = new Vector3(-Side, -0.5f, Side) };
            l.Look(new Vector3(Right.x, 0f, Right.y), new Vector3(-0.3535534f, 0.8660254f, 0.3535534f));
            // On whole dots, so that nothing flickers when it moves
            for (int i = 0; i < 2; i++) l.View[i, 3] = Mathf.Round(l.View[i, 3] * zoom) / zoom;
            l.Projection = Matrix4x4.Ortho(-l.Wide / 2f / zoom, l.Wide / 2f / zoom, -l.High / 2f / zoom, l.High / 2f / zoom, 1f, 260f);
            return l;
        }

        /// <summary>Through the eyes of the one who hides. In degrees.</summary>
        public static PointLens Hider(Vector3 eye, float yaw, float pitch, int width, int height)
        {
            var turn = Quaternion.Euler(-pitch, yaw, 0f);
            var l = new PointLens(width, height) { Eye = eye, Ahead = turn * Vector3.forward };
            l.Look(turn * Vector3.right, turn * Vector3.up);
            l.Projection = Matrix4x4.Perspective(2f * Mathf.Atan(Mathf.Tan(33f * Mathf.Deg2Rad) * l.High / l.Tall) * Mathf.Rad2Deg, l.Wide / (float)l.High, 0.12f, 130f);
            return l;
        }

        /// <summary>Somebody's picture for a card, of so many dots.</summary>
        public static PointLens Portrait(bool whole, int wide, int high)
        {
            float zoom = high / (whole ? 2.5f : 1.45f), mid = whole ? 1.12f : 1.62f;
            var l = new PointLens { Wide = wide, High = high, Dot = 1, Tall = high, Eye = new Vector3(-1.6f, mid + 0.9f, 5f) };
            l.Ahead = (new Vector3(0f, mid, 0f) - l.Eye).normalized;
            var right = Vector3.Cross(Vector3.up, l.Ahead).normalized;
            l.Look(right, Vector3.Cross(l.Ahead, right));
            l.Projection = Matrix4x4.Ortho(-wide / 2f / zoom, wide / 2f / zoom, -high / 2f / zoom, high / 2f / zoom, 0.1f, 20f);
            return l;
        }

        /// <summary>Where a place in the hall is on the screen. z: it is in front.</summary>
        public Vector3 On(Vector3 at)
        {
            var v = View.MultiplyPoint3x4(at);
            var p = Projection * new Vector4(v.x, v.y, v.z, 1f);
            if (p.w < 0.05f) return new Vector3(0f, 0f, -1f);
            return new Vector3(p.x / p.w * Wide / 2f / Tall, p.y / p.w * High / 2f / Tall, 1f);
        }

        /// <summary>What the seeker's cursor is over, at a height of y.</summary>
        public Vector2 Over(Vector2 cursor, float y)
        {
            float x = (cursor.x * Tall / (Wide / 2f) - Projection.m03) / Projection.m00, up = (cursor.y * Tall / (High / 2f) - Projection.m13) / Projection.m11;
            // From there straight on until it is that high
            Vector3 a = View.GetRow(0), b = View.GetRow(1), from = a * (x - View.m03) + b * (up - View.m13);
            from += Ahead * ((y - from.y) / Ahead.y);
            return new Vector2(from.x, from.z);
        }
    }
}
