using System.Collections.Generic;
using Chute.Sim;
using UnityEngine;

namespace Chute
{
    /// <summary>What's all around them: the sky and the ground (one ball round every camera, see ChuteSky.shader), the clouds, and the streaks in the air.</summary>
    public sealed class ChuteAir
    {
        /// <summary>The heights the clouds hang at.</summary>
        static readonly float[] Layers = { 900f, 1550f, 2250f, 2950f };

        readonly List<Mesh> meshes = new List<Mesh>();
        readonly Material sky;
        static readonly int shade = Shader.PropertyToID("_Shade");
        static readonly Bounds Everywhere = new Bounds(new Vector3(0f, 1800f, 0f), Vector3.one * 20000f);

        public ChuteAir(Transform root)
        {
            sky = ChuteLook.New("sky", "ChuteSky");
            Picture(sky, "_MainTex", "GoldenParachute/Ground");
            Picture(sky, "_Near", "GoldenParachute/Grass");
            ChuteLook.Mesh("Sky", root, Keep(Ball()), sky);
            var cloud = ChuteLook.New("cloud", "ChuteCloud");
            Picture(cloud, "_MainTex", "AceHigh/Puffs0");
            Picture(cloud, "_Under", "AceHigh/Puffs1");
            ChuteLook.Mesh("Clouds", root, Keep(Clouds()), cloud);
            ChuteLook.Mesh("Wind", root, Keep(Wind()), ChuteLook.New("wind", "ChuteWind"));
        }

        static void Picture(Material m, string slot, string name)
        {
            var t = Resources.Load<Texture2D>(name);
            if (t != null) m.SetTexture(slot, t); else Debug.LogError("Missing picture: Resources/" + name);
        }

        /// <summary>A shadow on the ground, for whoever comes down there.</summary>
        public void Shadow(Vector3 at, float dark, float wide) => sky.SetVector(shade, new Vector4(at.x, at.z, dark, wide));

        public void Destroy() { foreach (var m in meshes) Object.Destroy(m); }

        Mesh Keep(Mesh m) { m.bounds = Everywhere; meshes.Add(m); return m; }

        /// <summary>Seen from the inside, and far from round: only which way a spot is counts.</summary>
        static Mesh Ball()
        {
            const int around = 32, up = 16;
            var points = new List<Vector3>();
            var faces = new List<int>();
            for (int j = 0; j <= up; j++)
                for (int i = 0; i <= around; i++)
                {
                    float a = i * Mathf.PI * 2f / around, b = (j / (float)up - 0.5f) * Mathf.PI;
                    points.Add(new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b)) * 100f);
                }
            for (int j = 0; j < up; j++)
                for (int i = 0; i < around; i++)
                {
                    int n = j * (around + 1) + i;
                    faces.Add(n); faces.Add(n + around + 1); faces.Add(n + 1);
                    faces.Add(n + 1); faces.Add(n + around + 1); faces.Add(n + around + 2);
                }
            var m = new Mesh { name = "Sky" };
            m.SetVertices(points);
            m.SetTriangles(faces, 0);
            return m;
        }

        /// <summary>They're looked down on nearly all the time, so they are drawn from the lowest puff to the highest.</summary>
        static Mesh Clouds()
        {
            var dice = new System.Random(12);
            float Any(float from, float to) => from + (to - from) * (float)dice.NextDouble();
            var puffs = new List<(Vector3 at, float size, float high, float solid, int which, float turn)>();
            foreach (float y in Layers)
                for (int c = 0; c < 26; c++)
                {
                    // Out to all sides, and a few thin ones right in the way.
                    bool near = c < 3;
                    float far = near ? Any(0f, 70f) : 130f + 1500f * Mathf.Pow(Any(0f, 1f), 1.4f), a = Any(0f, Mathf.PI * 2f), wide = near ? Any(40f, 60f) : Any(80f, 190f), tall = wide * Any(0.35f, 0.6f);
                    var middle = new Vector3(Mathf.Cos(a) * far, y + Any(-90f, 90f), Mathf.Sin(a) * far);
                    int many = near ? 7 : 15;
                    for (int i = 0; i < many; i++)
                    {
                        // Flat underneath, and heaped up toward the middle.
                        float r = Mathf.Sqrt(Any(0f, 1f)), w = Any(0f, Mathf.PI * 2f), up = Any(0f, 1f) * (1f - r * r);
                        puffs.Add((middle + new Vector3(Mathf.Cos(w) * r * wide, up * tall, Mathf.Sin(w) * r * wide * 0.75f), wide * Any(0.42f, 0.62f) * (1f - 0.35f * r), Mathf.Clamp01(0.25f + up * 0.9f), near ? 0.45f : 0.95f, dice.Next(4), Any(-0.5f, 0.5f)));
                    }
                }
            puffs.Sort((p, q) => p.at.y.CompareTo(q.at.y));
            var points = new List<Vector3>();
            var uv = new List<Vector4>();
            var more = new List<Vector4>();
            var faces = new List<int>();
            foreach (var p in puffs)
            {
                int n = points.Count;
                for (int k = 0; k < 4; k++)
                {
                    points.Add(p.at);
                    uv.Add(new Vector4(k == 1 || k == 2 ? 1f : -1f, k > 1 ? 1f : -1f, p.which, p.turn));
                    more.Add(new Vector4(p.size, p.high, p.solid, 0f));
                }
                Quad(faces, n);
            }
            var m = new Mesh { name = "Clouds" };
            m.SetVertices(points); m.SetUVs(0, uv); m.SetUVs(1, more); m.SetTriangles(faces, 0);
            return m;
        }

        static void Quad(List<int> faces, int n) { faces.Add(n); faces.Add(n + 1); faces.Add(n + 2); faces.Add(n); faces.Add(n + 2); faces.Add(n + 3); }

        static Mesh Wind()
        {
            var dice = new System.Random(3);
            float Any(float from, float to) => from + (to - from) * (float)dice.NextDouble();
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var more = new List<Vector3>();
            var faces = new List<int>();
            for (int i = 0; i < 320; i++)
            {
                var at = new Vector3(Any(0f, 1f), Any(0f, 1f), Any(0f, 1f));
                var kind = new Vector3(Any(0.8f, 3.2f), Any(0.25f, 1f), Any(0.006f, 0.012f));
                int n = points.Count;
                for (int k = 0; k < 4; k++) { points.Add(at); uv.Add(new Vector2(k == 1 || k == 2 ? 1f : -1f, k > 1 ? 1f : 0f)); more.Add(kind); }
                Quad(faces, n);
            }
            var m = new Mesh { name = "Wind" };
            m.SetVertices(points); m.SetUVs(0, uv); m.SetUVs(1, more); m.SetTriangles(faces, 0);
            return m;
        }
    }
}
