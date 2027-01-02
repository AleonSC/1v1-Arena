using System.Collections.Generic;
using UnityEngine;

namespace Bmx
{
    /// <summary>What flies about: stars, scraps, dashes and puffs, all about one metre large.</summary>
    public static class BmxBits
    {
        static Mesh star, dash, puff;
        static readonly Mesh[] scraps = new Mesh[4];

        public static Mesh Star
        {
            get
            {
                if (star != null) return star;
                var o = new Vector2[10];
                for (int i = 0; i < 10; i++) { float a = Mathf.PI * i / 5f, r = i % 2 == 0 ? 1f : 0.42f; o[i] = new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r); }
                return star = new Sculpt(1).Plate(Vector3.zero, Quaternion.identity, o, 0.12f, BmxLook.Gold).Build("Bmx little star");
            }
        }

        public static Mesh Dash => dash != null ? dash : dash = new Sculpt(1).Tube(new[] { new Vector3(-1f, 0f, 0f), new Vector3(1f, 0f, 0f) }, new[] { 0.07f, 0.07f }, BmxLook.Pen, 4).Build("Bmx dash");

        public static Mesh Puff
        {
            get
            {
                if (puff != null) return puff;
                Vector3[] p = new Vector3[13]; var r = new float[13];
                for (int i = 0; i < 13; i++) { float a = i / 12f * Mathf.PI * 2.5f, far = 1f - i * 0.06f; p[i] = new Vector3(Mathf.Cos(a) * far, Mathf.Sin(a) * far, 0f); r[i] = 0.035f; } // a curl
                return puff = new Sculpt(1).Tube(p, r, BmxLook.Pen, 4).Build("Bmx puff");
            }
        }

        public static Mesh Scrap(int i)
        {
            i %= scraps.Length;
            return scraps[i] != null ? scraps[i] : scraps[i] = new Sculpt(1).Box(Vector3.zero, new Vector3(1.4f, 1f, 0.1f), BmxLook.Walls[i]).Build("Bmx scrap");
        }
    }

    /// <summary>The dashed line a rider leaves in the air, so that you can see where that jump went.</summary>
    public sealed class BmxTrail
    {
        const int Most = 70;
        const float Step = 0.16f, Thick = 0.012f, Stays = 0.7f;

        readonly Mesh mesh = new Mesh { name = "Bmx trail" };
        readonly Transform at;
        readonly List<Vector3> points = new List<Vector3>(), v = new List<Vector3>(), n = new List<Vector3>();
        readonly List<bool> pen = new List<bool>(); // down, from the one before to this one
        readonly List<Color> c = new List<Color>();
        readonly List<int> t = new List<int>();
        int count;
        float since;

        public BmxTrail(Transform parent, BmxStage stage, int player)
        {
            mesh.MarkDynamic();
            at = stage.Put(parent, mesh, player == 0 ? Ink.RedLine : Ink.BlueLine, "Trail " + (player + 1), true, false);
            Clear();
        }

        public void Free() => Object.Destroy(mesh);

        public void Clear() { points.Clear(); pen.Clear(); since = 0f; at.gameObject.SetActive(false); }

        public void Draw(Vector3 hub, bool flying, float dt)
        {
            if (flying)
            {
                if (since > 0f) { points.Clear(); pen.Clear(); since = 0f; } // a new jump
                if (points.Count > 0 && (points[points.Count - 1] - hub).sqrMagnitude < Step * Step) return;
                bool far = points.Count > 0 && (points[points.Count - 1] - hub).sqrMagnitude > 9f;
                points.Add(hub); pen.Add(!far && count++ % 4 < 2);
                if (points.Count > Most) { points.RemoveAt(0); pen.RemoveAt(0); }
            }
            else
            {
                if (points.Count == 0) return;
                if ((since += dt) > Stays) { Clear(); return; }
                // It goes from the far end
                int gone = Mathf.CeilToInt(points.Count * dt / Mathf.Max(dt, Stays - since));
                gone = Mathf.Min(gone, points.Count);
                points.RemoveRange(0, gone); pen.RemoveRange(0, gone);
            }
            Build();
        }

        void Build()
        {
            v.Clear(); n.Clear(); c.Clear(); t.Clear();
            for (int i = 1; i < points.Count; i++)
            {
                if (!pen[i]) continue;
                Vector3 a = points[i - 1], b = points[i], way = (b - a).normalized, x = Vector3.Cross(way, Mathf.Abs(way.y) > 0.9f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(x, way);
                for (int k = 0; k < 2; k++)
                {
                    // Two bands across each other: something to see from everywhere
                    Vector3 s = (k == 0 ? x : y) * Thick, up = k == 0 ? y : x;
                    int o = v.Count;
                    v.Add(a - s); v.Add(a + s); v.Add(b + s); v.Add(b - s);
                    for (int j = 0; j < 4; j++) { n.Add(up); c.Add(BmxLook.Pen); }
                    t.Add(o); t.Add(o + 1); t.Add(o + 2); t.Add(o); t.Add(o + 2); t.Add(o + 3);
                }
            }
            mesh.Clear();
            bool any = t.Count > 0;
            if (any) { mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetTriangles(t, 0); }
            if (at.gameObject.activeSelf != any) at.gameObject.SetActive(any);
        }
    }
}
