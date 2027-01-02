using System.Threading.Tasks;
using Cursed.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cursed
{
    /// <summary>
    /// The house and everyone in it as Unity's meshes. Built the first time the game is played, which takes a moment, and
    /// kept from then on.
    /// </summary>
    public static class CurseModels
    {
        public static readonly Mesh[] Rooms = new Mesh[House.Rooms.Length];
        public static Mesh Leaf { get; private set; }
        public static Figure It { get; private set; }
        public static readonly Visitor[] Visitors = new Visitor[2];
        public static readonly Hands[] Hands = new Hands[2];
        static readonly Mesh[] skins = new Mesh[5]; // it, both visitors, both players' own hands
        static Texture2D shade, rays;
        static Shader shader, echo;

        /// <summary>What they wear: their own colour, but as old velvet.</summary>
        static Color Coat(int player)
        {
            var c = Make.PlayerColors[player];
            float grey = (c.r + c.g + c.b) / 3f;
            return new Color(Mathf.Lerp(c.r, grey, 0.25f) * 0.6f, Mathf.Lerp(c.g, grey, 0.25f) * 0.6f, Mathf.Lerp(c.b, grey, 0.25f) * 0.6f);
        }

        public static void Prepare()
        {
            if (shader == null) shader = Resources.Load<Shader>("CurseLit");
            if (shader == null) { Debug.LogError("Missing shader: Resources/CurseLit"); shader = Make.LitBase.shader; }
            if (echo == null) echo = Resources.Load<Shader>("CurseEcho");
            if (Leaf == null) Build();
            Shader.SetGlobalTexture("_CurseShade", shade);
            Shader.SetGlobalTexture("_CurseRay", rays);
            Shader.SetGlobalVectorArray("_CurseLamp", Mood.Lamps);
            Shader.SetGlobalVectorArray("_CurseRoom", Mood.Rooms);
            Shader.SetGlobalVectorArray("_CurseWindow", Mood.Windows);
            Shader.SetGlobalVector("_CurseAir", Mood.Air);
        }

        static void Build()
        {
            int rooms = Rooms.Length;
            var made = new Carpenter[rooms + 1];
            var coats = new[] { Coat(0), Coat(1) };
            Color32[] map = null;
            void Work(int i)
            {
                if (i < rooms) made[i] = Cursed.Rooms.Build(i);
                else if (i == rooms) made[i] = Cursed.Rooms.Leaf();
                else if (i == rooms + 1) map = Shade.Bake();
                else if (i == rooms + 2) It = new Figure();
                else if (i < rooms + 5) Visitors[i - rooms - 3] = new Visitor(coats[i - rooms - 3], i - rooms - 3);
                else Hands[i - rooms - 5] = new Hands(coats[i - rooms - 5]);
            }
            if (Application.platform == RuntimePlatform.WebGLPlayer) for (int i = 0; i < rooms + 7; i++) Work(i); // has no threads
            else Parallel.For(0, rooms + 7, Work);

            for (int i = 0; i < rooms; i++) Rooms[i] = Bake(made[i], ((Place)i).ToString());
            skins[0] = Bake(It.Shape, "It", It);
            for (int i = 0; i < 2; i++) { skins[1 + i] = Bake(Visitors[i].Shape, "Visitor", Visitors[i]); skins[3 + i] = Bake(Hands[i].Shape, "Hands", Hands[i]); }

            shade = new Texture2D(Shade.Size, Shade.Size, TextureFormat.RGBA32, false, true) { name = "Curse shade", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            shade.SetPixels32(map);
            shade.Apply(false, true);
            rays = new Texture2D(Shade.Angles, 2, TextureFormat.RGBAFloat, false, true) { name = "Curse lights", filterMode = FilterMode.Point, wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            Leaf = Bake(made[rooms], "Door"); // last: this is what says that all of it is there
        }

        static Mesh Bake(Carpenter c, string name, Rig rig = null)
        {
            var m = new Mesh { name = name, indexFormat = c.Points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.SetVertices(c.Points);
            m.SetNormals(c.Normals);
            m.SetColors(c.Colors);
            m.SetUVs(0, c.Paint);
            m.SetTriangles(c.Triangles, 0);
            m.RecalculateBounds();
            if (rig == null) { m.UploadMeshData(true); return m; }

            var weights = new BoneWeight[c.Weights.Count];
            for (int i = 0; i < weights.Length; i++)
            {
                var w = c.Weights[i];
                weights[i] = new BoneWeight { boneIndex0 = w.A, boneIndex1 = w.B, boneIndex2 = w.C, weight0 = w.OnA, weight1 = w.OnB, weight2 = w.OnC };
            }
            m.boneWeights = weights;
            var bind = new Matrix4x4[rig.Rest.Length];
            for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.TRS(rig.Rest[i].At, Turn(rig.Rest[i]), Vector3.one).inverse;
            m.bindposes = bind;
            return m;
        }

        public static Quaternion Turn(in Pose p) => Quaternion.LookRotation(p.Z, p.Y);

        /// <summary>The light at this moment, for everything drawn from now on.</summary>
        public static void Light(Mood m)
        {
            rays.SetPixelData(m.Rays, 0);
            rays.Apply(false);
            Shader.SetGlobalVectorArray("_CurseLight", m.Lights);
            Shader.SetGlobalVectorArray("_CurseDoor", m.Doors);
            Shader.SetGlobalVectorArray("_CurseCarry", m.Carried);
            Shader.SetGlobalVectorArray("_CurseCarryLight", m.CarriedLights);
            Shader.SetGlobalVectorArray("_CurseBody", m.Bodies);
            Shader.SetGlobalVectorArray("_CursePulse", m.Pulses);
            Shader.SetGlobalVector("_CurseMoon", m.Moon);
            Shader.SetGlobalVector("_CurseTime", m.Clock);
        }

        /// <summary>What everything here is made of. haunt: see CurseLit.cginc.</summary>
        public static Material Paint(Vector4 haunt = default)
        {
            var m = new Material(shader);
            m.SetVector("_Haunt", haunt);
            return m;
        }

        /// <summary>Something without bones.</summary>
        public static Transform Add(Mesh mesh, Transform parent, Material paint, int layer = 0)
        {
            var go = new GameObject(mesh.name) { layer = layer };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            Plain(go.AddComponent<MeshRenderer>(), paint);
            return go.transform;
        }

        static void Plain(Renderer r, Material paint)
        {
            r.sharedMaterial = paint;
            r.shadowCastingMode = ShadowCastingMode.Off; // no light of Unity's shines here
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        /// <summary>A Rig on screen.</summary>
        public sealed class Puppet
        {
            public readonly Transform Root;
            public readonly Material Paint;
            readonly GameObject skin;
            GameObject ghost;
            Material glow;
            readonly Rig rig;
            readonly Transform[] bones;

            Puppet(Rig rig, Mesh mesh, Transform parent, Vector4 haunt)
            {
                this.rig = rig;
                Root = new GameObject(mesh.name).transform;
                Root.SetParent(parent, false);
                bones = new Transform[rig.Rest.Length];
                for (int i = 0; i < bones.Length; i++)
                {
                    bones[i] = new GameObject("Bone").transform;
                    bones[i].SetParent(Root, false);
                }
                skin = Dress("Skin", mesh, Paint = CurseModels.Paint(haunt));
            }

            GameObject Dress(string name, Mesh mesh, Material paint)
            {
                var go = new GameObject(name);
                go.transform.SetParent(Root, false);
                var r = go.AddComponent<SkinnedMeshRenderer>();
                Plain(r, paint);
                r.sharedMesh = mesh;
                r.bones = bones;
                r.quality = SkinQuality.Bone4;
                r.updateWhenOffscreen = false;
                r.localBounds = new Bounds(new Vector3(0f, 1f, 0f), Vector3.one * 5f);
                return go;
            }

            /// <summary>Glows through walls, on this layer. How much: rgb its light, a from 0 (not at all) to 1.</summary>
            public void Echo(Vector4 light, int layer)
            {
                bool on = light.w > 0.003f && echo != null;
                if (on && ghost == null) ghost = Dress("Echo", skin.GetComponent<SkinnedMeshRenderer>().sharedMesh, glow = new Material(echo));
                if (ghost == null) return;
                if (ghost.activeSelf != on) ghost.SetActive(on);
                if (!on) return;
                ghost.layer = layer;
                glow.SetVector(echoes, light);
            }
            static readonly int echoes = Shader.PropertyToID("_Echo");

            public static Puppet Figure(Transform parent) => new Puppet(It, skins[0], parent, new Vector4(0f, 0f, 1f, 0f));
            public static Puppet Visitor(int who, Transform parent) => new Puppet(Visitors[who], skins[1 + who], parent, default);
            public static Puppet Hands(int who, Transform eye) => new Puppet(CurseModels.Hands[who], skins[3 + who], eye, new Vector4(0f, 0f, 0f, 1f));

            public int Layer { get => skin.layer; set { if (skin.layer != value) skin.layer = value; } }
            public bool Shown { set { if (skin.activeSelf != value) skin.SetActive(value); } }
            public Vector4 Haunt { set => Paint.SetVector(haunt, value); }
            static readonly int haunt = Shader.PropertyToID("_Haunt");

            /// <summary>Stands the way the rig does now.</summary>
            public void Follow()
            {
                for (int i = 0; i < bones.Length; i++)
                {
                    var p = rig.Now[i];
                    bones[i].localPosition = p.At;
                    bones[i].localRotation = Turn(p);
                }
            }
        }
    }
}
