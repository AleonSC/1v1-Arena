using UnityEngine;

namespace Rabbit
{
    /// <summary>What else is on its way down: teacups, a chair, a clock, a key, a pack of cards; and the scraps that fly when somebody goes through something.</summary>
    public sealed class RabbitThings
    {
        const float Reach = 230f;
        const int Cards = 110, Scraps = 60;

        struct Scrap { public Vector3 At, Speed; public Quaternion Turn; public Vector3 Round; public float Left; }

        readonly Material paint, cards, streaks;
        readonly Transform[] things = new Transform[5];
        readonly System.Collections.Generic.List<Mesh> made = new System.Collections.Generic.List<Mesh>();
        readonly Mesh pack, torn;
        readonly GameObject flying;
        readonly Scrap[] scraps = new Scrap[Scraps];
        readonly Vector3[] points = new Vector3[Scraps * 4], normals = new Vector3[Scraps * 4];
        int nextScrap;
        float clock;

        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static Vector2 P(float x, float y) => new Vector2(x, y);

        public RabbitThings(Transform parent)
        {
            paint = RabbitLook.Paint("RabbitPaint"); cards = RabbitLook.Paint("RabbitCards"); streaks = RabbitLook.Paint("RabbitCards");
            streaks.SetFloat("_Near", 1f);
            cards.renderQueue = 2980; streaks.renderQueue = 3040; // what is in the way comes in between
            var s = new Sculptor(made);
            for (int i = 0; i < things.Length; i++)
            {
                if (i == 1) Chair(s); else if (i == 2) Clock(s); else if (i == 3) Key(s); else Cup(s);
                things[i] = s.Done(parent, "Thing", Vector3.zero, paint);
                things[i].localScale = Vector3.one * 1.15f;
            }

            pack = Pack();
            Sculptor.Show(Child(parent, "Cards"), pack, cards); Sculptor.Show(Child(parent, "Streaks"), pack, streaks);

            torn = new Mesh { name = "Scraps", hideFlags = HideFlags.DontSave };
            torn.MarkDynamic();
            var colors = new Color32[Scraps * 4]; var triangles = new int[Scraps * 6];
            for (int i = 0; i < Scraps; i++)
            {
                var c = i % 3 == 0 ? new Color(0.62f, 0.03f, 0.04f) : i % 3 == 1 ? new Color(0.88f, 0.80f, 0.64f) : new Color(0.80f, 0.52f, 0.16f);
                for (int k = 0; k < 4; k++) colors[i * 4 + k] = new Color(Mathf.Sqrt(c.r), Mathf.Sqrt(c.g), Mathf.Sqrt(c.b), 0f);
                int t = i * 6, v = i * 4;
                triangles[t] = triangles[t + 3] = v; triangles[t + 1] = v + 1; triangles[t + 2] = triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            torn.SetVertices(points); torn.SetNormals(normals); torn.SetColors(colors); torn.SetTriangles(triangles, 0);
            torn.bounds = new Bounds(Vector3.zero, Vector3.one * 400f);
            Sculptor.Show(flying = Child(parent, "Scraps"), torn, paint);
            flying.SetActive(false);
        }

        public void Destroy() { foreach (var o in new Object[] { paint, cards, streaks, pack, torn }) Object.Destroy(o); foreach (var m in made) Object.Destroy(m); }

        static GameObject Child(Transform parent, string name) { var go = new GameObject(name); go.transform.SetParent(parent, false); return go; }

        /// <summary>One mesh for all the cards: where each of them is, RabbitCards.shader works out from four dice.</summary>
        static Mesh Pack()
        {
            var points = new Vector3[Cards * 24]; var dice = new Vector4[Cards * 24]; var triangles = new int[Cards * 36];
            var random = new System.Random(3);
            float Any() => (float)random.NextDouble();
            for (int i = 0, v = 0, t = 0; i < Cards; i++)
            {
                var own = new Vector4(Any(), Any(), Any(), Any());
                for (int side = 0; side < 6; side++, v += 4, t += 6)
                {
                    int a = side % 3; float s = side < 3 ? 0.5f : -0.5f;
                    for (int k = 0; k < 4; k++) { Vector3 p = default; p[a] = s; p[(a + 1) % 3] = k == 1 || k == 2 ? 0.5f : -0.5f; p[(a + 2) % 3] = k > 1 ? 0.5f : -0.5f; points[v + k] = p; dice[v + k] = own; }
                    triangles[t] = triangles[t + 3] = v; triangles[t + 1] = v + 1; triangles[t + 2] = triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
                }
            }
            var mesh = new Mesh { name = "Cards", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(points); mesh.SetUVs(0, dice); mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
            return mesh;
        }

        // ---------------------------------------------------------------- the things

        static readonly Cloth china = new Cloth(0.88f, 0.86f, 0.80f), wood = new Cloth(0.20f, 0.07f, 0.022f), plush = new Cloth(0.42f, 0.03f, 0.045f), brass = new Cloth(0.95f, 0.62f, 0.16f) { Shine = 0.6f }, ink = new Cloth(0.02f, 0.02f, 0.025f);

        static void Cup(Sculptor s)
        {
            s.Lathe(china, Vector3.zero, null, null, 28, P(0f, -0.5f), P(0.3f, -0.5f), P(0.34f, -0.42f), P(0.62f, -0.1f), P(0.74f, 0.35f), P(0.8f, 0.5f), P(0.72f, 0.35f), P(0.58f, -0.05f), P(0f, -0.3f));
            s.Ring(new Cloth(0.05f, 0.16f, 0.42f).Bared(), 0.785f, 0.03f, V(0f, 0.48f), V(Mathf.PI / 2f, 0f, 0f));
            s.Ring(china, 0.26f, 0.07f, V(0.86f, 0.1f));
            s.Disc(new Cloth(0.23f, 0.09f, 0.02f), 0.68f, V(0f, 0.25f), V(-Mathf.PI / 2f, 0f, 0f));
            s.Lathe(china, V(0f, -0.25f), null, null, 32, P(0f, -0.8f), P(0.5f, -0.78f), P(1.15f, -0.6f), P(1.17f, -0.56f), P(0.5f, -0.72f), P(0f, -0.74f));
        }
        static void Chair(Sculptor s)
        {
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2) s.Rod(wood, 0.08f, 0.05f, 1.1f, V(x * 0.6f, -0.6f, z * 0.6f), null, null, 10);
                s.Rod(wood, 0.07f, 0.08f, 1.9f, V(x * 0.65f, 0.95f, -0.65f), null, null, 10);
            }
            s.Box(wood, 1.5f, 0.18f, 1.5f, Vector3.zero);
            s.Ball(plush, 0.7f, V(0f, 0.1f), V(1f, 0.3f, 1f));
            s.Roll(plush, 0.42f, 0.6f, V(0f, 1.15f, -0.65f), null, V(1.1f, 1f, 0.3f));
            s.Ring(wood, 0.62f, 0.09f, V(0f, 1.75f, -0.65f), null, null, 0.5f);
        }
        static void Clock(Sculptor s)
        {
            s.Rod(brass, 0.85f, 0.85f, 0.35f, Vector3.zero, V(Mathf.PI / 2f, 0f, 0f));
            s.Ring(brass, 0.85f, 0.1f, V(0f, 0f, 0.18f));
            s.Disc(new Cloth(0.88f, 0.82f, 0.66f), 0.77f, V(0f, 0f, 0.19f));
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f; s.Box(ink.Bared(), 0.05f, 0.16f, 0.02f, V(Mathf.Sin(a) * 0.62f, Mathf.Cos(a) * 0.62f, 0.2f), V(0f, 0f, -a)); }
            s.Box(ink.Bared(), 0.07f, 0.5f, 0.02f, V(0.1f, 0.17f, 0.22f), V(0f, 0f, -0.6f)); s.Box(ink.Bared(), 0.05f, 0.62f, 0.02f, V(-0.2f, 0.18f, 0.22f), V(0f, 0f, 0.8f));
            s.Ring(brass, 0.2f, 0.06f, V(0f, 1.1f));
        }
        static void Key(Sculptor s)
        {
            s.Ring(brass, 0.4f, 0.1f, V(0f, 1f)); s.Rod(brass, 0.09f, 0.09f, 1.7f, V(0f, -0.25f), null, null, 12);
            s.Box(brass, 0.4f, 0.14f, 0.12f, V(0.22f, -0.95f)); s.Box(brass, 0.3f, 0.14f, 0.12f, V(0.18f, -0.65f));
        }

