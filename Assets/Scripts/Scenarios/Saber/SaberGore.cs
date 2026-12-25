using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace Saber
{
    /// <summary>
    /// Hard mode as seen: limbs that come off, what is left behind, and blood in the air, on the floor and on the duelists.
    /// Only for show: what comes off when is up to the rules (Sim.Severs). Tick runs 60 times a second, Draw for every picture.
    /// </summary>
    public class Gore
    {
        /// <summary>How much blood there is: 1 is plenty.</summary>
        const float Amount = 1f;
        /// <summary>The floor inside the kerb, and half the width of the picture that remembers what is on it.</summary>
        const float Floor = 4.6f, Map = 5.2f;
        const int Round = 32, Wounds = 6, Limbs = Part.Count + 1;
        const float Frame = 1f / 60f;

        /// <summary>One of the duelists' meshes, before and after it knew where everything is at rest.</summary>
        class Skin
        {
            public Renderer On;
            public Mesh Was, Now;
            public Material[] Wore, Wears;
            public Transform[] Bones;
            public Matrix4x4[] Binds;
            /// <summary>Which limb each point belongs to: 0 the body, then the bits of Part in order from 1.</summary>
            public int[] Limb;
        }

        /// <summary>Where a limb comes off: in the model at rest, and seen from the bone it is on.</summary>
        class Cut
        {
            public Transform On, End;
            public Vector3 At, Out, Across, Up, Here, Way;
            public Matrix4x4 ToBone;
            /// <summary>The outline of the limb there: how far the skin is from the middle, all the way round.</summary>
            public readonly float[] Skin = new float[Round];
            public GameObject Stump;
            /// <summary>Seconds since it came off, or below 0. Clean: long before anyone was looking, so it no longer bleeds.</summary>
            public float Age = -1f;
            public bool Clean;
            public int Pool = -1;
            public Vector3 Now => On.TransformPoint(Here);
            public Vector3 Facing => On.TransformDirection(Way).normalized;
        }

        /// <summary>A cut that stays open. Heat below 0: nothing but blood.</summary>
        struct Wound { public Vector3 A, B; public float Wide, Age; public bool Hot; }

        /// <summary>A limb by itself: two ends that fall, and what holds them together.</summary>
        class Loose
        {
            public Transform Body;
            public Mesh Mesh;
            public Vector3 A, B, GoA, GoB;
            public Quaternion Turn = Quaternion.identity, Was = Quaternion.identity;
            public Vector3 WasAt;
            public float Length, Thick, Roll, Age;
            public int Limb, Calm;
        }

        struct Drop { public Vector3 At, Way; public float Size, Age, Seed; }
        struct Puff { public Vector3 At, Way; public float Size, Age, Life, Seed; public bool Steam; }
        struct Pool { public Vector3 At; public float Size, Full, Seed; }

        readonly Duelist[] duelists;
        readonly List<Skin>[] skins = { new List<Skin>(), new List<Skin>() };
        readonly Cut[][] cuts = { new Cut[Limbs], new Cut[Limbs] };
        readonly List<Wound>[] wounds = { new List<Wound>(), new List<Wound>() };
        readonly float[] spatter = new float[2];
        readonly List<Loose> loose = new List<Loose>();
        readonly List<Pool> pools = new List<Pool>();
        readonly Drop[] drops = new Drop[1800];
        readonly Puff[] puffs = new Puff[240];
        readonly Transform root;
        readonly Mesh air, stains;
        readonly Material pressing;
        readonly RenderTexture floor;
        readonly CommandBuffer press = new CommandBuffer { name = "Saber stains" };
        int nextDrop, nextPuff, ticks;
        float step = Frame;
        bool wipe = true;

        readonly List<Vector3> points = new List<Vector3>(), marks = new List<Vector3>();
        readonly List<Vector4> uvs = new List<Vector4>(), markUvs = new List<Vector4>();
        readonly List<Color> kinds = new List<Color>();
        readonly List<int> faces = new List<int>(), markFaces = new List<int>();

        public Gore(Transform parent, Duelist[] duelists)
        {
            this.duelists = duelists;
            root = new GameObject("Saber gore").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < 2; i++) Dress(i);

            air = Dynamic("Saber drops");
            Show("Drops", air, new Material(Resources.Load<Shader>("SaberDrops")));
            stains = Dynamic("Saber stains");
            pressing = new Material(Resources.Load<Shader>("SaberStain"));
            var format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R8) ? RenderTextureFormat.R8 : RenderTextureFormat.ARGB32;
            floor = new RenderTexture(1024, 1024, 0, format, RenderTextureReadWrite.Linear) { name = "Saber floor", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, useMipMap = false };
            var wet = new Material(Resources.Load<Shader>("SaberPool"));
            wet.SetTexture("_Stains", floor);
            wet.SetFloat("_Map", Map);
            Show("Floor", Disc(Floor + 0.02f, 0.006f), wet);
        }

        static Mesh Dynamic(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            return mesh;
        }

        GameObject Show(string name, Mesh mesh, params Material[] materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = materials;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        static Mesh Disc(float radius, float high)
        {
            const int n = 48;
            var p = new Vector3[n + 1];
            var t = new int[n * 3];
            p[n] = Vector3.up * high;
            for (int i = 0; i < n; i++)
            {
                float a = i * 2f * Mathf.PI / n;
                p[i] = new Vector3(Mathf.Cos(a) * radius, high, Mathf.Sin(a) * radius);
                t[i * 3] = n; t[i * 3 + 1] = (i + 1) % n; t[i * 3 + 2] = i;
            }
            return new Mesh { name = "Saber floor", vertices = p, triangles = t, hideFlags = HideFlags.DontSave };
        }

        /// <summary>Puts everything back the way it was.</summary>
        public void Destroy()
        {
            Reset(null);
            foreach (var list in skins)
                foreach (var s in list)
                {
                    if (s.On != null) { Wear(s.On, s.Was); s.On.sharedMaterials = s.Wore; }
                    UnityEngine.Object.Destroy(s.Now);
                }
            foreach (var side in cuts)
                foreach (var c in side)
                    if (c != null && c.Stump != null) { UnityEngine.Object.Destroy(c.Stump.GetComponent<MeshFilter>().sharedMesh); UnityEngine.Object.Destroy(c.Stump); }
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true)) { UnityEngine.Object.Destroy(r.GetComponent<MeshFilter>().sharedMesh); UnityEngine.Object.Destroy(r.sharedMaterial); }
            UnityEngine.Object.Destroy(root.gameObject);
            UnityEngine.Object.Destroy(stains);
            UnityEngine.Object.Destroy(pressing);
            floor.Release();
            UnityEngine.Object.Destroy(floor);
            press.Release();
        }

        /// <summary>Clean again. sim: whoever is a limb short already stays that way.</summary>
        public void Reset(Sim sim)
        {
            for (int i = 0; i < drops.Length; i++) drops[i].Size = 0f;
            for (int i = 0; i < puffs.Length; i++) puffs[i].Life = 0f;
            foreach (var l in loose) { UnityEngine.Object.Destroy(l.Mesh); UnityEngine.Object.Destroy(l.Body.gameObject); }
            loose.Clear(); pools.Clear(); marks.Clear(); markUvs.Clear(); markFaces.Clear();
            wipe = true;
            for (int i = 0; i < 2; i++)
            {
                wounds[i].Clear();
                spatter[i] = 0f;
                Settle(i, sim == null ? 0 : sim.P[i].Lost);
            }
        }

        /// <summary>Someone is short of these limbs, without a word about how it happened.</summary>
        public void Settle(int i, int lost)
        {
            duelists[i].Lose(lost, false);
            for (int l = 1; l < Limbs; l++)
            {
                var c = cuts[i][l];
                if (c == null) continue;
                bool gone = (lost & 1 << (l - 1)) != 0;
                if (!gone) { c.Age = -1f; c.Pool = -1; }
                else if (c.Age < 0f) { c.Age = 60f; c.Clean = true; }
                if (c.Stump != null) c.Stump.SetActive(gone);
            }
        }

        // ---------------------------------------------------------------- the models

        static int LimbOf(string bone)
        {
            int right = bone.EndsWith("_R") ? 1 : 0;
            if (bone == "Head" || bone == "Face") return 5;
            if (bone.StartsWith("UpperArm") || bone.StartsWith("Forearm") || bone.StartsWith("Hand") || bone.StartsWith("Grip") || bone.StartsWith("Open")) return 1 + right;
            return bone.StartsWith("Thigh") || bone.StartsWith("Shin") || bone.StartsWith("Foot") ? 3 + right : 0;
        }

        static void Wear(Renderer r, Mesh mesh)
        {
            if (r is SkinnedMeshRenderer s) s.sharedMesh = mesh;
            else r.GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        /// <summary>Gives one of them the shader that can take them apart, and tells every point where it is at rest.</summary>
        void Dress(int i)
        {
            var rig = duelists[i].Model;
            foreach (var r in rig.Drawn)
            {
                var s = new Skin { On = r, Was = r is SkinnedMeshRenderer k ? k.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh, Wore = r.sharedMaterials };
                if (s.Was == null) continue;
                if (!s.Was.isReadable) { Debug.LogWarning($"Saber Duel: {s.Was.name} can't be read, so limbs stay on. Reimport Assets/Resources/Saber."); return; }
                s.Now = UnityEngine.Object.Instantiate(s.Was);
                s.Now.name = s.Was.name + " (hard mode)";
                s.Now.hideFlags = HideFlags.DontSave;
                s.Bones = r is SkinnedMeshRenderer skinned ? skinned.bones : new[] { r.transform };
                s.Binds = r is SkinnedMeshRenderer ? s.Was.bindposes : new[] { Matrix4x4.identity };
                var weights = r is SkinnedMeshRenderer ? s.Was.boneWeights : null;
                var rest = rig.Stood(s.Bones[0]) * s.Binds[0]; // standing still, every bone says the same
                var limbs = Array.ConvertAll(s.Bones, b => LimbOf(b.name));
                Vector3[] p = s.Was.vertices, n = s.Was.normals;
                var where = new Vector4[p.Length];
                s.Limb = new int[p.Length];
                for (int v = 0; v < p.Length; v++)
                {
                    int limb = s.Limb[v] = limbs[weights == null ? 0 : Heaviest(weights[v])];
                    var at = rest.MultiplyPoint3x4(p[v]);
                    where[v] = new Vector4(at.x, at.y, at.z, limb);
                    n[v] = rest.MultiplyVector(n[v]).normalized;
                }
                s.Now.SetUVs(2, new List<Vector3>(n));
                s.Now.SetUVs(3, new List<Vector4>(where));
                s.Wears = Array.ConvertAll(s.Wore, m => Rig.Named(m.name, "SaberGore"));
                Wear(r, s.Now);
                r.sharedMaterials = s.Wears;
                skins[i].Add(s);
            }
            Mark(i, 1, "UpperArm_L", "Forearm_L", 0.235f, "Hand_L");
            Mark(i, 2, "UpperArm_R", "Forearm_R", 0.235f, "Hand_R");
            Mark(i, 3, "Shin_L", "Foot_L", 0.1f, "Foot_L");
            Mark(i, 4, "Shin_R", "Foot_R", 0.1f, "Foot_R");
            Mark(i, 5, "Head", null, 0.035f, null);
        }

        static int Heaviest(BoneWeight w)
        {
            int b = w.boneIndex0;
            float most = w.weight0;
            if (w.weight1 > most) { most = w.weight1; b = w.boneIndex1; }
            if (w.weight2 > most) { most = w.weight2; b = w.boneIndex2; }
            return w.weight3 > most ? w.boneIndex3 : b;
        }

        /// <summary>Works out where a limb comes off: `along` metres down its bone. The head comes off at the neck.</summary>
        void Mark(int i, int limb, string bone, string next, float along, string end)
        {
            var rig = duelists[i].Model;
            var from = rig.Rest(bone);
            var c = new Cut { On = rig.Find(bone), End = end == null ? null : rig.Find(end), Out = next == null ? new Vector3(0f, 1f, 0.12f).normalized : (rig.Rest(next) - from).normalized };
            c.At = from + c.Out * along;
            c.Across = Vector3.Cross(c.Out, Vector3.forward).normalized;
            c.Up = Vector3.Cross(c.Out, c.Across);
            if (limb == 5) for (int k = 0; k < Round; k++) c.Skin[k] = 0.06f;
            else Outline(i, limb, c);
            c.ToBone = rig.Stood(c.On).inverse;
            c.Here = c.ToBone.MultiplyPoint3x4(c.At);
            c.Way = c.ToBone.MultiplyVector(c.Out).normalized;
            cuts[i][limb] = c;

            var mesh = new Mesh { name = "Saber stump", hideFlags = HideFlags.DontSave };
            var made = new Shape();
            made.End(c, limb, 1f, c.ToBone);
            made.Into(mesh, 0);
            c.Stump = Show("Stump", mesh, Rig.Named("Leather", "SaberGore"));
            c.Stump.transform.SetParent(c.On, false);
            c.Stump.SetActive(false);
        }

        /// <summary>Cuts through the model there, for the middle of the limb and how far its skin is from that.</summary>
        void Outline(int i, int limb, Cut c)
        {
            var hits = new List<Vector2>();
            foreach (var s in skins[i])
            {
                var where = new List<Vector4>();
                s.Now.GetUVs(3, where);
                var t = s.Now.triangles;
                for (int k = 0; k < t.Length; k += 3)
                    for (int e = 0; e < 3; e++)
                    {
                        int a = t[k + e], b = t[k + (e + 1) % 3];
                        if (s.Limb[a] != limb || s.Limb[b] != limb) continue;
                        Vector3 p = (Vector3)where[a] - c.At, q = (Vector3)where[b] - c.At;
                        float da = Vector3.Dot(p, c.Out), db = Vector3.Dot(q, c.Out);
                        if (da * db >= 0f) continue;
                        p += (q - p) * (da / (da - db));
                        if (p.magnitude < 0.16f) hits.Add(new Vector2(Vector3.Dot(p, c.Across), Vector3.Dot(p, c.Up)));
                    }
            }
            Vector2 low = new Vector2(9f, 9f), high = -low;
            foreach (var h in hits) { low = Vector2.Min(low, h); high = Vector2.Max(high, h); }
            var mid = hits.Count > 0 ? (low + high) * 0.5f : Vector2.zero;
            c.At += c.Across * mid.x + c.Up * mid.y;
            var far = new float[Round];
            foreach (var h in hits)
            {
                var d = h - mid;
                float at = Mathf.Repeat(Mathf.Atan2(d.y, d.x) / (2f * Mathf.PI), 1f) * Round, m = d.magnitude;
                for (int k = 0; k < Round; k++) if (Mathf.Abs(Mathf.DeltaAngle(k * 360f / Round, at * 360f / Round)) < 9.2f) far[k] = Mathf.Max(far[k], m);
            }
            for (int k = 0; k < Round; k++) if (far[k] <= 0f) far[k] = limb < 3 ? 0.07f : 0.065f;
            for (int k = 0; k < Round; k++) c.Skin[k] = (far[(k + Round - 1) % Round] + 2f * far[k] + far[(k + 1) % Round]) * 0.25f;
        }

        /// <summary>A mesh in the making.</summary>
        class Shape
        {
            static readonly float[] rings = { 0f, 0.2f, 0.4f, 0.6f, 0.78f, 0.9f, 1f };
            public readonly List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>(), Still = new List<Vector3>();
            public readonly List<Vector4> Tangents = new List<Vector4>(), Rest = new List<Vector4>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<Color> Colors = new List<Color>();
            public readonly List<Material> Materials = new List<Material>();
            public readonly List<List<int>> Faces = new List<List<int>>();

            public List<int> Of(Material m)
            {
                int k = Materials.IndexOf(m);
                if (k >= 0) return Faces[k];
                Materials.Add(m);
                Faces.Add(new List<int>());
                return Faces[Faces.Count - 1];
            }

            /// <summary>The raw end of a limb: rings from the bone out to the skin. side: 1 on the body, -1 on what came off. to: from the model at rest to wherever this goes.</summary>
            public void End(Cut c, int limb, float side, Matrix4x4 to)
            {
                var faces = Of(Rig.Named("Leather", "SaberGore"));
                int first = Points.Count;
                Vector3 normal = to.MultiplyVector(c.Out * side).normalized, tangent = to.MultiplyVector(c.Across).normalized;
                for (int i = 0; i < rings.Length; i++)
                    for (int k = 0; k < Round; k++)
                    {
                        float a = k * 2f * Mathf.PI / Round, far = c.Skin[k] * rings[i], x = Mathf.Cos(a) * far, y = Mathf.Sin(a) * far;
                        Points.Add(to.MultiplyPoint3x4(c.At + c.Across * x + c.Up * y + c.Out * (side * (0.006f * (1f - rings[i] * rings[i]) - 0.0035f))));
                        Normals.Add(normal); Still.Add(c.Out * side);
                        Tangents.Add(new Vector4(tangent.x, tangent.y, tangent.z, 1f));
                        Rest.Add(new Vector4(x, y, rings[i], 10 + limb));
                        Uvs.Add(new Vector2(x, y));
                        Colors.Add(new Color(0.5f, 0.5f, 0.5f, 0.5f));
                        if (i == 0) continue;
                        int p = first + i * Round + k, q = first + i * Round + (k + 1) % Round, r = p - Round, s = q - Round;
                        if (side > 0f) { faces.Add(p); faces.Add(q); faces.Add(r); faces.Add(q); faces.Add(s); faces.Add(r); }
                        else { faces.Add(p); faces.Add(r); faces.Add(q); faces.Add(q); faces.Add(r); faces.Add(s); }
                    }
            }

            public void Into(Mesh mesh, int flags)
            {
                mesh.Clear();
                if (Points.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(Points); mesh.SetNormals(Normals); mesh.SetTangents(Tangents);
                mesh.SetUVs(0, Uvs); mesh.SetUVs(2, Still); mesh.SetUVs(3, Rest);
                mesh.SetColors(Colors);
                mesh.subMeshCount = Faces.Count;
                for (int k = 0; k < Faces.Count; k++) mesh.SetTriangles(Faces[k], k);
                mesh.RecalculateBounds();
            }
        }

        /// <summary>The limb as it is held right now, as something by itself. Its points are seen from `middle`.</summary>
        Shape Copy(int i, int limb, Vector3 middle)
        {
            var c = cuts[i][limb];
            var made = new Shape();
            foreach (var s in skins[i])
            {
                if (!s.On.gameObject.activeInHierarchy || Array.IndexOf(s.Limb, limb) < 0) continue;
                var where = new List<Vector4>();
                var still = new List<Vector3>();
                s.Now.GetUVs(3, where); s.Now.GetUVs(2, still);
                Vector3[] p = s.Was.vertices, n = s.Was.normals;
                Vector4[] t = s.Was.tangents;
                Vector2[] uv = s.Was.uv;
                Color[] colors = s.Was.colors;
                var weights = s.On is SkinnedMeshRenderer ? s.Was.boneWeights : null;
                var bones = new Matrix4x4[s.Bones.Length];
                for (int b = 0; b < bones.Length; b++) bones[b] = Matrix4x4.Translate(-middle) * s.Bones[b].localToWorldMatrix * s.Binds[b];
                var index = new Dictionary<int, int>();
                int Take(int v)
                {
                    if (index.TryGetValue(v, out int at)) return at;
                    Vector3 point = Vector3.zero, normal = point, tangent = point;
                    var flat = t.Length > v ? t[v] : new Vector4(1f, 0f, 0f, 1f);
                    void Add(int b, float weight)
                    {
                        if (weight <= 0f) return;
                        point += bones[b].MultiplyPoint3x4(p[v]) * weight;
                        normal += bones[b].MultiplyVector(n[v]) * weight;
                        tangent += bones[b].MultiplyVector(flat) * weight;
                    }
                    if (weights == null) Add(0, 1f);
                    else { var w = weights[v]; Add(w.boneIndex0, w.weight0); Add(w.boneIndex1, w.weight1); Add(w.boneIndex2, w.weight2); Add(w.boneIndex3, w.weight3); }
                    tangent = tangent.normalized;
                    made.Points.Add(point); made.Normals.Add(normal.normalized); made.Tangents.Add(new Vector4(tangent.x, tangent.y, tangent.z, flat.w));
                    made.Uvs.Add(uv.Length > v ? uv[v] : Vector2.zero); made.Colors.Add(colors.Length > v ? colors[v] : Color.white);
                    made.Rest.Add(where[v]); made.Still.Add(still[v]);
                    return index[v] = made.Points.Count - 1;
                }
                for (int k = 0; k < s.Now.subMeshCount; k++)
                {
                    var from = s.Now.GetTriangles(k);
                    var to = made.Of(s.Wears[Mathf.Min(k, s.Wears.Length - 1)]);
                    for (int f = 0; f < from.Length; f += 3)
                    {
                        int x = from[f], y = from[f + 1], z = from[f + 2];
                        if (s.Limb[x] != limb && s.Limb[y] != limb && s.Limb[z] != limb) continue;
                        if (Before(where[x]) && Before(where[y]) && Before(where[z])) continue;
                        to.Add(Take(x)); to.Add(Take(y)); to.Add(Take(z));
                    }
                }
            }
            bool Before(Vector4 rest) => Vector3.Dot((Vector3)rest - c.At, c.Out) < -0.02f;
            made.End(c, limb, -1f, Matrix4x4.Translate(-middle) * c.On.localToWorldMatrix * c.ToBone);
            return made;
        }

        // ---------------------------------------------------------------- what happens

        static Vector3 Ball(float size) => Random.onUnitSphere * size;
        static float Chance => Random.value;

        void Shed(Vector3 at, Vector3 way, float size) => drops[nextDrop++ % drops.Length] = new Drop { At = at, Way = way, Size = size, Seed = Chance };
        void Fog(Vector3 at, Vector3 way, float size, float life, bool steam) => puffs[nextPuff++ % puffs.Length] = new Puff { At = at, Way = way, Size = size, Life = life, Steam = steam, Seed = Chance };

        /// <summary>A mark on the floor. deep: a pool rather than a splash.</summary>
        void Stain(Vector3 at, float size, float longer, float turn, bool deep, float seed)
        {
            Vector2 way = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)), x = way * (size * longer / Map), y = new Vector2(-way.y, way.x) * (size / Map), mid = new Vector2(at.x, at.z) / Map;
            int n = marks.Count;
            for (int k = 0; k < 4; k++)
            {
                float u = k == 1 || k == 2 ? 1f : -1f, v = k > 1 ? 1f : -1f;
                marks.Add(mid + x * u + y * v);
                markUvs.Add(new Vector4(u, v, seed, deep ? 1f : 0f));
            }
            markFaces.Add(n); markFaces.Add(n + 1); markFaces.Add(n + 2); markFaces.Add(n); markFaces.Add(n + 2); markFaces.Add(n + 3);
        }

        /// <summary>A cut that takes nothing off. from, to: its ends on the model at rest. at, along: its middle and its length in the world, away: from whoever did it, swing: how the blade went, in m/s.</summary>
        public void Gash(int i, Vector3 from, Vector3 to, Vector3 at, Vector3 along, Vector3 away, Vector3 swing, float hard)
        {
            if (wounds[i].Count >= Wounds) wounds[i].RemoveAt(0);
            wounds[i].Add(new Wound { A = from, B = to, Wide = 0.1f, Hot = true });
            swing = Vector3.ClampMagnitude(swing, 9f);
            for (int k = 0; k < 130f * hard * Amount; k++)
                Shed(at + along * (Chance - 0.5f), swing * (0.1f + 0.4f * Chance) + away * (0.5f + 1.9f * Chance) + Ball(0.9f * Chance), 0.0014f + 0.0045f * Chance * Chance);
            for (int k = 0; k < 9f * hard; k++) Fog(at + along * (Chance - 0.5f), away * 0.6f + Ball(0.4f), 0.05f + 0.06f * Chance, 0.4f, false);
            spatter[1 - i] = Mathf.Min(1f, spatter[1 - i] + 0.13f * hard * Amount);
        }

        static int Number(int part)
        {
            int limb = 1;
            while (part >> limb != 0) limb++;
            return limb;
        }

        /// <summary>Where a limb is about to come off, or null if it can't.</summary>
        public Vector3? Where(int i, int part) => cuts[i][Number(part)]?.Now;

        /// <summary>Off it comes: part is one bit of Part. away: from whoever did it, swing: how their blade went, in m/s.</summary>
        public void Sever(int i, int part, Vector3 away, Vector3 swing)
        {
            int limb = Number(part);
            var c = cuts[i][limb];
            duelists[i].Lose(duelists[i].Lost | part, true);
            if (c == null || c.Age >= 0f) return;
            swing = Vector3.ClampMagnitude(swing, 9f);
            Vector3 at = c.Now, facing = c.Facing;
            bool head = limb == 5, leg = limb == 3 || limb == 4;

            // The piece.
            var far = head ? at + facing * 0.2f : c.End.position;
            var middle = (at + far) * 0.5f;
            var shape = Copy(i, limb, middle);
            var mesh = new Mesh { name = "Saber limb", hideFlags = HideFlags.DontSave };
            shape.Into(mesh, 0);
            var body = Show("Limb", mesh, shape.Materials.ToArray());
            body.transform.position = middle;
            var numbers = new MaterialPropertyBlock();
            Tell(numbers, i, limb);
            body.GetComponent<MeshRenderer>().SetPropertyBlock(numbers);
            var go = Vector3.up * (leg ? 1.9f : 2.5f) + away * (arm(limb) ? 0.9f : 0.5f) + swing * (head ? 0.2f : leg ? 0.22f : 0.16f);
            loose.Add(new Loose
            {
                Body = body.transform, Mesh = mesh, A = at, B = far, WasAt = middle, Length = (far - at).magnitude, Thick = head ? 0.1f : leg ? 0.06f : 0.05f, Limb = limb,
                GoA = go, GoB = go + Ball(1.1f) + swing * (head ? 0.18f : 0.22f), Roll = (Chance - 0.5f) * 12f,
            });
            if (c.Stump != null) c.Stump.SetActive(true);
            c.Age = 0f; c.Clean = false; c.Pool = -1;
            static bool arm(int l) => l < 3;

            // What is left soaks everything around it.
            if (wounds[i].Count >= Wounds) wounds[i].RemoveAt(0);
            wounds[i].Add(new Wound { A = c.At - c.Out * 0.03f, B = c.At - c.Out * 0.02f, Wide = head ? 0.2f : 0.15f });
            // Ropes of blood that tear into drops on the way, and a spray of finer ones.
            for (int k = 0; k < 17f * Amount; k++)
            {
                Vector3 way = swing * (0.1f + 0.5f * Chance) + facing * (0.8f + 2.4f * Chance) + Ball(1.2f) + Vector3.up * (0.9f * Chance), from = at + Ball(0.03f), bend = Ball(0.35f);
                float fat = 0.0028f + 0.0042f * Chance;
                for (int n = 0; n < 17; n++) { float t = n / 16f; Shed(from, way * (0.35f + 0.65f * t) + bend * (t * t), fat * (0.55f + 0.9f * Chance)); }
            }
            for (int k = 0; k < 210f * Amount; k++)
                Shed(at + Ball(0.035f), swing * (0.08f + 0.55f * Chance * Chance) + facing * (0.6f + 2.9f * Chance) + Ball(0.2f + 1.9f * Chance) + Vector3.up * Chance, 0.0014f + 0.0026f * Chance);
            for (int k = 0; k < 26; k++) Fog(at + Ball(0.05f), swing * (0.05f + 0.1f * Chance) + facing * 0.4f + Ball(0.5f), 0.05f + 0.09f * Chance, 0.35f + 0.4f * Chance, false);
            spatter[i] = Mathf.Min(1f, spatter[i] + 0.3f * Amount);
            spatter[1 - i] = Mathf.Min(1f, spatter[1 - i] + (head ? 0.5f : 0.28f) * Amount);
        }

        // ---------------------------------------------------------------- 60 times a second

        /// <summary>stopped: the picture is frozen on a blow. Blood goes on through that, but slowly.</summary>
        public void Tick(bool stopped)
        {
            step = stopped ? Frame * 0.3f : Frame;
            float often = stopped ? 0.3f : 1f;
            ticks++;
            for (int i = 0; i < 2; i++)
            {
                for (int k = 0; k < wounds[i].Count; k++) { var w = wounds[i][k]; w.Age += step; wounds[i][k] = w; }
                for (int l = 1; l < Limbs; l++) if (cuts[i][l] != null && cuts[i][l].Age >= 0f) Bleed(cuts[i][l], l, often);
            }
            foreach (var l in loose) Fall(l, often);
            for (int k = 0; k < pools.Count; k++)
            {
                var p = pools[k];
                p.Size += (p.Full - p.Size) * 0.011f * often;
                pools[k] = p;
                if (ticks % 3 == 0 && p.Size < p.Full * 0.985f) Stain(p.At, p.Size / 0.62f, 1f, 0f, true, p.Seed);
            }
            Fly();
        }

        /// <summary>The heart pumps it out, less and less.</summary>
        void Bleed(Cut c, int limb, float often)
        {
            c.Age += step;
            if (c.Clean) return;
            bool head = limb == 5, leg = limb == 3 || limb == 4;
            float t = c.Age, fade = Mathf.Exp(-t * (head ? 0.42f : 0.55f)), go = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 6.283f * 1.7f + 1.2f)), 2.5f) * fade * (head ? 1.5f : leg ? 0.9f : 1.1f);
            Vector3 at = c.Now, facing = c.Facing, across = c.On.TransformDirection(c.ToBone.MultiplyVector(c.Across)).normalized;
            for (int k = 0; k < 26f * go * Amount * often; k++) // three jets, one stronger than the next
            {
                int jet = k % 3;
                float fast = (0.9f + 2.1f * go) * (0.86f + 0.2f * Chance) * (jet == 0 ? 1f : jet == 1 ? 0.72f : 0.5f);
                Shed(at + across * (jet == 0 ? 0.012f : jet == 1 ? -0.008f : -0.012f), facing * fast + Vector3.up * (0.75f * go * (head ? 1.2f : 1f)) + Ball(Chance < 0.7f ? 0.16f : 0.55f), 0.0018f + 0.0042f * Chance);
            }
            if (go > 0.5f && Chance < 0.4f * often) Fog(at, facing * 1.1f + Ball(0.3f), 0.05f, 0.4f, false);
            if (Chance < (0.5f * fade + 0.16f * Mathf.Exp(-t * 0.05f)) * Amount * often) Shed(at + Ball(0.03f), facing * 0.15f + Ball(0.1f), 0.005f + 0.005f * Chance);
            if (Chance < 0.1f * Mathf.Exp(-t * 1.3f) * often) Fog(at + Ball(0.03f), facing * 0.15f + Vector3.up * 0.35f + Ball(0.08f), 0.05f + 0.05f * Chance, 1.2f + Chance, true);
            // Whoever is down on it, or lies there, does so in a pool of it.
            if (c.Pool < 0 && at.y < 0.3f && t > 0.9f && new Vector2(at.x, at.z).magnitude < Floor)
            {
                c.Pool = pools.Count;
                pools.Add(new Pool { At = at, Size = 0.06f, Full = (head ? 0.62f : leg ? 0.3f : 0.34f) * Mathf.Sqrt(Amount), Seed = Chance });
            }
        }

        void Fall(Loose l, float often)
        {
            l.Age += step;
            l.Was = l.Turn; l.WasAt = (l.A + l.B) * 0.5f;
            var way = (l.B - l.A).normalized;
            End(ref l.A, ref l.GoA);
            End(ref l.B, ref l.GoB);
            void End(ref Vector3 p, ref Vector3 v)
            {
                v.y -= 9.8f * step;
                p += v * step;
                float r = new Vector2(p.x, p.z).magnitude;
                const float kerb = 4.45f;
                if (r > kerb)
                {
                    var side = new Vector3(p.x / r, 0f, p.z / r);
                    v -= side * (1.5f * Mathf.Max(0f, Vector3.Dot(v, side)));
                    p.x = side.x * kerb; p.z = side.z * kerb;
                }
                if (p.y >= l.Thick) return;
                if (v.y < -1.1f) for (int k = 0; k < 3f + 5f * Amount; k++) Stain(p + new Vector3(Chance - 0.5f, 0f, Chance - 0.5f) * 0.16f, 0.014f + 0.03f * Chance, 1f + Chance, Chance * 6.3f, false, Chance);
                if (v.y < -1.6f) Sfx.PlayLocal(Sound.Splat, Mathf.Min(0.7f, -v.y * 0.14f), 0.7f);
                p.y = l.Thick;
                v.y = v.y < -0.6f ? v.y * -0.3f : 0f;
                float drag = often < 1f ? 0.94f : 0.82f;
                v.x *= drag; v.z *= drag;
                l.Roll *= 0.85f;
            }
            // They stay as far apart as they were.
            var d = l.B - l.A;
            float off = d.magnitude - l.Length;
            d.Normalize();
            l.A += d * (off * 0.5f); l.B -= d * (off * 0.5f);
            float apart = Vector3.Dot(l.GoB - l.GoA, d) * 0.5f;
            l.GoA += d * apart; l.GoB -= d * apart;
            if (l.A.y <= l.Thick + 0.004f && l.B.y <= l.Thick + 0.004f)
            {
                l.GoA *= 0.9f; l.GoB *= 0.9f;
                if (++l.Calm == 14) pools.Add(new Pool { At = l.A - d * 0.04f, Size = 0.03f, Full = (l.Limb == 5 ? 0.17f : 0.13f) * Mathf.Sqrt(Amount), Seed = Chance });
            }
            l.Turn = (Quaternion.AngleAxis(l.Roll * step * Mathf.Rad2Deg, d) * Quaternion.FromToRotation(way, d) * l.Turn).normalized;
            if (l.Age > 2.2f) return;
            float many = (l.Calm > 0 ? 0.25f : 2.6f) * Amount * Mathf.Exp(-l.Age) * often + Chance - 0.5f;
            for (int k = 0; k < many; k++) Shed(l.A + Ball(0.02f), l.GoA * 0.55f - d * (0.9f * Chance) + Ball(0.35f), 0.0018f + 0.004f * Chance);
        }

        void Fly()
        {
            for (int k = 0; k < drops.Length; k++)
            {
                if (drops[k].Size <= 0f) continue;
                var d = drops[k];
                d.Age += step;
                d.Way.y -= 9.8f * step;
                d.Way *= 1f - 0.5f * step;
                d.At += d.Way * step;
                if (d.Age > 0.06f) foreach (var who in duelists) // boils off a blade
                {
                    if (who.Power < 0.5f) continue;
                    Vector3 blade = who.High - who.Low, to = d.At - who.Low;
                    float t = Vector3.Dot(to, blade) / Mathf.Max(blade.sqrMagnitude, 0.0001f);
                    if (t < 0f || t > 1f || (to - blade * t).sqrMagnitude > 0.0011f) continue;
                    d.Size = 0f;
                    if (Chance < 0.5f) Fog(d.At, Vector3.up * 0.5f + Ball(0.2f), 0.035f + 0.03f * Chance, 0.5f + 0.4f * Chance, Chance > 0.4f);
                    break;
                }
                if (d.Size > 0f && d.At.y < 0.008f)
                {
                    var over = new Vector2(d.Way.x, d.Way.z);
                    bool inside = new Vector2(d.At.x, d.At.z).magnitude < Floor + 0.1f;
                    if (inside) Stain(d.At, d.Size * (4f + 6.5f * Chance), 1f + Mathf.Min(2.2f, over.magnitude * 0.5f), Mathf.Atan2(over.y, over.x), false, Chance);
                    if (inside || d.At.y < -1f) d.Size = 0f;
                }
                if (d.Age > 4f) d.Size = 0f;
                drops[k] = d;
            }
            for (int k = 0; k < puffs.Length; k++)
            {
                if (puffs[k].Life <= 0f) continue;
                var p = puffs[k];
                p.Age += step;
                if (p.Age > p.Life) p.Life = 0f;
                p.Way *= 1f - 2.4f * step;
                if (!p.Steam) p.Way.y -= 1.6f * step;
                p.At += p.Way * step;
                p.Size += (p.Steam ? 0.11f : 0.16f) * step;
                puffs[k] = p;
            }
        }

        // ---------------------------------------------------------------- every picture

        readonly Vector4[] cutAt = new Vector4[Limbs], cutOut = new Vector4[Limbs], woundA = new Vector4[Wounds], woundB = new Vector4[Wounds];

        /// <summary>Hands the shader everything about one of them. limb: for a limb by itself, or 0.</summary>
        void Tell(MaterialPropertyBlock to, int i, int limb)
        {
            for (int l = 1; l < Limbs; l++)
            {
                var c = cuts[i][l];
                if (c == null) continue;
                cutAt[l] = new Vector4(c.At.x, c.At.y, c.At.z, c.Age < 0f ? 0f : Mathf.Exp(-c.Age * 1.6f));
                cutOut[l] = c.Out;
            }
            int n = wounds[i].Count;
            for (int k = 0; k < Wounds; k++)
            {
                var w = k < n ? wounds[i][k] : default;
                woundA[k] = new Vector4(w.A.x, w.A.y, w.A.z, w.Wide * (0.35f + 0.65f * (1f - Mathf.Exp(-w.Age * 0.7f))) * Mathf.Sqrt(Amount));
                woundB[k] = new Vector4(w.B.x, w.B.y, w.B.z, w.Hot ? Mathf.Exp(-w.Age * 2.2f) : -1f);
            }
            to.SetVector("_Blood", new Vector4(duelists[i].Lost, limb, n, spatter[i]));
            to.SetVectorArray("_CutAt", cutAt); to.SetVectorArray("_CutOut", cutOut);
            to.SetVectorArray("_WoundA", woundA); to.SetVectorArray("_WoundB", woundB);
        }

        /// <summary>After the duelists. part: how far on from the last tick but one to the last. eye: where the camera is.</summary>
        public void Draw(float part, Vector3 eye)
        {
            for (int i = 0; i < 2; i++)
            {
                if (skins[i].Count == 0) continue;
                Tell(duelists[i].Paint, i, 0);
                duelists[i].Coat();
            }
            foreach (var l in loose) l.Body.SetPositionAndRotation(Vector3.Lerp(l.WasAt, (l.A + l.B) * 0.5f, part), Quaternion.Slerp(l.Was, l.Turn, part));

            points.Clear(); uvs.Clear(); kinds.Clear(); faces.Clear();
            float back = (1f - part) * step;
            foreach (var p in puffs)
            {
                if (p.Life <= 0f) continue;
                float a = p.Seed * 40f + p.Age * 2f;
                Quad(p.At - p.Way * back, p.Size, p.Size, eye, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), default, new Color(p.Steam ? 1f : 0.5f, 0f, 0f), p.Seed, p.Age / p.Life);
            }
            foreach (var d in drops)
                if (d.Size > 0f) Quad(d.At - d.Way * back, d.Size, d.Size, eye, default, d.Way * 0.021f, Color.clear, d.Seed, 0f);
            air.Clear();
            air.SetVertices(points); air.SetUVs(0, uvs); air.SetColors(kinds);
            air.SetTriangles(faces, 0, false);
            air.bounds = new Bounds(Vector3.zero, Vector3.one * 60f);
            Press();
        }

        /// <summary>A square that faces the eye, drawn out along `trail`, or turned by `turn` if there is none.</summary>
        void Quad(Vector3 at, float wide, float high, Vector3 eye, Vector2 turn, Vector3 trail, Color kind, float seed, float age)
        {
            var to = (eye - at).normalized;
            Vector3 up;
            var along = Vector3.ProjectOnPlane(trail, to);
            float length = along.magnitude;
            if (length > 1e-5f) { up = along / length; high += Mathf.Min(length, 0.11f); }
            else
            {
                Vector3 x = Vector3.Cross(Vector3.up, to).normalized, y = Vector3.Cross(to, x);
                up = turn == default ? y : x * turn.x + y * turn.y;
            }
            Vector3 right = Vector3.Cross(up, to) * wide;
            up *= high;
            int n = points.Count;
            points.Add(at - right - up); points.Add(at + right - up); points.Add(at + right + up); points.Add(at - right + up);
            uvs.Add(new Vector4(-1f, -1f, seed, age)); uvs.Add(new Vector4(1f, -1f, seed, age)); uvs.Add(new Vector4(1f, 1f, seed, age)); uvs.Add(new Vector4(-1f, 1f, seed, age));
            for (int k = 0; k < 4; k++) kinds.Add(kind);
            faces.Add(n); faces.Add(n + 1); faces.Add(n + 2); faces.Add(n); faces.Add(n + 2); faces.Add(n + 3);
        }

        /// <summary>What fell since the last picture goes onto the floor.</summary>
        void Press()
        {
            if (!floor.IsCreated()) { floor.Create(); wipe = true; }
            if (!wipe && marks.Count == 0) return;
            press.Clear();
            press.SetRenderTarget(floor);
            if (wipe) press.ClearRenderTarget(false, true, Color.clear);
            wipe = false;
            if (marks.Count > 0)
            {
                stains.Clear();
                stains.SetVertices(marks); stains.SetUVs(0, markUvs);
                stains.SetTriangles(markFaces, 0, false);
                stains.bounds = new Bounds(Vector3.zero, Vector3.one * 60f);
                press.DrawMesh(stains, Matrix4x4.identity, pressing, 0, 0);
                marks.Clear(); markUvs.Clear(); markFaces.Clear();
            }
            var was = RenderTexture.active;
            Graphics.ExecuteCommandBuffer(press);
            RenderTexture.active = was;
        }
    }
}
