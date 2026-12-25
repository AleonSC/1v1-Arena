using System.Collections.Generic;
using Fold.Sim;
using UnityEngine;

namespace Fold
{
    /// <summary>Where the players stand: at the top of the tower, with a rail of glass, a door to the party behind them, and two flags in the wind.</summary>
    public sealed class FoldBalcony
    {
        readonly List<Object> made = new List<Object>();
        readonly Mesh cloth = new Mesh { name = "Flags" }, lights = new Mesh { name = "Lights" };
        readonly Sheet flags = new Sheet();
        readonly Transform root;
        static readonly Vector3[] poles = { new Vector3(-7.4f, Rules.Floor, 4.4f), new Vector3(7.4f, Rules.Floor, 4.4f) };
        const float PoleHigh = 4.85f;

        public FoldBalcony(Transform parent)
        {
            root = new GameObject("Balcony").transform;
            root.SetParent(parent, false);
            var s = new Sheet();
            const float half = Rules.BalconyHalf, floor = Rules.Floor, rail = Rules.Rail;
            Color stone = new Color(0.74f, 0.67f, 0.57f, 0.05f), dark = new Color(0.20f, 0.19f, 0.20f, 0.25f), brass = new Color(0.78f, 0.56f, 0.27f, 0.42f);

            // The slab with its moulding, and what holds it up.
            s.Box(new Vector3(-half - 0.25f, floor - 0.35f, 0f), new Vector3(half + 0.25f, floor - 0.04f, rail + 0.25f), stone);
            s.Box(new Vector3(-half - 0.10f, floor - 0.65f, 0f), new Vector3(half + 0.10f, floor - 0.35f, rail + 0.10f), stone * 0.9f);
            for (float x = -7f; x <= 7.01f; x += 3.5f)
                for (int k = 0; k < 4; k++) s.Box(new Vector3(x - 0.3f, floor - 0.95f - 0.55f * k, 0f), new Vector3(x + 0.3f, floor - 0.6f - 0.55f * k, 3.9f - 1.1f * k), stone * 0.85f);
            // Boards.
            var dice = new System.Random(5);
            for (float x = -half; x < half - 0.01f; x += 0.2f)
            {
                float z = 0f;
                while (z < rail)
                {
                    float to = Mathf.Min(rail, z + 1.4f + 1.6f * (float)dice.NextDouble()), k = 0.78f + 0.30f * (float)dice.NextDouble();
                    s.Box(new Vector3(x + 0.006f, floor - 0.05f, z + 0.004f), new Vector3(x + 0.194f, floor, to - 0.004f), new Color(0.50f * k, 0.33f * k, 0.20f * k, 0.14f));
                    z = to;
                }
            }
            // The rail: posts, a broad hand rail, and the panes in between.
            var glass = new Sheet();
            void Rail(Vector3 a, Vector3 b)
            {
                Vector3 way = (b - a).normalized, side = Vector3.Cross(Vector3.up, way);
                int n = Mathf.RoundToInt((b - a).magnitude / 1.6f);
                for (int i = 0; i <= n; i++)
                {
                    var p = Vector3.Lerp(a, b, i / (float)n);
                    s.Bar(p, p + Vector3.up * Rules.RailHigh, 0.028f, 0.028f, 8, dark);
                    s.Bar(p, p + Vector3.up * 0.04f, 0.075f, 0.06f, 10, dark);
                    if (i == n) break;
                    Vector3 q = Vector3.Lerp(a, b, (i + 1f) / n) - way * 0.07f, r = p + way * 0.07f, low = Vector3.up * 0.10f, high = Vector3.up * (Rules.RailHigh - 0.10f);
                    glass.Quad(r + low, r + high, q + high, q + low, side, Color.white);
                }
                s.Bar(a + Vector3.up * Rules.RailHigh, b + Vector3.up * Rules.RailHigh, 0.045f, 0.045f, 12, brass);
                s.Bar(a + Vector3.up * 0.09f, b + Vector3.up * 0.09f, 0.018f, 0.018f, 6, dark);
            }
            Vector3 c0 = new Vector3(-half + 0.08f, floor, 0.02f), c1 = new Vector3(-half + 0.08f, floor, rail - 0.08f), c2 = new Vector3(half - 0.08f, floor, rail - 0.08f), c3 = new Vector3(half - 0.08f, floor, 0.02f);
            Rail(c0, c1); Rail(c1, c2); Rail(c2, c3);

            // The wall behind, with a wide door: the room inside is lit.
            s.Box(new Vector3(-half - 0.6f, floor - 0.05f, -0.02f), new Vector3(half + 0.6f, floor + 0.35f, 0.12f), stone * 0.92f);
            s.Box(new Vector3(-2.7f, floor, 0f), new Vector3(2.7f, floor + 3.15f, 0.10f), dark);
            for (int k = 0; k < 4; k++)
            {
                float x = -2.55f + 1.28f * k;
                s.Box(new Vector3(x, floor + 0.08f, 0.02f), new Vector3(x + 1.20f, floor + 2.95f, 0.115f), new Color(0.96f, 0.68f, 0.36f, 0.86f));
                glass.Quad(new Vector3(x + 1.20f, floor + 0.08f, 0.15f), new Vector3(x + 1.20f, floor + 2.95f, 0.15f), new Vector3(x, floor + 2.95f, 0.15f), new Vector3(x, floor + 0.08f, 0.15f), Vector3.forward, Color.white);
            }
            s.Box(new Vector3(-3.1f, floor + 3.15f, 0f), new Vector3(3.1f, floor + 3.4f, 1.3f), dark);

            // What a balcony has.
            var spot = new Vector3(0f, floor, 0f);
            FoldCity.Add(s, "Lounger", spot + new Vector3(-5.6f, 0f, 2.1f), 152f); FoldCity.Add(s, "Lounger", spot + new Vector3(5.6f, 0f, 2.1f), 208f);
            FoldCity.Add(s, "Table", spot + new Vector3(0f, 0f, 4.05f), 0f, 0.92f);
            FoldCity.Add(s, "Plant", spot + new Vector3(-7.3f, 0f, 0.8f), 40f, 1.1f); FoldCity.Add(s, "Plant", spot + new Vector3(7.3f, 0f, 0.8f), 200f, 1.1f);
            FoldCity.Add(s, "Plant", spot + new Vector3(-3.5f, 0f, 0.6f), 120f); FoldCity.Add(s, "Plant", spot + new Vector3(3.5f, 0f, 0.6f), 300f);
            FoldCity.Add(s, "Plant", spot + new Vector3(-4.4f, 0f, 4.45f), 10f, 0.8f); FoldCity.Add(s, "Plant", spot + new Vector3(4.4f, 0f, 4.45f), 80f, 0.8f);
            foreach (var p in poles) FoldCity.Add(s, "Pole", p, 0f);
            // Paper on the table: what didn't work.
            float top = floor + 0.715f;
            for (int k = 0; k < 5; k++)
            {
                float a = k * 1.3f, r = 0.10f + 0.05f * k;
                Vector3 at = new Vector3(Mathf.Cos(a) * r, top + 0.003f * k, 4.05f + Mathf.Sin(a) * r), x = new Vector3(Mathf.Cos(a * 2f), 0f, Mathf.Sin(a * 2f)) * 0.105f, z = new Vector3(-x.z, 0f, x.x) * 1.41f;
                s.Quad(at - x - z, at - x + z, at + x + z, at + x - z, Vector3.up, new Color(0.90f, 0.89f, 0.85f, 0f));
            }
            Put("Balcony", s.Mesh("Balcony"), "Solid");
            Put("Glass", glass.Mesh("Glass"), "Glass");

            // A string of lamps from the wall to the flagpoles.
            s.Clear();
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 a = new Vector3(side * 2.9f, floor + 3.3f, 1.25f), b = poles[side < 0 ? 0 : 1] + Vector3.up * 3.1f, last = a;
                for (int i = 1; i <= 18; i++)
                {
                    float k = i / 18f;
                    var p = Vector3.Lerp(a, b, k) + Vector3.down * (0.9f * 4f * k * (1f - k) * 0.55f);
                    s.Bar(last, p, 0.008f, 0.008f, 4, new Color(0.05f, 0.05f, 0.05f, 0f));
                    if (i % 2 == 0) s.Bar(p + Vector3.down * 0.13f, p + Vector3.down * 0.02f, 0.045f, 0.02f, 8, new Color(1f, 0.78f, 0.45f, 1f));
                    last = p;
                }
            }
            s.Into(lights);
            made.Add(lights);
            FoldLook.Put("Lamps", root, lights, FoldLook.Get("Solid"));
            cloth.MarkDynamic();
            made.Add(cloth);
            FoldLook.Put("Flags", root, cloth, FoldLook.Get("Solid"));
        }

