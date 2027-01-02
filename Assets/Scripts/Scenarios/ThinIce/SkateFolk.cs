using System.Collections.Generic;
using UnityEngine;

namespace Skate
{
    /// <summary>
    /// Everybody on the banks: ten people from Blender, drawn hundreds of times. Only those near a viewer are drawn at all. The
    /// shader makes them stamp and wave.
    /// </summary>
    public sealed class SkateFolk
    {
        const int Kinds = 10, Most = 200;
        const float Ahead = 105f, Behind = 9f, MirrorAhead = 45f;

        struct Person { public float S, X, Height, Eager; public Matrix4x4 At; public Vector4 Coat, Spot, Origin; }
        sealed class Kind
        {
            public Mesh Mesh;
            public readonly List<Person> All = new List<Person>();
            public readonly Matrix4x4[] At = new Matrix4x4[Most];
            public readonly Vector4[] Coat = new Vector4[Most], Spot = new Vector4[Most], Origin = new Vector4[Most];
            public readonly MaterialPropertyBlock Block = new MaterialPropertyBlock(), One = new MaterialPropertyBlock();
        }

        // Dark winter coats, and now and then a bright one.
        static readonly Color[] coats =
        {
            Make.Hex("#33435e"), Make.Hex("#6a2f28"), Make.Hex("#46543c"), Make.Hex("#7a5c3a"), Make.Hex("#33353d"), Make.Hex("#8a7864"), Make.Hex("#5e3754"), Make.Hex("#285c59"),
            Make.Hex("#a8402e"), Make.Hex("#c08a34"), Make.Hex("#3c6a8e"), Make.Hex("#8f8c86"),
        };
        static readonly int team = Shader.PropertyToID("_Team"), spot = Shader.PropertyToID("_Spot"), origin = Shader.PropertyToID("_Origin");
        readonly Kind[] kinds = new Kind[Kinds];
        readonly Material look, mirrored;
        readonly bool many;

        public SkateFolk(IEnumerable<string[]> places)
        {
            look = SkateLook.Suit; mirrored = SkateLook.SuitMirror;
            many = SystemInfo.supportsInstancing;
            for (int i = 0; i < Kinds; i++) kinds[i] = new Kind();
            var turns = new Quaternion[Kinds];
            var sizes = new Vector3[Kinds];
            var source = Resources.Load<GameObject>("ThinIce/Folk");
            if (source == null) { Debug.LogError("Missing model: Resources/ThinIce/Folk"); return; }
            foreach (var f in source.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.name.Length < 2 || f.name[0] != 'P' || !char.IsDigit(f.name[1])) continue;
                int i = f.name[1] - '0';
                kinds[i].Mesh = f.sharedMesh;
                turns[i] = f.transform.rotation; sizes[i] = f.transform.lossyScale;
            }
            var dice = new Sim.Dice(77);
            foreach (var p in places)
            {
                float s = SkateView.Number(p[1]), x = SkateView.Number(p[2]), h = SkateView.Number(p[3]), face = SkateView.Number(p[4]);
                int kind = Mathf.Min(Kinds - 1, (int)(dice.Next() * Kinds));
                var at = SkateLook.World(s, x, h, out var way);
                var turn = way * Quaternion.Euler(0f, face, 0f);
                Color c = coats[(int)(dice.Next() * (coats.Length - 0.001f))];
                Vector3 to = way * Vector3.forward;
                kinds[kind].All.Add(new Person
                {
                    S = s, X = x, Height = h, Eager = dice.Range(0.6f, 1.1f), At = Matrix4x4.TRS(at, turn * turns[kind], sizes[kind] * dice.Range(0.94f, 1.05f)),
                    Coat = c, Spot = new Vector4(s, x, to.x, to.z), Origin = new Vector4(at.x, h, at.z, 1f),
                });
            }
            foreach (var k in kinds) k.All.Sort((a, b) => a.S.CompareTo(b.S));
        }

        /// <summary>from: how far along each viewer is. cheer: how close a skater has to be for people to get excited, by being there.</summary>
        public void Draw(float[] viewers, int count, Vector2 first, Vector2 second, float excited)
        {
            foreach (var k in kinds)
            {
                if (k.Mesh == null) continue;
                int n = 0, near = 0;
                // Those near enough to be mirrored come first.
                for (int round = 0; round < 2; round++)
                {
                    foreach (var p in k.All)
                    {
                        float best = -1000f;
                        for (int v = 0; v < count; v++) { float d = p.S - viewers[v]; if (d > -Behind && d < Ahead && (best < -900f || d < best)) best = d; }
                        if (best < -900f || best < MirrorAhead != (round == 0) || n >= Most) continue;
                        float close = Mathf.Max(Near(p.S - first.x), Near(p.S - second.x));
                        k.At[n] = p.At; k.Coat[n] = p.Coat; k.Spot[n] = p.Spot;
                        k.Origin[n++] = new Vector4(p.Origin.x, p.Origin.y, p.Origin.z, p.Eager * Mathf.Max(0.12f, close, excited));
                    }
                    if (round == 0) near = n;
                }
                if (n > 0) Batch(k, n, look);
                if (near > 0) Batch(k, near, mirrored);
            }
        }

        static float Near(float d) => d > -6f ? Mathf.Clamp01(1.25f - Mathf.Abs(d) / 34f) : Mathf.Clamp01(1f + (d + 6f) / 14f);

        void Batch(Kind k, int n, Material m)
        {
            const UnityEngine.Rendering.ShadowCastingMode off = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (many)
            {
                k.Block.SetVectorArray(team, k.Coat); k.Block.SetVectorArray(spot, k.Spot); k.Block.SetVectorArray(origin, k.Origin);
                Graphics.DrawMeshInstanced(k.Mesh, 0, m, k.At, n, k.Block, off, false);
                return;
            }
            for (int i = 0; i < n; i++)
            {
                k.One.SetVector(team, k.Coat[i]); k.One.SetVector(spot, k.Spot[i]); k.One.SetVector(origin, k.Origin[i]);
                Graphics.DrawMesh(k.Mesh, k.At[i], m, 0, null, 0, k.One, off, false);
            }
        }
    }
}
