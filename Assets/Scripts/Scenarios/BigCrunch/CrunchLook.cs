using UnityEngine;

namespace Crunch
{
    /// <summary>What CrunchGlow.shader draws: see there.</summary>
    public enum Glow { Gas, Swirl, Ring, Power, Wave, Dot, Tail, Sash }

    /// <summary>
    /// The Deep field look: a photo by a space telescope. Its colours, shaders and simple shapes. All numbers go back to the mock-up
    /// (looks.js, LOOKS.deep, gone by now).
    /// </summary>
    public static class CrunchLook
    {
        static Vector4 Hex(int rgb) => new Vector4((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, 1f);
        /// <summary>The first god is fire, the second is ice, and nobody's galaxies are pale. These are numbers for the film, so never through Color, which Unity may change.</summary>
        public static readonly Vector4[] Team = { Hex(0xff7a35), Hex(0x4aa0ff), Hex(0xd9a8ff) };
        /// <summary>The planets of each.</summary>
        public static readonly Vector4[][] Planets =
        {
            new[] { Hex(0xff9a4a), Hex(0xffd9a0), Hex(0xff5a36), Hex(0xe8a070), Hex(0xfff1d6) },
            new[] { Hex(0x5ab4ff), Hex(0xbfe6ff), Hex(0x3f6dff), Hex(0x7fe0e8), Hex(0xffffff) },
            new[] { Hex(0xd9a8ff), Hex(0xb7a2c9), Hex(0xffffff), Hex(0x8f7bb8), Hex(0xe6c7ff) },
        };
        public static readonly Vector4 White = new Vector4(1f, 1f, 1f, 1f), Bad = Hex(0xff3050);

        public static Material Get(string shader)
        {
            var s = Resources.Load<Shader>("BigCrunch/" + shader);
            if (s == null) Debug.LogError("Missing shader: Resources/BigCrunch/" + shader);
            return new Material(s) { name = shader, hideFlags = HideFlags.DontSave };
        }

        public static GameObject Thing(Transform parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }

        static Mesh flat, up, ball;
        /// <summary>From -1 to 1, lying on the ground.</summary>
        public static Mesh Flat => flat != null ? flat : flat = Square(new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, 1f));
        /// <summary>The same, upright.</summary>
        public static Mesh Upright => up != null ? up : up = Square(new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f));

        static Mesh Square(Vector3 x, Vector3 y)
        {
            var m = new Mesh { name = "Square", hideFlags = HideFlags.DontSave };
            m.SetVertices(new[] { -x - y, x - y, y - x, x + y });
            m.SetUVs(0, new[] { new Vector4(0f, 0f, 0f, 0f), new Vector4(1f, 0f, 0f, 0f), new Vector4(0f, 1f, 0f, 0f), new Vector4(1f, 1f, 0f, 0f) });
            m.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A ball of radius 1.</summary>
        public static Mesh Ball
        {
            get
            {
                if (ball != null) return ball;
                const int round = 40, high = 24;
                var at = new Vector3[(round + 1) * (high + 1)];
                var corners = new int[round * high * 6];
                for (int k = 0, i = 0; k <= high; k++) for (int j = 0; j <= round; j++, i++) { float a = j * 2f * Mathf.PI / round, e = k * Mathf.PI / high; at[i] = new Vector3(Mathf.Sin(e) * Mathf.Cos(a), Mathf.Cos(e), Mathf.Sin(e) * Mathf.Sin(a)); }
                for (int k = 0, c = 0; k < high; k++) for (int j = 0; j < round; j++) { int a = k * (round + 1) + j, b = a + round + 1; corners[c++] = a; corners[c++] = b; corners[c++] = a + 1; corners[c++] = a + 1; corners[c++] = b; corners[c++] = b + 1; }
                ball = new Mesh { name = "Ball", hideFlags = HideFlags.DontSave };
                ball.SetVertices(at); ball.SetTriangles(corners, 0);
                ball.RecalculateBounds();
                return ball;
            }
        }
    }
}
