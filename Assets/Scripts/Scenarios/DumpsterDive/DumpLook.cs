using System.Collections.Generic;
using Dump.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dump
{
    /// <summary>Brings in what was made in Blender (see Art/DumpsterDive). One material does for all of it: the models say what they are made of.</summary>
    public static class DumpLook
    {
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly int tint = Shader.PropertyToID("_Tint"), team = Shader.PropertyToID("_Team");
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static Pit pit;
        static Piles piles;

        public static Pit Pit => pit ?? (pit = new Pit(Numbers("Ground")));
        public static Piles Piles => piles ?? (piles = new Piles(Numbers("Piles")));

        static byte[] Numbers(string name)
        {
            var file = Resources.Load<TextAsset>("DumpsterDive/" + name);
            if (file == null) Debug.LogError("Missing file: Resources/DumpsterDive/" + name + ".bytes");
            return file.bytes;
        }

        public static Material Get(string shader)
        {
            if (materials.TryGetValue(shader, out var m) && m != null) return m;
            var s = Resources.Load<Shader>("DumpsterDive/" + shader);
            if (s == null) { Debug.LogError("Missing shader: Resources/DumpsterDive/" + shader); s = Make.LitBase.shader; }
            m = new Material(s) { name = shader, hideFlags = HideFlags.DontUnloadUnusedAsset };
            if (shader == "DumpSolid")
            {
                m.enableInstancing = SystemInfo.supportsInstancing;
                m.SetTexture("_Print", Resources.Load<Texture2D>("DumpsterDive/Print"));
                m.SetVector(tint, new Vector4(1f, 1f, 1f, 0f));
                m.SetVector(team, Vector4.one);
            }
            return materials[shader] = m;
        }
        public static Material Solid => Get("DumpSolid");

        /// <summary>A new copy of a model, and its parts by name.</summary>
        public static Dictionary<string, MeshRenderer> Add(string name, Transform parent)
        {
            var parts = new Dictionary<string, MeshRenderer>();
            var source = Resources.Load<GameObject>("DumpsterDive/" + name);
            if (source == null) { Debug.LogError("Missing model: Resources/DumpsterDive/" + name); return parts; }
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            foreach (var r in Object.Instantiate(source, holder, false).GetComponentsInChildren<MeshRenderer>(true))
            {
                r.sharedMaterial = Solid;
                Quiet(r);
                parts[r.name] = r;
            }
            return parts;
        }

        /// <summary>Puts a part under a joint of its own, at the spot it turns round.</summary>
        public static Transform Joint(MeshRenderer part, Transform parent)
        {
            var joint = new GameObject(part.name).transform;
            joint.SetParent(parent, false);
            joint.position = part.transform.position;
            part.transform.SetParent(joint, true);
            return joint;
        }

        /// <summary>The player's colour, and how brightly lamps glow.</summary>
        public static void Paint(Renderer r, Color color, float glow = 1f)
        {
            block.Clear();
            block.SetVector(team, new Vector4(color.r, color.g, color.b, glow));
            r.SetPropertyBlock(block);
        }

        public static void Quiet(Renderer r)
        {
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        /// <summary>A mesh made by code, drawn wherever the camera looks.</summary>
        public static MeshRenderer Surface(string name, Transform parent, Mesh mesh, string shader)
        {
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Get(shader);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            Quiet(r);
            return r;
        }
    }

    /// <summary>
    /// Draws the loose rubbish, over a thousand pieces of it: all that are the same model in one go. Every viewer only gets what is
    /// in front of them, and only what is near casts a shadow.
    /// </summary>
    public sealed class DumpJunk
    {
        const int Most = 250;
        const float Close = 6f, Shadows = 15f, Ahead = 0.40f;

        sealed class Shape
        {
            public Mesh Mesh;
            public Matrix4x4 Rest; // the model's own node, as the file has it
            public readonly Batch Near = new Batch(), Far = new Batch();
        }
        sealed class Batch { public readonly Matrix4x4[] At = new Matrix4x4[Most]; public readonly Vector4[] Tint = new Vector4[Most]; public int Count; }

        readonly Shape[][] shapes = new Shape[Junk.Kinds][];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static readonly int tint = Shader.PropertyToID("_Tint");
        Matrix4x4[] where = new Matrix4x4[0];
        Vector3[] at;
        Quaternion[] turn;
        Shape[] shape;
        Vector4[] tints;
        Kind[] kinds;

        public DumpJunk()
        {
            var meshes = new Dictionary<string, MeshFilter>();
            var source = Resources.Load<GameObject>("DumpsterDive/Junk");
            if (source == null) { Debug.LogError("Missing model: Resources/DumpsterDive/Junk"); return; }
            foreach (var f in source.GetComponentsInChildren<MeshFilter>(true)) meshes[f.name] = f;
            for (int k = 0; k < shapes.Length; k++)
            {
                var all = new List<Shape>();
                for (int n = 1; meshes.TryGetValue((Kind)k + (n == 1 ? "" : n.ToString()), out var f); n++)
                    all.Add(new Shape { Mesh = f.sharedMesh, Rest = f.transform.localToWorldMatrix });
                if (all.Count == 0) Debug.LogError("Missing rubbish: " + (Kind)k);
                shapes[k] = all.ToArray();
            }
        }

        /// <summary>Something between 0 and 1 that stays the same for one piece of rubbish.</summary>
        public static float Chance(int i, int salt) { uint h = (uint)(i * 73856093 ^ salt * 19349663); h = (h ^ h >> 13) * 1274126177u; return (h >> 8) / 16777216f; }

        /// <summary>No two are quite the same colour: some are paler, some browner.</summary>
        public static Vector4 Tint(int i, Kind kind)
        {
            if (kind == Kind.Banana) return new Vector4(1f, 1f, 1f, 0f);
            float bright = 0.80f + 0.32f * Chance(i, 1), brown = 0.22f * Chance(i, 2);
            // Bags and buckets come in more than one colour.
            if ((kind == Kind.Bucket || kind == Kind.Boot || kind == Kind.Cushion || kind == Kind.Bottle || kind == Kind.Tv) && Chance(i, 3) > 0.45f)
                return Chance(i, 4) > 0.5f ? new Vector4(0.72f, 0.95f, 1.05f, 0f) * bright : new Vector4(1.12f, 0.80f, 0.62f, 0f) * bright;
            return new Vector4(bright, bright * (1f - 0.4f * brown), bright * (1f - brown), 0f);
        }

        /// <summary>Works out where everything is. hand: who holds a thing is drawn with it (see Draw).</summary>
        public void Update(DumpState s)
        {
            int n = s.At.Length;
            if (where.Length != n) { where = new Matrix4x4[n]; at = new Vector3[n]; turn = new Quaternion[n]; shape = new Shape[n]; tints = new Vector4[n]; kinds = new Kind[n]; for (int i = 0; i < n; i++) at[i] = new Vector3(0f, -99f, 0f); }
            for (int i = 0; i < n; i++)
            {
                if (shape[i] == null || kinds[i] != s.Kinds[i])
                {
                    kinds[i] = s.Kinds[i];
                    var some = shapes[(int)kinds[i]];
                    shape[i] = some.Length == 0 ? null : some[Mathf.Min(some.Length - 1, (int)(Chance(i, 0) * some.Length))];
                    tints[i] = Tint(i, kinds[i]);
                    at[i].y = -99f;
                }
                if (at[i] == s.At[i] && !s.Awake[i] || shape[i] == null) continue;
                at[i] = s.At[i]; turn[i] = s.Turn[i];
                where[i] = Matrix4x4.TRS(at[i], turn[i], Vector3.one) * shape[i].Rest;
            }
        }

        /// <summary>For one camera. Whoever holds something sees it in their hand: `eye` is theirs.</summary>
        public void Draw(DumpState s, int viewer, Camera cam, DumpEye eye, bool inside)
        {
            if (shape == null) return;
            foreach (var some in shapes) foreach (var one in some) one.Near.Count = one.Far.Count = 0;
            Vector3 from = cam.transform.position, ahead = cam.transform.forward;
            for (int i = 0; i < where.Length; i++)
            {
                if (s.Gone[i] || shape[i] == null) continue;
                var to = at[i] - from;
                float far = to.magnitude;
                if (far > Close && Vector3.Dot(to, ahead) < far * Ahead) continue;
                var m = where[i];
                var c = tints[i];
                int hand = s.Hand[i];
                if (hand >= 0) m = Held(s, i, hand, hand == viewer && inside ? eye : null) * shape[i].Rest;
                if (viewer >= 0 && s.Near[viewer] == i && inside) c.w = 0.55f;
                var batch = far < Shadows ? shape[i].Near : shape[i].Far;
                if (batch.Count >= Most) continue;
                batch.At[batch.Count] = m; batch.Tint[batch.Count++] = c;
            }
            foreach (var some in shapes) foreach (var one in some) { Send(one, one.Near, cam, true); Send(one, one.Far, cam, false); }
        }

        /// <summary>Where something in hand is: on its way there just after it was grabbed.</summary>
        static Matrix4x4 Held(DumpState s, int i, int who, DumpEye eye)
        {
            var d = s.Divers[who];
            Hold(d, Junk.Of(s.Kinds[i]), eye, s.At[i], s.Turn[i], out var p, out var q);
            return Matrix4x4.TRS(p, q, Vector3.one);
        }

        public static void Hold(Diver d, Junk j, DumpEye eye, Vector3 was, Quaternion turned, out Vector3 p, out Quaternion q)
        {
            p = d.HoldSpot(j); q = d.HoldTurn(j);
            if (eye != null)
            {
                // It bobs along with the view.
                var home = eye.Turn * Geo.Back(Geo.Facing(d.Yaw, d.Pitch));
                p = eye.At + home * (p - d.Eye) + eye.Turn * DumpPose.Lower(j); q = home * q;
            }
            float k = Mathf.SmoothStep(0f, 1f, d.SinceReach / 0.25f);
            p = Vector3.Lerp(was, p, k); q = Geo.Mix(turned, q, k);
        }

        void Send(Shape one, Batch b, Camera cam, bool shadows)
        {
            if (b.Count == 0) return;
            var cast = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (SystemInfo.supportsInstancing)
            {
                block.Clear();
                block.SetVectorArray(tint, b.Tint);
                Graphics.DrawMeshInstanced(one.Mesh, 0, DumpLook.Solid, b.At, b.Count, block, cast, true, 0, cam);
                return;
            }
            for (int i = 0; i < b.Count; i++)
            {
                block.Clear();
                block.SetVector(tint, b.Tint[i]);
                Graphics.DrawMesh(one.Mesh, b.At[i], DumpLook.Solid, 0, cam, 0, block, cast, true);
            }
        }
    }
}
