using System.Collections.Generic;
using HalfPipe.Sim;
using UnityEngine;

namespace HalfPipe
{
    /// <summary>What a corner belongs to, for HalfWorld.shader.</summary>
    public enum Kind { Pipe, Rail, Tower, Gate, Bike, Piece, Sky = 9 }

    /// <summary>
    /// The Daylight look: the two colours, the shaders, and corners being collected for a mesh. All of it goes back to the still pictures in
    /// Art/HalfLight/source (stills.js), and Tools/HalfPress holds the two against each other.
    /// </summary>
    public static class HalfLook
    {
        /// <summary>Whoever sits here is always the blue one, and their rival the red one. These are numbers for the film, so never through Color, which Unity may change.</summary>
        public static readonly Vector4[] Light = { new Vector4(0f, 0.52f, 0.95f, 1f), new Vector4(1f, 0.25f, 0.08f, 1f) };
        public static readonly Color32 Paint = new Color32(245, 247, 250, 0), Dark = new Color32(33, 38, 48, 0), Yellow = new Color32(255, 204, 13, 0);

        /// <summary>Where the sun is, to the right, up and ahead: it goes along with the track, so that the left wall always lies in the shade. In the open, and in tunnels.</summary>
        static readonly Vector3 sun = new Vector3(-0.767271f, 0.579087f, 0.275597f), inside = new Vector3(-0.770187f, 0.577693f, 0.270340f);

        public static Vector3 Sun(float s, float shut)
        {
            Track.At(s, out _, out var t, out var u, out var n);
            var at = Vector3.Lerp(sun, inside, shut);
            return (n * at.x + u * at.y + t * at.z).normalized;
        }

        public static Material Get(string shader)
        {
            var s = Resources.Load<Shader>("HalfLight/" + shader);
            if (s == null) Debug.LogError("Missing shader: Resources/HalfLight/" + shader);
            return new Material(s) { name = shader, hideFlags = HideFlags.DontSave };
        }

        static Texture2D clouds;
        public static Texture2D Clouds
        {
            get
            {
                if (clouds != null) return clouds;
                const int w = 854, h = 571;
                var b = Resources.Load<TextAsset>("HalfLight/Clouds").bytes;
                var px = new Color32[w * h];
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(b[i], b[i], b[i], 255);
                clouds = new Texture2D(w, h, TextureFormat.RGBA32, false, true) { name = "Clouds", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                clouds.SetPixels32(px);
                clouds.Apply(false, true);
                return clouds;
            }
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
    }

    /// <summary>Corners on their way into a mesh.</summary>
    public sealed class HalfHeap
    {
        readonly List<Vector3> at = new List<Vector3>(), ways = new List<Vector3>();
        readonly List<Vector4> what = new List<Vector4>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> corners = new List<int>();
        static readonly Color32 white = new Color32(255, 255, 255, 0);

        public int Count => at.Count;
        public void Clear() { at.Clear(); ways.Clear(); what.Clear(); colors.Clear(); corners.Clear(); }

        public int Corner(Vector3 p, Vector3 n, Vector4 k, Color32 c) { at.Add(p); ways.Add(n); what.Add(k); colors.Add(c); return at.Count - 1; }
        public int Corner(Vector3 p, Vector3 n, Vector4 k) => Corner(p, n, k, white);
        public void Three(int a, int b, int c) { corners.Add(a); corners.Add(b); corners.Add(c); }
        public void Four(int a, int b, int c, int d) { Three(a, b, c); Three(a, c, d); }

        /// <summary>A flat piece with four corners.</summary>
        public void Flat(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 ka, Vector4 kb, Vector4 kc, Vector4 kd, Color32 color)
        {
            var n = Vector3.Cross(b - a, d - a).normalized;
            Four(Corner(a, n, ka, color), Corner(b, n, kb, color), Corner(c, n, kc, color), Corner(d, n, kd, color));
        }
        public void Flat(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 k) => Flat(a, b, c, d, k, k, k, k, white);

        /// <summary>wide: it moves about, so never leave it out.</summary>
        public Mesh Into(Mesh mesh, bool wide = false)
        {
            if (mesh == null) { mesh = new Mesh { hideFlags = HideFlags.DontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; if (wide) mesh.MarkDynamic(); }
            mesh.Clear();
            if (at.Count == 0) return mesh;
            mesh.SetVertices(at); mesh.SetNormals(ways); mesh.SetColors(colors); mesh.SetUVs(0, what); mesh.SetTriangles(corners, 0);
            if (wide) mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 8000f); else mesh.RecalculateBounds();
            return mesh;
        }
    }
}