        void Put(string name, Mesh mesh, string material) { made.Add(mesh); FoldLook.Put(name, root, mesh, FoldLook.Get(material)); }
        public void Destroy() { foreach (var o in made) if (o != null) Object.Destroy(o); }

        /// <summary>The flags show the wind: which way it blows, and how hard.</summary>
        public void Update(Wind wind, float time, float windTime)
        {
            flags.Clear();
            for (int f = 0; f < 2; f++)
            {
                var top = poles[f] + Vector3.up * (PoleHigh - 0.1f);
                var blow = wind.Ready ? wind.Feel(top, windTime).Move : wind.Way * (wind.Speed * Rules.Big);
                blow.y = 0f;
                float hard = Mathf.Clamp01(blow.magnitude / (Rules.Breeze * Rules.Big));
                Vector3 way = blow.sqrMagnitude > 0.01f ? blow.normalized : wind.Way;
                const int along = 12;
                const float wide = 1.7f, high = 1.05f;
                Color c = Make.PlayerColors[f], pale = new Color(0.94f, 0.91f, 0.85f, 0f);
                c = new Color(c.r * 0.85f, c.g * 0.85f, c.b * 0.85f, 0f);
                Vector3 at = top, side = Vector3.Cross(Vector3.up, way);
                int n = flags.At.Count;
                for (int i = 0; i <= along; i++)
                {
                    float k = i / (float)along, wave = Mathf.Sin(k * 7f - time * (5f + 7f * hard) + f * 1.7f) * (0.05f + 0.13f * k) * Mathf.Lerp(0.5f, 1f, hard);
                    // Without wind it hangs down along the pole.
                    float hang = Mathf.Lerp(1.25f, 0.06f, Mathf.Sqrt(hard)) * (1f + 0.15f * k);
                    if (i > 0) at += (way * Mathf.Cos(hang) + Vector3.down * Mathf.Sin(hang)) * (wide / along);
                    Vector3 p = at + side * wave, down = (Vector3.down * Mathf.Cos(hang * 0.55f) - way * (Mathf.Sin(hang * 0.55f) * 0.6f)) * high, normal = (side - way * (0.7f * Mathf.Cos(k * 7f - time * (5f + 7f * hard) + f * 1.7f))).normalized;
                    for (int j = 0; j <= 4; j++)
                    {
                        flags.At.Add(p + down * (j / 4f)); flags.Normal.Add(normal); flags.Color.Add(j == 0 || j == 4 || Mathf.Abs(k - 0.5f) < 0.13f ? pale : c);
                        if (i == along || j == 4) continue;
                        int a = n + i * 5 + j;
                        flags.Index.Add(a); flags.Index.Add(a + 5); flags.Index.Add(a + 1); flags.Index.Add(a + 1); flags.Index.Add(a + 5); flags.Index.Add(a + 6);
                    }
                }
            }
            flags.Into(cloth);
        }
    }
}
