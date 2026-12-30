using System.Collections.Generic;
using UnityEngine;

namespace Shoulder
{
    /// <summary>Smoke, fire, sparks, blood, tracers and flashes: cards that face the camera. Seen from the truck, so what hangs in the air flies backwards.</summary>
    public sealed class ShoulderPuffs
    {
        /// <summary>As ShoulderPuff.shader knows them.</summary>
        public enum Sort { Smoke, Fire, Glow, Streak, Drop, Flash }

        struct Puff
        {
            public Sort Sort;
            public Vector3 At, Speed;
            public Color Color;
            public float Age, Life, From, To, Fall, Drag, Turn, Own, Far;
            /// <summary>What it slows down to: the air's speed, or the road's.</summary>
            public float Wind;
        }

        const int Most = 900;
        readonly List<Puff> all = new List<Puff>(Most);
        readonly Mesh mesh = new Mesh { name = "Puffs", hideFlags = HideFlags.DontSave };
        readonly Material paint;
        readonly List<Vector3> at = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector4> uv = new List<Vector4>();
        readonly List<int> triangles = new List<int>();

        /// <summary>How fast the road goes by, for what falls down on it.</summary>
        public float Speed;

        public ShoulderPuffs(Transform parent)
        {
            mesh.MarkDynamic();
            ShoulderLook.Put(parent, "Puffs", mesh, paint = ShoulderLook.Paint("ShoulderPuff"), false);
        }

        public void Destroy() { Object.Destroy(mesh); Object.Destroy(paint); }
        public void Clear() => all.Clear();

        static float Any => Random.value * 2f - 1f;

        void Add(Sort sort, Vector3 at, Vector3 speed, Color color, float life, float from, float to, float drag = 1f, float fall = 0f, float wind = 0f)
        {
            if (all.Count >= Most) all.RemoveAt(0);
            all.Add(new Puff { Sort = sort, At = at, Speed = speed, Color = color, Life = life, From = from, To = to, Drag = drag, Fall = fall, Wind = wind, Turn = Random.value * 6.28f, Own = Random.value * 0.98f });
        }

        // ---------------------------------------------------------------- what there is

        static readonly Color hot = new Color(1f, 0.72f, 0.34f), soot = new Color(0.17f, 0.15f, 0.14f), white = new Color(0.72f, 0.70f, 0.68f);

        public void Smoke(Vector3 p, Vector3 speed, float grey, float thick, float life, float from, float to, float wind = 0f) => Add(Sort.Smoke, p, speed, new Color(grey, grey * 0.97f, grey * 0.94f, thick), life, from, to, 1.6f, 0f, wind);
        public void Gas(Vector3 p, Vector3 speed, float life) => Add(Sort.Smoke, p, speed, new Color(0.55f, 0.72f, 0.30f, 0.30f), life, 0.12f, 0.75f, 1.2f);
        public void Fire(Vector3 p, Vector3 speed, float size)
        {
            Add(Sort.Fire, p, speed + new Vector3(Any, Random.value, Any) * 0.7f, new Color(soot.r, soot.g, soot.b, 0.92f), Random.Range(0.9f, 1.7f), size * 0.7f, size * 2.4f, 0.4f, 0f, speed.z);
        }

        public void Sparks(Vector3 p, Vector3 way, int many, float fast, float spread = 0.55f)
        {
            way = way.normalized;
            for (int i = 0; i < many; i++) Add(Sort.Streak, p, (way + new Vector3(Any, Any, Any) * spread) * (fast * Random.Range(0.25f, 1f)), hot, Random.Range(0.12f, 0.5f), 0.012f, 0.004f, 0.8f, 11f, -Speed * 0.4f);
        }

        public void Glow(Vector3 p, Color c, float size, float life) => Add(Sort.Glow, p, Vector3.zero, c, life, size, size * 0.6f);
        public void Flash(Vector3 p, Vector3 way, float size, bool quiet)
        {
            Add(Sort.Flash, p + way * size * 0.2f, Vector3.zero, new Color(1f, 0.62f, 0.25f, quiet ? 0.35f : 1f), 0.05f, size, size * 1.25f);
            for (int i = 0; i < (quiet ? 1 : 3); i++) Smoke(p + way * 0.05f, way * Random.Range(0.6f, 2.2f) + Vector3.up * 0.4f, 0.72f, quiet ? 0.12f : 0.22f, Random.Range(0.35f, 0.8f), 0.05f, 0.45f, -Speed * 0.25f);
            Sparks(p, way, quiet ? 3 : 10, 7f, 0.3f);
        }

        public void Tracer(Vector3 from, Vector3 to)
        {
            var d = to - from; float l = d.magnitude;
            if (l < 0.4f) return;
            Add(Sort.Streak, from, d / l * Mathf.Max(60f, l * 12f), new Color(1f, 0.80f, 0.48f, 0.9f), l / Mathf.Max(60f, l * 12f), 0.013f, 0.013f, 0f);
        }

        public void Blood(Vector3 p, Vector3 way, int many)
        {
            for (int i = 0; i < many; i++) Add(Sort.Drop, p, (way.normalized + new Vector3(Any, Any * 0.8f + 0.3f, Any) * 0.7f) * Random.Range(0.8f, 3.4f), new Color(0.40f, 0.012f, 0.012f, 0.95f), Random.Range(0.25f, 0.6f), Random.Range(0.012f, 0.045f), 0.01f, 1f, 9f, -Speed * 0.3f);
            Add(Sort.Smoke, p, way.normalized * 0.6f, new Color(0.45f, 0.03f, 0.03f, 0.35f), 0.3f, 0.08f, 0.35f, 2f, 0f, -Speed * 0.3f);
        }

