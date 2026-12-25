using System.Collections.Generic;
using Fall.Sim;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Fall
{
    /// <summary>
    /// Brings in what was made in Blender (see Art/Blockfall) and draws what FallScene says: all that are the same model in one go,
    /// for one camera at a time. One material does for everything solid: the models say what they are made of.
    /// </summary>
    public sealed class FallLook
    {
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly int tint = Shader.PropertyToID("_Tint"), team = Shader.PropertyToID("_Team"), pile = Shader.PropertyToID("_FallPile"), above = Shader.PropertyToID("_FallOver");
        static readonly int time = Shader.PropertyToID("_FallTime"), lamp = Shader.PropertyToID("_FallLamp"), air = Shader.PropertyToID("_FallAir"), flash = Shader.PropertyToID("_FallFlash"), flashColor = Shader.PropertyToID("_FallFlashColor"), sun = Shader.PropertyToID("_FallSun");

        sealed class Shape { public Mesh Mesh; public Matrix4x4 Rest; } // Rest: the model's own node, as the file has it

        readonly Shape[] shapes = new Shape[(int)Model.Count];
        readonly Matrix4x4[] at = new Matrix4x4[FallScene.Batch.Most];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly List<Object> made = new List<Object>();
        readonly Texture3D solid;
        readonly Texture2D over;
        readonly FallShade shade = new FallShade();
        readonly Mesh puffs;
        bool began;

        public static Material Get(string shader)
        {
            if (materials.TryGetValue(shader, out var m) && m != null) return m;
            var s = Resources.Load<Shader>("Blockfall/" + shader);
            if (s == null) { Debug.LogError("Missing shader: Resources/Blockfall/" + shader); s = Make.LitBase.shader; }
            m = new Material(s) { name = shader, hideFlags = HideFlags.DontUnloadUnusedAsset, enableInstancing = SystemInfo.supportsInstancing };
            return materials[shader] = m;
        }

        public FallLook(Transform root)
        {
            var parts = new Dictionary<string, MeshFilter>();
            foreach (var file in new[] { "Blocks", "Shaft", "Runner" })
            {
                var source = Resources.Load<GameObject>("Blockfall/" + file);
                if (source == null) { Debug.LogError("Missing model: Resources/Blockfall/" + file); continue; }
                foreach (var f in source.GetComponentsInChildren<MeshFilter>(true)) parts[f.name] = f;
            }
            for (var m = Model.Cell0; m < Model.Tile; m++)
            {
                if (parts.TryGetValue(m.ToString(), out var f)) shapes[(int)m] = new Shape { Mesh = f.sharedMesh, Rest = f.transform.localToWorldMatrix };
                else Debug.LogError("Missing part: " + m);
            }
            shapes[(int)Model.Tile] = new Shape { Mesh = Keep(Squares("Tile", false)), Rest = Matrix4x4.identity };
            shapes[(int)Model.Box] = new Shape { Mesh = Keep(Squares("Box", true)), Rest = Matrix4x4.identity };

            solid = Keep(new Texture3D(FallShade.Wide, FallShade.High, FallShade.Wide, GraphicsFormat.R8_UNorm, TextureCreationFlags.None) { name = "Pile", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear });
            over = Keep(new Texture2D(FallShade.Wide, FallShade.Wide, GraphicsFormat.R8_UNorm, TextureCreationFlags.None) { name = "Over", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear });

            Surface("Haze", root, Keep(Ball()), "FallSky");
            puffs = Keep(new Mesh { name = "Puffs" });
            puffs.MarkDynamic();
            var corners = new int[FallFx.Squares * 6];
            for (int i = 0; i < FallFx.Squares; i++)
            {
                int v = i * 4, k = i * 6;
                corners[k] = v; corners[k + 1] = v + 2; corners[k + 2] = v + 1; corners[k + 3] = v + 1; corners[k + 4] = v + 2; corners[k + 5] = v + 3;
            }
            puffs.vertices = new Vector3[FallFx.Squares * 4];
            puffs.triangles = corners;
            Surface("Puffs", root, puffs, "FallPuff");
        }

        T Keep<T>(T thing) where T : Object { made.Add(thing); return thing; }
        public void Drop() { foreach (var o in made) Object.Destroy(o); made.Clear(); }

        /// <summary>A mesh made by code, drawn wherever the camera looks.</summary>
        static void Surface(string name, Transform parent, Mesh mesh, string shader)
        {
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Get(shader);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        /// <summary>A square on the ground, 1 across, or the six sides of a cube. uv runs from -1 to 1.</summary>
        static Mesh Squares(string name, bool cube)
        {
            var p = new List<Vector3>();
            var uv = new List<Vector2>();
            var corners = new List<int>();
            void Side(Vector3 mid, Vector3 x, Vector3 y)
            {
                int i = p.Count;
                for (int k = 0; k < 4; k++) { float a = (k & 1) * 2f - 1f, b = (k >> 1) * 2f - 1f; p.Add(mid + x * (a * 0.5f) + y * (b * 0.5f)); uv.Add(new Vector2(a, b)); }
                corners.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
            }
            if (!cube) Side(Vector3.zero, Vector3.right, Vector3.forward);
            else
            {
                Side(Vector3.up * 0.5f, Vector3.right, Vector3.forward); Side(Vector3.down * 0.5f, Vector3.right, Vector3.back);
                Side(Vector3.back * 0.5f, Vector3.right, Vector3.up); Side(Vector3.forward * 0.5f, Vector3.left, Vector3.up);
                Side(Vector3.right * 0.5f, Vector3.forward, Vector3.up); Side(Vector3.left * 0.5f, Vector3.back, Vector3.up);
            }
            var m = new Mesh { name = name };
            m.SetVertices(p); m.SetUVs(0, uv); m.SetTriangles(corners, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A ball round the viewer, seen from inside.</summary>
        static Mesh Ball()
        {
            const int Round = 24, High = 14;
            var p = new List<Vector3>();
            var corners = new List<int>();
            for (int y = 0; y <= High; y++)
                for (int x = 0; x <= Round; x++)
                {
                    p.Add(Geo.Way(x * 360f / Round, -90f + y * 180f / High));
                    if (y == High || x == Round) continue;
                    int i = y * (Round + 1) + x;
                    corners.AddRange(new[] { i, i + 1, i + Round + 1, i + 1, i + Round + 2, i + Round + 1 });
                }
            var m = new Mesh { name = "Haze" };
            m.SetVertices(p); m.SetTriangles(corners, 0);
            return m;
        }

        /// <summary>What is the same for every camera: light, shade and puffs.</summary>
        public void Set(FallState s, FallDanger danger, FallMood mood, FallFx fx)
        {
            Shader.SetGlobalVector(time, mood.Time); Shader.SetGlobalVector(lamp, mood.Lamp); Shader.SetGlobalVector(air, mood.Air);
            Shader.SetGlobalVector(flash, mood.Flash); Shader.SetGlobalVector(flashColor, mood.FlashColor); Shader.SetGlobalVector(sun, FallMood.ToSun);
            if (shade.Look(s, danger) || !began) { solid.SetPixelData(shade.Pile, 0); solid.Apply(false); }
            over.SetPixelData(shade.Over, 0); over.Apply(false);
            Shader.SetGlobalTexture(pile, solid); Shader.SetGlobalTexture(above, over);
            began = true;
            fx.Close();
            puffs.vertices = fx.At; puffs.SetUVs(0, fx.Uv); puffs.SetUVs(1, fx.Made); puffs.colors = fx.Colors;
        }

        /// <summary>Everything solid, and the marks, for one camera.</summary>
        public void Draw(FallScene scene, Camera cam)
        {
            Material solid = Get("FallSolid"), mark = Get("FallMark");
            for (int m = 0; m < (int)Model.Count; m++)
            {
                var shape = shapes[m];
                if (shape == null) continue;
                bool marks = m >= (int)Model.Tile;
                for (int c = 0; c < (int)Cast.Count; c++)
                    foreach (var b in scene.All[m, c])
                    {
                        if (b.Count == 0) continue;
                        var cast = marks || c == (int)Cast.None ? ShadowCastingMode.Off : c == (int)Cast.Only ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
                        for (int i = 0; i < b.Count; i++) at[i] = b.At[i] * shape.Rest;
                        if (SystemInfo.supportsInstancing)
                        {
                            block.Clear();
                            block.SetVectorArray(tint, b.Tint); block.SetVectorArray(team, b.Team);
                            Graphics.DrawMeshInstanced(shape.Mesh, 0, marks ? mark : solid, at, b.Count, block, cast, !marks, 0, cam);
                            continue;
                        }
                        for (int i = 0; i < b.Count; i++)
                        {
                            block.Clear();
                            block.SetVector(tint, b.Tint[i]); block.SetVector(team, b.Team[i]);
                            Graphics.DrawMesh(shape.Mesh, at[i], marks ? mark : solid, 0, cam, 0, block, cast, !marks);
                        }
                    }
            }
        }
    }
}
