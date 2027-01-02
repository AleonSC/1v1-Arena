using System.Collections.Generic;
using Manor.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using Kind = Manor.ManorLook.Kind;

namespace Manor
{
    /// <summary>How somebody stands: what they do, and how far they are with it.</summary>
    public struct Stance
    {
        /// <summary>Steps so far, how fast they go, and seconds for whatever never stands still.</summary>
        public float Step, Speed, Time;
        /// <summary>The guest: how far the pistol is up, how much it kicks, how long they have been dead, how badly they are.</summary>
        public float Aim, Kick, Since, Low;
        public bool Held;
        public Act Act;
        /// <summary>A monster, and how far it is with its blow, 0 to 1.</summary>
        public Mood Mood;
        public float Windup;
        public bool Hurt;
    }

    /// <summary>One of those who move, or one of the things they find. The model and how it moves are the mock-up's (Art/GuestOfHorror/source/cast.js).</summary>
    public sealed class ManorRig
    {
        static readonly int tint = Shader.PropertyToID("_Tint"), add = Shader.PropertyToID("_Add"), skin = Shader.PropertyToID("_Skin"), flat = Shader.PropertyToID("_Flat");

        public readonly Kind Kind;
        public readonly Transform Root;
        readonly ManorLook.Joint[] model;
        readonly Transform[] joints;
        readonly Dictionary<string, int> names = new Dictionary<string, int>();
        readonly List<Renderer> parts = new List<Renderer>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        public ManorRig(Transform parent, Kind kind, Material paint)
        {
            Kind = kind;
            model = ManorLook.Model(kind);
            joints = new Transform[model.Length];
            for (int i = 0; i < model.Length; i++)
            {
                var go = new GameObject(ManorLook.Kinds[(int)kind] + " " + model[i].Name);
                joints[i] = go.transform;
                names[model[i].Name] = i;
                go.transform.SetParent(model[i].On < 0 ? parent : joints[model[i].On], false);
                if (model[i].Empty) continue;
                go.AddComponent<MeshFilter>().sharedMesh = model[i].Mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = paint; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                parts.Add(r);
            }
            Root = joints[0];
            Rest();
        }

        void Rest() { for (int i = 1; i < joints.Length; i++) { joints[i].localPosition = model[i].At; joints[i].localRotation = model[i].Turn; } }

        public void Show(bool on) { if (Root.gameObject.activeSelf != on) Root.gameObject.SetActive(on); }
        public void Put(Vector3 at, Quaternion turn, Vector3 size) { Root.localPosition = at; Root.localRotation = turn; Root.localScale = size; }
        public void Put(Vector2 at, float a, float y = 0f) => Put(ManorLook.Place(at, y), ManorLook.Turn(a), Vector3.one);

        /// <param name="there">Less than 1: only some of its pixels.</param>
        /// <param name="own">Light of its own.</param>
        /// <param name="instead">Another texture, on something flat.</param>
        public void Tint(float r, float g, float b, float there = 1f, Vector4 own = default, Texture instead = null)
        {
            block.Clear();
            block.SetVector(tint, new Vector4(r, g, b, there)); block.SetVector(add, own); block.SetFloat(flat, instead != null ? 1f : 0f);
            if (instead != null) block.SetTexture(skin, instead);
            foreach (var p in parts) p.SetPropertyBlock(block);
        }

        /// <summary>Turns a joint, as the mock-up does.</summary>
        public void Set(string name, float x, float y = 0f, float z = 0f) { if (names.TryGetValue(name, out int i)) joints[i].localRotation = ManorLook.Turn(x, y, z); }
        void Also(string name, float x) { if (names.TryGetValue(name, out int i)) joints[i].localRotation *= ManorLook.Turn(x, 0f, 0f); }
        public void Lower(string name, float by) { if (names.TryGetValue(name, out int i)) joints[i].localPosition = model[i].At - new Vector3(0f, by, 0f); }
        public void Has(string name, bool on) { if (names.TryGetValue(name, out int i) && joints[i].gameObject.activeSelf != on) joints[i].gameObject.SetActive(on); }

        static float S(float v) => Mathf.Sin(v);

        public void Pose(in Stance p)
        {
            Rest();
            if (Kind == Kind.Guest) Guest(p); else if (Kind == Kind.Butler || Kind == Kind.Cook) Servant(p, Kind == Kind.Cook); else if (Kind == Kind.Hound) Hound(p);
        }