        public void Shards(Vector3 p, Vector3 out_, float wide)
        {
            for (int i = 0; i < 46; i++) Add(Sort.Drop, p + new Vector3(Any * wide * (Mathf.Abs(out_.x) > 0.5f ? 0.05f : 1f), Any * 0.4f, Any * wide * (Mathf.Abs(out_.x) > 0.5f ? 1f : 0.1f)), out_ * Random.Range(-1f, 3f) + new Vector3(Any, Any + 0.4f, Any) * 1.6f, new Color(0.80f, 0.92f, 0.96f, 0.7f), Random.Range(0.3f, 0.8f), Random.Range(0.008f, 0.03f), 0.006f, 0.5f, 9f, -Speed * 0.35f);
        }

        public void Explosion(Vector3 p, float size, float wind)
        {
            Add(Sort.Glow, p, Vector3.zero, new Color(1f, 0.62f, 0.28f, 1f), 0.22f, size * 9f, size * 6f);
            Add(Sort.Flash, p, Vector3.zero, new Color(1f, 0.7f, 0.35f, 1f), 0.09f, size * 4f, size * 6f);
            for (int i = 0; i < 20; i++) Add(Sort.Fire, p + new Vector3(Any, Random.value, Any) * size * 0.4f, new Vector3(Any, Random.value * 0.9f + 0.1f, Any) * size * 5.5f, new Color(soot.r, soot.g, soot.b, 0.95f), Random.Range(0.8f, 1.9f), size * 0.9f, size * Random.Range(2.2f, 3.4f), 2.2f, -1.4f, wind);
            Sparks(p, Vector3.up, 60, size * 13f, 1.1f);
        }

        // ---------------------------------------------------------------- drawing

        void Card(Vector3 p, Vector3 a, Vector3 b, Color c, float own, Sort sort)
        {
            int i = at.Count;
            at.Add(p - a - b); at.Add(p + a - b); at.Add(p + a + b); at.Add(p - a + b);
            for (int k = 0; k < 4; k++) colors.Add(c);
            float z = own, w = (int)sort;
            uv.Add(new Vector4(0f, 0f, z, w)); uv.Add(new Vector4(1f, 0f, z, w)); uv.Add(new Vector4(1f, 1f, z, w)); uv.Add(new Vector4(0f, 1f, z, w));
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2); triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
        }

        public void Move(float dt)
        {
            int n = 0;
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i];
                if ((p.Age += dt) >= p.Life) continue;
                float d = Mathf.Exp(-p.Drag * dt);
                p.Speed = new Vector3(p.Speed.x * d, p.Speed.y * d - p.Fall * dt, p.Wind + (p.Speed.z - p.Wind) * d);
                p.At += p.Speed * dt;
                if (p.Fall > 0f && p.At.y < 0.02f) { p.At.y = 0.02f; p.Speed = new Vector3(p.Speed.x * 0.5f, p.Speed.y * -0.3f, Mathf.Lerp(p.Speed.z, -Speed, 0.6f)); }
                all[n++] = p;
            }
            all.RemoveRange(n, all.Count - n);
        }

        public void Draw(Transform camera)
        {
            Vector3 eye = camera.position, right = camera.right, up = camera.up;
            for (int i = 0; i < all.Count; i++) { var p = all[i]; p.Far = (p.At - eye).sqrMagnitude; all[i] = p; }
            all.Sort((a, b) => b.Far.CompareTo(a.Far));
            foreach (var p in all)
            {
                float u = p.Age / p.Life, e = 1f - (1f - u) * (1f - u), size = Mathf.Lerp(p.From, p.To, e) * 0.5f;
                var c = p.Color;
                if (p.Sort == Sort.Streak)
                {
                    float fast = p.Speed.magnitude;
                    if (fast < 0.1f) continue;
                    var along = p.Speed / fast * Mathf.Max(0.02f, fast * (p.Drag == 0f ? 0.02f : 0.012f));
                    c.a *= 1f - u * u;
                    Card(p.At, along, Vector3.Cross(along, p.At - eye).normalized * Mathf.Max(size, Mathf.Sqrt(p.Far) * 0.0009f), c, 0f, Sort.Streak);
                    continue;
                }
                float cos = Mathf.Cos(p.Turn) * size, sin = Mathf.Sin(p.Turn) * size, own = p.Own;
                if (p.Sort == Sort.Smoke) c.a *= Mathf.Min(1f, u * 8f) * (1f - u) * (1f - u * 0.3f);
                else if (p.Sort == Sort.Fire) { c.a *= Mathf.Min(1f, u * 10f) * Mathf.Min(1f, (1f - u) * 1.8f); own += Mathf.Floor(u * 30f); }
                else if (p.Sort == Sort.Glow) c.a *= (1f - u) * (1f - u);
                Card(p.At, right * cos + up * sin, up * cos - right * sin, c, own, p.Sort);
            }
            mesh.Clear();
            mesh.SetVertices(at); mesh.SetColors(colors); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(eye, Vector3.one * 2000f);
            at.Clear(); colors.Clear(); uv.Clear(); triangles.Clear();
        }
    }
}
