using System.Collections.Generic;
using Gap.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gap
{
    /// <summary>Brings in what was made in Blender (see Art/Stopgap). One material does for all of it: the models say what they are made of.</summary>
    public static class GapLook
    {
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Dictionary<string, MeshFilter>> files = new Dictionary<string, Dictionary<string, MeshFilter>>();
        static readonly int tint = Shader.PropertyToID("_Tint"), team = Shader.PropertyToID("_Team");
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        public static Material Get(string shader)
        {
            if (materials.TryGetValue(shader, out var m) && m != null) return m;
            var s = Resources.Load<Shader>("Stopgap/" + shader);
            if (s == null) { Debug.LogError("Missing shader: Resources/Stopgap/" + shader); s = Make.LitBase.shader; }
            return materials[shader] = new Material(s) { name = shader, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        /// <summary>Lets go of the models once the round's scene goes.</summary>
        public static void Drop() => files.Clear();

        static MeshFilter Find(string file, string part)
        {
            if (!files.TryGetValue(file, out var parts))
            {
                files[file] = parts = new Dictionary<string, MeshFilter>();
                var source = Resources.Load<GameObject>("Stopgap/" + file);
                if (source == null) Debug.LogError("Missing model: Resources/Stopgap/" + file);
                else foreach (var f in source.GetComponentsInChildren<MeshFilter>(true)) parts[f.name] = f;
            }
            if (parts.TryGetValue(part, out var found)) return found;
            Debug.LogError(file + " has no " + part);
            return null;
        }

        /// <summary>A part of a model under a joint, which is the spot it turns round.</summary>
        public static MeshRenderer Copy(string file, string part, Transform joint)
        {
            var go = new GameObject(part);
            go.transform.SetParent(joint, false);
            go.AddComponent<MeshFilter>();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Get("GapSolid");
            Quiet(r);
            Dress(r, file, part);
            return r;
        }

        /// <summary>Makes something that is drawn already look like another part.</summary>
        public static void Dress(MeshRenderer r, string file, string part)
        {
            var f = Find(file, part);
            r.name = part;
            r.GetComponent<MeshFilter>().sharedMesh = f != null ? f.sharedMesh : null;
            if (f == null) return;
            // The file's own turn: Blender's z is up.
            r.transform.localRotation = f.transform.rotation;
            r.transform.localScale = f.transform.lossyScale;
        }

        /// <summary>A joint where the file has the part's own, with the part under it.</summary>
        public static Transform Joint(string file, string part, Transform parent)
        {
            var f = Find(file, part);
            var joint = new GameObject(part).transform;
            joint.SetParent(parent, false);
            if (f != null) joint.localPosition = f.transform.position;
            Copy(file, part, joint);
            return joint;
        }

        /// <summary>color: whatever is in the shirt. lit: how much it is pointed out. wear: how cracked it is.</summary>
        public static void Paint(Renderer r, Color shade, float lit, Color color, float wear)
        {
            block.Clear();
            block.SetVector(tint, new Vector4(shade.r, shade.g, shade.b, lit));
            block.SetVector(team, new Vector4(color.r, color.g, color.b, wear));
            r.SetPropertyBlock(block);
        }

        public static void Quiet(Renderer r)
        {
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        /// <summary>A mesh made by code.</summary>
        public static MeshRenderer Surface(string name, Transform parent, Mesh mesh, string shader)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Get(shader);
            Quiet(r);
            return r;
        }
        /// <summary>One that is drawn wherever the camera looks, and is no more than light.</summary>
        public static MeshRenderer Light(string name, Transform parent, Mesh mesh, string shader)
        {
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
            var r = Surface(name, parent, mesh, shader);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }
    }

    /// <summary>All the junk, the tape on it and the parachutes over it.</summary>
    public sealed class GapThings
    {
        sealed class Slot
        {
            public Transform Root, Chute;
            public MeshRenderer Shown;
            public byte Kind = GapState.None;
            /// <summary>How far its parachute has folded up: 1 is gone.</summary>
            public float Folded = 1f;
            public float Wear = -1f;
        }

        readonly Transform root;
        readonly Slot[] slots = new Slot[Rules.MostThings];
        readonly Transform[] strips = new Transform[GapState.MostStrips];
        readonly MeshRenderer[] tapes = new MeshRenderer[GapState.MostStrips];

        public GapThings(Transform root) => this.root = root;

        /// <summary>No two are quite the same colour.</summary>
        static Color Shade(int slot) { float k = 0.90f + 0.16f * ((slot * 7919 & 255) / 255f); return new Color(k, k * 0.99f, k * 0.97f); }
        static void Paint(Slot one, int slot, float lit) => GapLook.Paint(one.Shown, Shade(slot), lit, Color.white, Mathf.Max(0f, one.Wear));

        public void Update(GapState s, float dt)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var one = slots[i];
                bool there = s.Is(i);
                if (one == null)
                {
                    if (!there) continue;
                    one = slots[i] = new Slot { Root = new GameObject("Thing " + i).transform };
                    one.Root.SetParent(root, false);
                }
                if (one.Kind != s.Kinds[i])
                {
                    one.Kind = s.Kinds[i];
                    one.Wear = -1f;
                    if (there && one.Shown == null) one.Shown = GapLook.Copy("Junk", ((Kind)one.Kind).ToString(), one.Root);
                    else if (there) GapLook.Dress(one.Shown, "Junk", ((Kind)one.Kind).ToString());
                    if (one.Shown != null) one.Shown.enabled = there;
                    if (there && s.Chute[i]) one.Folded = 0f;
                }
                if (there)
                {
                    one.Root.SetPositionAndRotation(s.At[i], s.Turn[i]);
                    if (Mathf.Abs(one.Wear - s.Wear[i]) > 0.004f || one.Wear < 0f) { one.Wear = s.Wear[i]; Paint(one, i, 0f); }
                }
                Hang(one, there && s.Chute[i], there ? s.At[i] : one.Root.position, s.Time + i, dt);
            }
            for (int i = 0; i < strips.Length; i++)
            {
                bool there = i < s.StripCount && s.Is(s.Strips[i].On);
                if (strips[i] == null)
                {
                    if (!there) continue;
                    strips[i] = new GameObject("Tape " + i).transform;
                    strips[i].SetParent(root, false);
                    tapes[i] = GapLook.Copy("Scenery", "Tape", strips[i]);
                }
                if (tapes[i].enabled != there) tapes[i].enabled = there;
                if (!there) continue;
                var t = s.Strips[i];
                Quaternion turn = s.Turn[t.On];
                Vector3 up = turn * t.Out, along = Vector3.Cross(up, turn * Vector3.right);
                strips[i].SetPositionAndRotation(s.At[t.On] + turn * t.Own, GapPose.Aim(along, up));
                // It goes red and pulls thin before it rips.
                strips[i].localScale = new Vector3(1f + 0.25f * t.Strain, 1f, 1f - 0.4f * t.Strain);
                GapLook.Paint(tapes[i], Color.Lerp(Color.white, new Color(1f, 0.35f, 0.25f), t.Strain * 1.2f - 0.2f), 0f, Color.white, 0f);
            }
        }

        /// <summary>Open above it on the way down; then it sinks into itself and blows off.</summary>
        void Hang(Slot one, bool open, Vector3 at, float time, float dt)
        {
            if (!open && one.Folded >= 1f) return;
            if (one.Chute == null)
            {
                one.Chute = new GameObject("Parachute").transform;
                one.Chute.SetParent(root, false);
                GapLook.Copy("Scenery", "Chute", one.Chute);
            }
            one.Folded = open ? 0f : Mathf.MoveTowards(one.Folded, 1f, dt / 1.5f);
            float f = one.Folded, shut = Mathf.SmoothStep(0f, 1f, f);
            if (one.Chute.gameObject.activeSelf != f < 1f) one.Chute.gameObject.SetActive(f < 1f);
            if (open) one.Chute.localPosition = at;
            else one.Chute.localPosition += new Vector3(1.6f * f, -0.6f * f, 0.5f * f) * dt;
            one.Chute.localRotation = Geo.Turn(Vector3.forward, 5f * Mathf.Sin(time * 1.4f) - 50f * shut) * Geo.Turn(Vector3.right, 4f * Mathf.Sin(time * 1.1f + 1f));
            one.Chute.localScale = new Vector3(1f - 0.55f * shut, 1f - 0.8f * shut, 1f - 0.55f * shut);
        }

        int lit = -1;
        /// <summary>Just before a camera draws: whoever looks through it sees what they could take hold of light up.</summary>
        public void Seen(GapState s, int viewer, bool inside)
        {
            int near = inside && s.Is(s.Men[viewer].Near) ? s.Men[viewer].Near : -1;
            if (lit >= 0 && lit != near && slots[lit]?.Shown != null) Paint(slots[lit], lit, 0f);
            lit = near;
            if (near >= 0 && slots[near]?.Shown != null) Paint(slots[near], near, 0.22f + 0.10f * Mathf.Sin(s.Time * 5f));
        }
    }
}
