using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Laser
{
    /// <summary>Somewhere to draw: right, up and back from there.</summary>
    public struct Place
    {
        public Vector3 At, X, Y, Z;

        public Vector3 Of(Vector3 p) => At + X * p.x + Y * p.y + Z * p.z;
        Vector3 Turned(Vector3 d) => X * d.x + Y * d.y + Z * d.z;
        /// <summary>A place inside this one.</summary>
        public Place Of(Place p) => new Place { At = Of(p.At), X = Turned(p.X), Y = Turned(p.Y), Z = Turned(p.Z) };
        public Place Sized(float k) => new Place { At = At, X = X * k, Y = Y * k, Z = Z * k };

        /// <summary>Inside another place. turn: to the left, tilt: up, in radians.</summary>
        public static Place In(Vector3 at, float turn, float tilt)
        {
            float c = Mathf.Cos(turn), s = Mathf.Sin(turn), u = Mathf.Cos(tilt), v = Mathf.Sin(tilt);
            return new Place { At = at, X = new Vector3(c, 0f, -s), Y = new Vector3(v * s, u, v * c), Z = new Vector3(u * s, -v, u * c) };
        }

        /// <summary>In the world. yaw: to the right, pitch: up, in degrees.</summary>
        public static Place World(Vector3 at, float yaw, float pitch = 0f)
        {
            var turn = Quaternion.Euler(-pitch, yaw, 0f);
            return new Place { At = at, X = turn * Vector3.right, Y = turn * Vector3.up, Z = turn * Vector3.back };
        }
    }

    /// <summary>
    /// Draws lines that glow and solid things that hide them, all of them anew for every picture. Two meshes: the lines (LaserTag/LaserLine)
    /// and the insides (LaserTag/LaserFill). What is drawn with a Place is drawn there.
    /// </summary>
    public sealed class LaserPen
    {
        readonly List<Vector3> here = new List<Vector3>(), at = new List<Vector3>();
        readonly List<Vector4> there = new List<Vector4>(), ink = new List<Vector4>(), shade = new List<Vector4>();
        readonly List<int> corners = new List<int>(), faces = new List<int>();
        readonly Mesh lines, solids;
        readonly Material lineInk, solidInk;
        readonly GameObject lineThing, solidThing;

        public Place To;
        /// <summary>How wide lines are if nobody says so, and how bright everything is.</summary>
        public float Wide = 1.25f, Much = 1f;
        /// <summary>Rings of corners for Tube, one after the other.</summary>
        public readonly Vector3[] Ring = new Vector3[64];
        readonly Vector3[] turned = new Vector3[64];

        /// <param name="fades">Darker, the further away it is.</param>
        /// <param name="held">In front of everything else.</param>
        /// <param name="flat">A page over the picture: see Page.</param>
        public LaserPen(Transform parent, string name, bool fades = false, bool held = false, bool flat = false)
        {
            var how = new Vector4(flat ? 1f : 0f, fades ? 1f : 0f, held ? 1f : 0f, flat ? 0.12f : 0.7f);
            lines = Thing(parent, name + " lines", "LaserTag/LaserLine", how, flat ? 3100 : 3000, out lineInk, out lineThing);
            lineInk.SetFloat("_Test", (float)(flat ? CompareFunction.Always : CompareFunction.LessEqual));
            if (!flat && !fades) solids = Thing(parent, name + " insides", "LaserTag/LaserFill", how, 2000, out solidInk, out solidThing);
        }

        static Mesh Thing(Transform parent, string name, string shader, Vector4 how, int queue, out Material ink, out GameObject go)
        {
            go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = ink = new Material(Resources.Load<Shader>(shader)) { renderQueue = queue, hideFlags = HideFlags.DontSave };
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            ink.SetVector("_How", how);
            return mesh;
        }

        public void Destroy()
        {
            foreach (Object o in new Object[] { lines, solids, lineInk, solidInk }) if (o != null) Object.Destroy(o);
        }

        public void Show(bool on) { lineThing.SetActive(on); if (solidThing != null) solidThing.SetActive(on); }
        /// <summary>How large the page is that flat lines are drawn on. They start at its top left.</summary>
        public void Page(float w, float h) => lineInk.SetVector("_Page", new Vector4(w, h, 0f, 0f));

        public void Clear() { here.Clear(); there.Clear(); ink.Clear(); corners.Clear(); at.Clear(); shade.Clear(); faces.Clear(); }

        /// <summary>Everything drawn since Clear is what there is to see now.</summary>
        public void Done()
        {
            var all = new Bounds(Vector3.zero, Vector3.one * 4000f);
            lines.Clear();
            lines.SetVertices(here); lines.SetUVs(0, there); lines.SetUVs(1, ink); lines.SetTriangles(corners, 0);
            lines.bounds = all;
            if (solids == null) return;
            solids.Clear();
            solids.SetVertices(at); solids.SetUVs(0, shade); solids.SetTriangles(faces, 0);
            solids.bounds = all;
        }

        // ---------------------------------------------------------------- in the world

        public void Line(Vector3 a, Vector3 b, Color c, float much = 1f, float wide = 1.35f)
        {
            int n = here.Count;
            var v = new Vector4(c.r * much, c.g * much, c.b * much, wide);
            for (int i = 0; i < 4; i++)
            {
                Vector3 o = i < 2 ? b : a;
                here.Add(i < 2 ? a : b); there.Add(new Vector4(o.x, o.y, o.z, i)); ink.Add(v);
            }
            corners.Add(n); corners.Add(n + 1); corners.Add(n + 2); corners.Add(n + 2); corners.Add(n + 1); corners.Add(n + 3);
        }

        /// <summary>The first corner of something flat; the others follow with Corner, and Fan makes faces of them.</summary>
        public void Face(Vector3[] v, int from, int count, Color c, float much = 0.012f)
        {
            int n = at.Count;
            var s = new Vector4(c.r * much, c.g * much, c.b * much, 1f);
            for (int i = 0; i < count; i++) { at.Add(v[from + i]); shade.Add(s); }
            for (int i = 2; i < count; i++) { faces.Add(n); faces.Add(n + i - 1); faces.Add(n + i); }
        }

        // ---------------------------------------------------------------- in a place

        /// <summary>One stroke in the place.</summary>
        public void Stroke(Vector3 a, Vector3 b, Color c, float much = 1f, float wide = 0f) => Line(To.Of(a), To.Of(b), c, much * Much, wide > 0f ? wide : Wide);

        /// <summary>Joins what stands in Ring: so many corners each, so many rings. ends, side, mid: how bright their edges are.</summary>
        public void Tube(int n, int rings, Color c, float side = 0.8f, float mid = 0.45f)
        {
            for (int i = 0; i < n * rings; i++) turned[i] = To.Of(Ring[i]);
            for (int j = 0; j < rings; j++)
            {
                int r = j * n;
                bool end = j == 0 || j == rings - 1;
                if (end) Face(turned, r, n, c);
                for (int i = 0; i < n; i++)
                {
                    int k = (i + 1) % n;
                    Line(turned[r + i], turned[r + k], c, (end ? 1f : mid) * Much, Wide);
                    if (j == rings - 1) continue;
                    quad[0] = turned[r + i]; quad[1] = turned[r + k]; quad[2] = turned[r + n + k]; quad[3] = turned[r + n + i];
                    Face(quad, 0, 4, c);
                    Line(turned[r + i], turned[r + n + i], c, side * Much, Wide);
                }
            }
        }
        readonly Vector3[] quad = new Vector3[4];

        void Round(int from, int n, Vector3 at, Vector3 u, Vector3 v, float r)
        {
            for (int i = 0; i < n; i++) { float a = (i + 0.5f) / n * 2f * Mathf.PI; Ring[from + i] = at + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * r; }
        }

        /// <summary>An arm or a leg.</summary>
        public void Limb(Vector3 a, Vector3 b, float thick, float thin, Color c)
        {
            var d = (b - a).normalized;
            var u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? new Vector3(0f, 0f, 1f) : Vector3.up).normalized;
            var v = Vector3.Cross(u, d);
            Round(0, 5, a, u, v, thick); Round(5, 5, b, u, v, thin);
            Tube(5, 2, c, 0.62f, 0.4f);
        }

        /// <param name="top">How large its top is, next to its foot.</param>
        public void Box(Vector3 at, Vector3 size, Color c, float top = 1f)
        {
            for (int i = 0; i < 8; i++)
            {
                float k = i < 4 ? 0.5f : 0.5f * top;
                int q = i & 3;
                Ring[i] = at + new Vector3((q == 0 || q == 3 ? -k : k) * size.x, i < 4 ? -0.5f * size.y : 0.5f * size.y, (q < 2 ? -k : k) * size.z);
            }
            Tube(4, 2, c, 1f);
        }

        /// <summary>Along a barrel, forwards.</summary>
        public void Barrel(Vector3 at, float r, float length, Color c, int n)
        {
            Round(0, n, at, Vector3.right, Vector3.up, r); Round(n, n, at + Vector3.back * length, Vector3.right, Vector3.up, r);
            Tube(n, 2, c, 0.7f);
        }
    }
}