        // ---------------------------------------------------------------- how they fall

        /// <summary>Somebody has just gone through something, at this place.</summary>
        public void Tear(Vector2 at, Vector2 speed)
        {
            for (int i = 0; i < Scraps / 2; i++)
            {
                var way = Random.insideUnitSphere;
                scraps[nextScrap++ % Scraps] = new Scrap { At = V(at.x + way.x * 1.2f, at.y + way.y * 1.4f, way.z * 0.4f), Speed = V(speed.x * 0.3f + way.x * 9f, speed.y * 0.3f + way.y * 9f, -5f - 9f * Random.value), Turn = Random.rotation, Round = Random.insideUnitSphere * 700f, Left = 0.8f + 0.6f * Random.value };
            }
        }

        /// <param name="depth">How deep the two of them are, and how deep the eye is.</param>
        /// <param name="falling">Metres a second.</param>
        public void Draw(float depth, float eye, float falling, float dt)
        {
            float t = clock += dt;
            streaks.SetFloat("_Falling", falling);
            for (int i = 0; i < things.Length; i++)
            {
                // They fall too, but not as fast: it's the two of them that come past
                float way = i * (Reach / things.Length) + 31f - t * falling * 0.32f, d = eye + 1f + Mathf.Repeat(way, Reach), a = i * 2.4f + Mathf.Floor(way / Reach) * 1.9f;
                var middle = RabbitLook.Middle(d, depth);
                bool seen = d > depth - 1f;
                if (things[i].gameObject.activeSelf != seen) things[i].gameObject.SetActive(seen);
                things[i].localPosition = V(Mathf.Cos(a) * 7.6f + middle.x, Mathf.Sin(a) * 7.6f + middle.y, d - depth);
                things[i].localRotation = Sculptor.Turn(t * 0.7f + i, t * 0.5f + i * 2f, t * 0.3f);
            }

            bool any = false;
            for (int i = 0; i < Scraps; i++)
            {
                ref var s = ref scraps[i];
                float size = s.Left > 0f ? 0.17f * Mathf.Clamp01(s.Left * 3f) : 0f;
                if (s.Left > 0f)
                {
                    any = true;
                    s.Left -= dt; s.Speed *= Mathf.Exp(-1.5f * dt); s.At += s.Speed * dt;
                    s.Turn = Quaternion.Euler(s.Round * dt) * s.Turn;
                }
                Vector3 x = s.Turn * V(size, 0f), y = s.Turn * V(0f, size * 1.45f), n = s.Turn * V(0f, 0f, 1f);
                if (size <= 0f) x = y = Vector3.zero;
                points[i * 4] = s.At - x - y; points[i * 4 + 1] = s.At + x - y; points[i * 4 + 2] = s.At + x + y; points[i * 4 + 3] = s.At - x + y;
                for (int k = 0; k < 4; k++) normals[i * 4 + k] = n;
            }
            if (flying.activeSelf != any) flying.SetActive(any);
            if (any) { torn.SetVertices(points); torn.SetNormals(normals); }
        }
    }
}