        /// <summary>How high the hips are, and how the whole body leans.</summary>
        void Body(float up, float x = 0f, float z = 0f) { int b = names["b"]; joints[b].localPosition = model[b].At + new Vector3(0f, up, 0f); joints[b].localRotation = ManorLook.Turn(x, 0f, z); }

        void Guest(in Stance p)
        {
            float w = p.Step * Mathf.PI, m = Mathf.Min(1f, Mathf.Abs(p.Speed) / 1.3f), run = p.Speed > 2.4f ? 1f : 0f, t = p.Time, a = (run > 0f ? 0.85f : 0.5f) * m, s = S(w), up = Mathf.Abs(s) * 0.035f * m - 0.01f, lean = 0f, side = 0f, high = Base;
            float lift = run > 0f ? 1.7f : 0.9f;
            Set("thL", -s * a); Set("thR", s * a); Set("shL", Mathf.Max(0f, S(w - 1.9f)) * lift * m + 0.03f); Set("shR", Mathf.Max(0f, S(w + 1.25f)) * lift * m + 0.03f);
            Set("tr", run * 0.22f + 0.03f + S(t * 2f) * 0.008f + p.Low * 0.3f, s * 0.1f * m); Set("hd", -run * 0.12f + p.Low * 0.15f);
            Set("uaL", s * a * 0.8f - run * 0.2f, 0f, 0.1f); Set("uaR", -s * a * 0.8f - run * 0.2f, 0f, -0.1f); Set("laL", -0.15f - run * 1.1f); Set("laR", -0.15f - run * 1.1f);
            if (p.Low > 0.1f) { Set("uaL", -0.5f, 0f, -0.45f); Set("laL", -1.5f); }
            if (p.Aim > 0f)
            {
                float q = p.Aim, u = (1.5f + p.Kick * 0.35f) * q;
                Set("uaR", -u, 0f, 0.12f * q); Set("laR", -0.05f); Set("uaL", -u * 0.95f, 0f, -0.42f * q); Set("laL", -0.35f * q); Set("thL", -0.25f * q); Set("thR", 0.2f * q);
            }
            switch (p.Act)
            {
                case Act.Search: case Act.Disarm:
                    up -= 0.42f;
                    Set("thL", -1.5f); Set("shL", 1.55f); Set("thR", -0.35f); Set("shR", 1.9f); Set("tr", 0.6f); Set("uaR", -1f + S(t * 11f) * 0.2f); Set("laR", -0.5f); Set("uaL", -0.8f + S(t * 9f) * 0.2f); Set("laL", -0.6f); Set("hd", 0.15f);
                    break;
                case Act.Drink: Set("uaR", -1.5f, 0f, 0.5f); Set("laR", -1.8f); Set("hd", -0.4f); break;
                case Act.Hurt: lean = -0.18f; Set("tr", -0.3f); Set("hd", -0.3f); Set("uaL", -0.9f, 0f, 0.6f); Set("uaR", -0.9f, 0f, -0.6f); Set("laL", -0.9f); Set("laR", -0.9f); break;
                case Act.Unlock: Set("uaR", -1.2f + S(t * 8f) * 0.1f); Set("laR", -0.4f + S(t * 9f) * 0.2f); break;
            }
            if (p.Held) { side = S(t * 20f) * 0.04f; Set("tr", 0.7f); Set("uaL", -0.9f); Set("uaR", -0.9f); Set("laL", -0.3f); Set("laR", -0.3f); }
            if (p.Act == Act.Dead)
            {
                float q = Mathf.Min(1f, p.Since / 0.9f), e = q * q;
                up = -(high - 0.16f) * e; lean = 1.5f * e;
                Set("thL", -0.3f * e); Set("thR", 0.1f); Set("shL", 0.4f * e); Set("uaL", -2.4f * e, 0f, 0.5f); Set("uaR", -2f * e, 0f, -0.7f); Set("laL", -0.4f); Set("laR", -0.5f); Set("hd", -0.2f, 0.6f * e); Set("tr", 0f);
            }
            Body(up, lean, side);
        }

        float Base => model[names["b"]].At.y;

