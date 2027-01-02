using System.Collections.Generic;
using Picnic.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Picnic
{
    /// <summary>What the view is put together from: the meadow and everything that stands there from the start.</summary>
    public sealed partial class PicnicView
    {
        readonly List<Object> own = new List<Object>(); // meshes and materials that go when this goes

        /// <summary>Gives something that has a mesh its paint.</summary>
        public static MeshRenderer Dress(GameObject go, Material material, bool casts)
        {
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = casts ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = casts;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }

        GameObject Put(Mesh mesh, Transform parent, Vector3 at, Material material, bool casts)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            Dress(go, material, casts);
            return go;
        }
        GameObject Put(string model, Transform parent, Vector3 at, Material material, bool casts) => Put(PicnicLook.Mesh(model), parent, at, material, casts);
        GameObject Put(string model, Transform parent, Vector3 at) => Put(model, parent, at, solid, true);

        /// <param name="z">To the front, as in the rules.</param>
        Transform Plant(string model, float x, float z, float size, float turn)
        {
            var tr = Put(model, world, new Vector3(x, 0f, -z)).transform;
            tr.localRotation = Turned(-turn);
            tr.localScale = Vector3.one * size;
            return tr;
        }

        static readonly float[,] trees =
        {
            { -16.2f, -7.6f, 1.25f }, { -13.4f, -9.6f, 1.5f }, { -9.6f, -9.4f, 1.15f }, { 16.4f, -7.9f, 1.35f }, { 13.2f, -9.5f, 1.15f }, { 10.2f, -9.9f, 1.5f }, { -4.4f, -10.4f, 1.35f }, { 4.9f, -10.2f, 1.2f },
            { 0.2f, -11.2f, 1.5f }, { -18.8f, -3.4f, 1.4f }, { 18.9f, -3.8f, 1.3f }, { -19f, 2f, 1.2f }, { 19f, 2.5f, 1.45f }, { 7.6f, -12f, 1.4f }, { -7f, -12.4f, 1.5f },
        };
        static readonly float[,] bushes =
        {
            { -7.6f, -7.1f, 0.95f }, { -2.3f, -7.3f, 1.1f }, { 2.6f, -7.2f, 0.9f }, { 7.4f, -7.2f, 1.1f }, { -16.6f, 5.9f, 1.3f }, { 16.8f, 5.6f, 1.2f }, { -11.6f, -7.1f, 0.9f }, { 12f, -7f, 0.95f },
        };

        void Ground()
        {
            var lawn = PicnicLook.Paint("PicnicLawn");
            own.Add(lawn);
            Mesh Sheet(string name, int across, int along, System.Func<float, float, Vector3> where)
            {
                var at = new List<Vector3>(); var corners = new List<int>();
                for (int i = 0; i <= across; i++) for (int k = 0; k <= along; k++) at.Add(where((float)i / across, (float)k / along));
                for (int i = 0; i < across; i++) for (int k = 0; k < along; k++) { int a = i * (along + 1) + k, b = a + along + 1; corners.Add(a); corners.Add(a + 1); corners.Add(b + 1); corners.Add(a); corners.Add(b + 1); corners.Add(b); }
                var normals = new Vector3[at.Count];
                for (int i = 0; i < corners.Count; i += 3) { var n = Vector3.Cross(at[corners[i + 1]] - at[corners[i]], at[corners[i + 2]] - at[corners[i]]); for (int k = 0; k < 3; k++) normals[corners[i + k]] += n; }
                for (int i = 0; i < normals.Length; i++) normals[i] = normals[i].normalized;
                var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                mesh.SetVertices(at); mesh.SetNormals(normals); mesh.SetTriangles(corners, 0);
                mesh.RecalculateBounds();
                own.Add(mesh);
                return mesh;
            }
            Put(Sheet("Lawn", 1, 1, (x, z) => new Vector3(x * 130f - 65f, 0f, z * 90f - 45f)), world, Vector3.zero, lawn, true);
            for (int s = 0; s < 2; s++)
            {
                var cloth = PicnicLook.Paint("PicnicCloth");
                own.Add(cloth);
                cloth.SetVector("_Team", PicnicLook.Team[s].linear);
                // It lies on grass, and is thinner at its edges.
                var sheet = Sheet("Blanket", 24, 60, (i, k) =>
                {
                    float x = (i - 0.5f) * 2.95f, z = (k - 0.5f) * (Rules.Rows - 0.1f), edge = Mathf.Min(1.475f - Mathf.Abs(x), Rules.Rows * 0.5f - 0.05f - Mathf.Abs(z));
                    return new Vector3(x, 0.085f + 0.03f * Mathf.Sin(x * 2.1f - z * 1.3f + s) * Mathf.Sin(-z * 1.7f) - 0.05f * Mathf.Max(0f, 1f - edge / 0.14f), z);
                });
                Put(sheet, world, World(s, new Vector2(Rules.Cols + 1.56f, Rules.Rows * 0.5f)), cloth, true);
            }
            hill = Plant("hill", 0f, 0f, 0.98f, 0f);
            var luck = new Luck(11);
            for (int i = 0; i < trees.GetLength(0); i++) Plant("tree", trees[i, 0] * 0.93f, trees[i, 1] + 1f, trees[i, 2], luck.Next() * 6f);
            for (int i = 0; i < bushes.GetLength(0); i++) { int which = (int)(luck.Next() * 3f); Plant("bush " + which, bushes[i, 0] * 0.9f, bushes[i, 1] + (bushes[i, 1] < 0f ? 1f : -0.6f), bushes[i, 2], luck.Next() * 6f); }
            for (int i = 0; i < 64; i++)
            {
                float x = luck.Next() * 36f - 18f;
                bool behind = luck.Next() < 0.5f;
                float z = behind ? -Rules.Rows * 0.5f - 0.9f - luck.Next() * 3.4f : Rules.Rows * 0.5f + 0.85f + luck.Next() * 2.8f;
                if (Mathf.Abs(x) < 0.4f && behind) continue;
                string what = luck.Next() < 0.2f ? "mushroom" : "flower " + (int)(luck.Next() * 4f);
                Plant(what, x, z, 0.55f + luck.Next() * 0.4f, luck.Next() * 6f);
            }
            for (int s = 0; s < 2; s++) Plant("basket", (s == 1 ? 1f : -1f) * (Rules.Cols + 4.6f), -Rules.Rows * 0.5f + 0.9f, 1.15f, s == 1 ? -0.5f : 0.5f);
        }

        Child Kid(int s)
        {
            var c = new Child { Root = new GameObject("Child").transform };
            c.Root.SetParent(world, false);
            c.Root.localPosition = new Vector3((s == 1 ? 1f : -1f) * (Rules.Cols + 4.5f), 0f, -0.2f);
            c.Root.localRotation = Turned(s == 1 ? -Mathf.PI - 0.4f : 0.4f);
            c.Root.localScale = Vector3.one * 1.18f;
            Put("body " + s, c.Root, Vector3.zero);
            c.Head = Put("head " + s, c.Root, Vector3.up * 1.24f).transform;
            for (int i = 0; i < 2; i++) c.Arms[i] = Put("arm " + s, c.Root, new Vector3(0.02f, 0.74f, i == 1 ? -0.38f : 0.38f)).transform;
            return c;
        }

        Standing Build(int s, Tower w)
        {
            string name = tools[(int)w.What];
            var root = new GameObject("Tower");
            root.transform.SetParent(world, false);
            root.transform.localPosition = World(s, w.At, 0.045f);
            if (w.What == Tool.Juice) root.transform.localRotation = Turned(-((w.Id * 7 % 5 - 2) * 0.12f + (s == 1 ? 0f : 0.1f)));
            var m = new Standing { Root = root, Born = t, Yaw = s == 1 ? 0f : Mathf.PI, Face = s == 1 ? 0f : Mathf.PI };
            m.Base = Put("base " + name, root.transform, Vector3.zero).transform;
            m.Base.GetComponent<MeshRenderer>().SetPropertyBlock(teams[s]);
            if (w.What == Tool.Juice) return m;
            m.Head = Put("head " + name, root.transform, Vector3.up * neck[(int)w.What]).transform;
            if (w.What != Tool.Glass) return m;
            m.Lens = Put(Pane(), m.Head, Vector3.up * 0.82f, flat, false).GetComponent<MeshRenderer>();
            m.Glow = new MaterialPropertyBlock();
            return m;
        }

        Mesh pane;
        /// <summary>The glass in a magnifying glass: a white disc across x, which the paint colours.</summary>
        Mesh Pane()
        {
            if (pane != null) return pane;
            var at = new List<Vector3>(); var colors = new List<Color32>(); var corners = new List<int>();
            for (int i = 0; i < 30; i++) { float a = i * Mathf.PI / 15f; at.Add(new Vector3(0f, Mathf.Cos(a) * 0.28f, Mathf.Sin(a) * 0.28f)); colors.Add(new Color32(255, 255, 255, 255)); if (i > 1) { corners.Add(0); corners.Add(i - 1); corners.Add(i); } }
            pane = new Mesh { name = "Glass", hideFlags = HideFlags.DontSave };
            pane.SetVertices(at); pane.SetColors(colors); pane.SetTriangles(corners, 0);
            pane.RecalculateBounds();
            own.Add(pane);
            return pane;
        }

        static readonly int tint = Shader.PropertyToID("_Tint");
        static void Lens(Standing m, Color c) { m.Glow.SetVector(tint, new Vector4(c.linear.r, c.linear.g, c.linear.b, c.a)); m.Lens.SetPropertyBlock(m.Glow); }
    }
}
