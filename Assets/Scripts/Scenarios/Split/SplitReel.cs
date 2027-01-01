using System;
using System.Collections.Generic;
using UnityEngine;

namespace Split
{
    /// <summary>Something that takes a while: F is told how far along it is, 0 to 1.</summary>
    public sealed class Wait
    {
        internal float Long, Gone;
        internal Action<float> F;
        public bool Done { get; internal set; }
    }

    /// <summary>
    /// One thing after the other, or at once. What is going on is told as a list of waits: the next one starts when this one is over. A wait that nobody
    /// puts on a list runs beside them.
    /// </summary>
    public sealed class Reel
    {
        readonly List<Wait> all = new List<Wait>();
        IEnumerator<Wait> now;
        Wait current;
        /// <summary>Nothing is being told.</summary>
        public bool Idle => now == null;

        public Wait Do(float seconds, Action<float> f = null) { var w = new Wait { Long = Mathf.Max(0.001f, seconds), F = f }; all.Add(w); return w; }
        public void Tell(IEnumerable<Wait> what) { now = what.GetEnumerator(); current = null; Next(); }
        public void Clear() { all.Clear(); now = null; current = null; }

        void Next()
        {
            while (now != null && (current == null || current.Done))
                if (now.MoveNext()) current = now.Current; else { now = null; current = null; }
        }
        public void Tick(float dt)
        {
            for (int i = 0, n = all.Count; i < n && i < all.Count; i++)
            {
                var w = all[i];
                w.Gone += dt;
                float t = Mathf.Min(1f, w.Gone / w.Long);
                w.F?.Invoke(t);
                if (t >= 1f) w.Done = true;
            }
            all.RemoveAll(w => w.Done);
            Next();
        }
    }

    /// <summary>Everything small that flies and glows, in one mesh.</summary>
    public sealed class Sparks
    {
        public struct Look
        {
            public Color A, B;
            /// <summary>How fast, how far up of that, how wide where they start, how heavy, how long they last, how large, how much they cover, how they grow.</summary>
            public float Speed, Up, Wide, Heavy, Long, Size, Solid, Grow;
            public Vector3 Way;
            /// <summary>Goes from yellow to red to black by itself.</summary>
            public bool Fire;
            public Look(Color a, Color b) { A = a; B = b; Speed = 3f; Up = 0.8f; Wide = 0.2f; Heavy = 7f; Long = 0.7f; Size = 0.12f; Solid = 0f; Grow = 0f; Way = Vector3.zero; Fire = false; }
            public Look(Color a) : this(a, a) { }
        }
        struct Spark { public Vector3 At, Way; public Color Hue; public float Left, Long, Size, Solid, Grow, Heavy; public bool Fire; }
        const int Many = 1400;
        readonly Spark[] all = new Spark[Many];
        readonly List<Vector3> at = new List<Vector3>(8000);
        readonly List<Color32> color = new List<Color32>(8000);
        readonly List<Vector4> corner = new List<Vector4>(8000);
        readonly List<int> turns = new List<int>(12000);
        readonly Mesh mesh;
        readonly System.Random luck = new System.Random(5);
        int next;

        public Sparks(Transform parent)
        {
            mesh = new Mesh { name = "Split sparks" };
            mesh.MarkDynamic();
            new Piece(parent, mesh, SplitLook.Glow(5, 9), "Sparks");
        }
        float R() => (float)luck.NextDouble();

        public void Puff(int n, Vector3 p, Look o)
        {
            for (int i = 0; i < n; i++)
            {
                float a = R() * 6.283f, e = R(), v = o.Speed * (0.35f + 0.65f * R());
                ref var s = ref all[next = (next + 1) % Many];
                s.At = p + new Vector3(R() - 0.5f, R() - 0.5f, R() - 0.5f) * o.Wide;
                s.Way = new Vector3(Mathf.Cos(a) * v * (1f - e * 0.4f), v * o.Up * (0.2f + e), Mathf.Sin(a) * v * (1f - e * 0.4f)) + o.Way;
                s.Heavy = o.Heavy; s.Left = s.Long = o.Long * (0.5f + R() * 0.6f); s.Size = o.Size * (0.5f + R()); s.Solid = o.Solid; s.Grow = o.Grow; s.Fire = o.Fire;
                s.Hue = i % 2 == 0 ? o.A : o.B;
            }
        }
        public void Clear() => Array.Clear(all, 0, Many);

        /// <summary>A glow that is only there now.</summary>
        public void Glint(Vector3 p, float wide, Color c, float much, float solid = 0f) => Quad(p, wide * 0.5f, c, much, solid);

        void Quad(Vector3 p, float half, Color c, float a, float solid)
        {
            int k = at.Count;
            var hue = new Color32((byte)(Mathf.Clamp01(c.r) * 255f), (byte)(Mathf.Clamp01(c.g) * 255f), (byte)(Mathf.Clamp01(c.b) * 255f), (byte)(Mathf.Clamp01(a) * 255f));
            for (int i = 0; i < 4; i++) { at.Add(p); color.Add(hue); corner.Add(new Vector4(i < 2 ? -1f : 1f, i == 1 || i == 2 ? 1f : -1f, half, solid)); }
            turns.Add(k); turns.Add(k + 1); turns.Add(k + 2); turns.Add(k); turns.Add(k + 2); turns.Add(k + 3);
        }

        /// <summary>Last of all in a frame: moves them on, and shows them with every glint since.</summary>
        public void Tick(float dt)
        {
            for (int i = 0; i < Many; i++)
            {
                ref var s = ref all[i];
                if (s.Left <= 0f) continue;
                s.Left -= dt;
                s.Way.y -= s.Heavy * dt;
                s.At += s.Way * dt;
                if (s.Heavy > 0f && s.At.y < 0.03f && s.Way.y < 0f && s.At.y > -0.5f) s.Way = new Vector3(s.Way.x * 0.5f, s.Way.y * -0.3f, s.Way.z * 0.5f);
                float k = Mathf.Max(0f, s.Left / s.Long), a = Mathf.Min(1f, k * 2f) * (s.Grow > 0f ? Mathf.Min(1f, Mathf.Max(0f, 0.9f - k) * 2.4f) : 1f);
                var c = s.Fire ? new Color(0.5f + 0.5f * Mathf.Min(1f, k * 2.2f), 0.12f + 0.72f * k * k, 0.03f + 0.45f * k * k * k * k) : s.Hue;
                if (a > 0.004f) Quad(s.At, s.Size * 0.5f * (1f + s.Grow * (1f - k)), c, a, s.Solid);
            }
            mesh.Clear();
            mesh.SetVertices(at); mesh.SetColors(color); mesh.SetUVs(0, corner); mesh.SetTriangles(turns, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200f);
            at.Clear(); color.Clear(); corner.Clear(); turns.Clear();
        }
    }
}