        void Servant(in Stance p, bool c)
        {
            float w = p.Step * Mathf.PI, m = Mathf.Min(1f, Mathf.Abs(p.Speed) / 1.3f), t = p.Time, s = S(w), a = (c ? 0.42f : 0.34f) * m, up = -0.02f + Mathf.Abs(s) * 0.03f * m, lean = 0f;
            Set("thL", -s * a - 0.06f); Set("thR", s * a - 0.1f); Set("shL", Mathf.Max(0f, S(w - 1.9f)) * 0.7f * m + 0.1f); Set("shR", Mathf.Max(0f, S(w + 1.25f)) * 0.5f * m + 0.16f);
            Set("tr", c ? 0.12f : 0.26f, s * 0.08f, s * 0.07f * m); Set("hd", c ? 0f : -0.1f, 0f, c ? s * 0.06f : 0.28f + S(t * 1.3f) * 0.08f);
            Set("uaL", c ? s * 0.3f : -1.15f + S(t * 1.7f) * 0.1f, 0f, c ? 0.28f : 0.1f); Set("uaR", c ? -0.5f - s * 0.1f : -0.95f + S(t * 1.4f + 1f) * 0.1f, 0f, c ? -0.28f : -0.1f); Set("laL", c ? -0.5f : -0.35f); Set("laR", c ? -0.8f : -0.45f);
            if (p.Mood == Mood.Wait || p.Mood == Mood.Rest && !p.Hurt) { Set("uaL", 0.05f, 0f, c ? 0.25f : 0.06f); Set("uaR", c ? -0.3f : 0.05f, 0f, c ? -0.25f : -0.06f); Set("laL", -0.15f); Set("laR", c ? -0.6f : -0.15f); Set("tr", c ? 0.1f : 0.3f); Set("hd", 0.2f, 0f, c ? 0.1f : 0.45f); }
            if (p.Mood == Mood.Windup)
            {
                float q = p.Windup, late = Mathf.Max(0f, q - 0.75f);
                if (c) { Set("uaR", -2.9f + late * 8f, 0f, -0.1f); Set("laR", -0.5f); Set("tr", -0.15f + late * 2f, -0.2f); }
                else { Set("uaL", -1.6f - q * 0.3f, 0f, -0.15f); Set("uaR", -1.6f - q * 0.3f, 0f, 0.15f); Set("laL", -0.1f); Set("laR", -0.1f); Set("tr", 0.15f + q * 0.4f); Set("hd", -0.35f, 0f, 0.1f); }
            }
            if (p.Hurt) { Also("tr", -0.5f); Also("hd", -0.4f); }
            if (p.Mood == Mood.Dead)
            {
                float q = Mathf.Min(1f, p.Since / 0.7f), e = q * q;
                up = -(Base - (c ? 0.3f : 0.15f)) * e; lean = -1.5f * e;
                Set("thL", -0.2f * e); Set("thR", -0.5f * e); Set("shR", 0.8f * e); Set("uaL", -0.4f, 0f, 1.2f * e); Set("uaR", -0.4f, 0f, -e); Set("hd", 0f, 0.5f * e);
            }
            Body(up, lean);
        }

        static readonly string[] legs = { "FL", "FR", "BL", "BR" };
        static readonly float[] beat = { 0f, 0.5f, Mathf.PI, Mathf.PI + 0.5f };

        void Hound(in Stance p)
        {
            float w = p.Step * Mathf.PI, m = Mathf.Min(1f, Mathf.Abs(p.Speed) / 2f), t = p.Time, q = w * 0.9f, a = 0.75f * m, lean = S(q) * 0.12f * m, up = Mathf.Abs(S(q / 2f)) * 0.07f * m - 0.03f, side = 0f, head = 0.15f * m + S(t * 3f) * 0.05f;
            for (int i = 0; i < 4; i++)
            {
                bool f = i < 2;
                Set("u" + legs[i], -S(q + beat[i]) * a + (f ? -0.05f : 0.2f)); Set("l" + legs[i], (f ? 0.08f : -0.25f) + Mathf.Max(0f, S(q + beat[i] - 1.7f)) * (f ? 1.1f : 0.5f) * m);
            }
            Set("tail", -0.6f + S(t * 4f) * 0.1f);
            float look = S(t * 1.1f) * 0.2f * (1f - m);
            if (p.Mood == Mood.Windup)
            {
                bool low = p.Windup < 0.55f;
                lean = low ? 0.25f : -0.35f; up += low ? -0.16f : 0.25f; head = low ? 0.1f : -0.1f;
                for (int i = 0; i < 4; i++) Set("u" + legs[i], low ? -0.5f : i < 2 ? -1.3f : 0.9f);
            }
            if (p.Hurt) side = 0.35f;
            if (p.Mood == Mood.Dead) { float e = Mathf.Min(1f, p.Since / 0.4f); side = 1.5f * e; up = -(Base - 0.13f) * e; }
            Set("hd", head, look);
            Body(up, lean, side);
        }
    }
}
