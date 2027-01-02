using System.Collections.Generic;
using System.Globalization;
using Strip.Sim;
using UnityEngine;

namespace Strip
{
    /// <summary>Everybody behind the fences: ten people from Blender, drawn hundreds of times. Only those near a viewer are drawn at all, and the shader makes them jump and wave to the beat.</summary>
    public sealed class StripFolk
    {
        const int Kinds = 10, Most = 200;
        const float Ahead = 130f, Behind = 12f;

        struct Person { public float Z, Eager; public Matrix4x4 At; public Vector4 Shirt, Origin; }
        sealed class Kind
        {
            public Mesh Mesh;
            public readonly List<Person> All = new List<Person>();
            public readonly Matrix4x4[] At = new Matrix4x4[Most];
            public readonly Vector4[] Shirt = new Vector4[Most], Origin = new Vector4[Most];
            public readonly MaterialPropertyBlock Block = new MaterialPropertyBlock(), One = new MaterialPropertyBlock();
        }

        static readonly Color[] shirts =
        {
            Make.Hex("#c2452f"), Make.Hex("#e2b04e"), Make.Hex("#4a7c8e"), Make.Hex("#dcd6c8"), Make.Hex("#8c3f6c"), Make.Hex("#48633c"), Make.Hex("#d46a48"), Make.Hex("#39497c"),
            Make.Hex("#ece8de"), Make.Hex("#24262c"), Make.Hex("#6fa8a0"), Make.Hex("#b85a78"),
        };
        static readonly int team = Shader.PropertyToID("_Team"), origin = Shader.PropertyToID("_Origin");
        readonly Kind[] kinds = new Kind[Kinds];
        readonly Material look;
        readonly bool many;

        /// <summary>place: whose fences they stand behind, as in Tour.</summary>
        public StripFolk(int place)
        {
            look = StripLook.Get("Folk");
            many = SystemInfo.supportsInstancing;
            for (int i = 0; i < Kinds; i++) kinds[i] = new Kind();
            var turns = new Quaternion[Kinds];
            var sizes = new Vector3[Kinds];
            var source = Resources.Load<GameObject>("Redline/Folk");
            var places = Resources.Load<TextAsset>(StripLook.File(place, "Places"));
            if (source == null || places == null) { Debug.LogError("Missing: Resources/Redline/Folk or " + StripLook.File(place, "Places")); return; }
            foreach (var f in source.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.name.Length < 2 || f.name[0] != 'P' || !char.IsDigit(f.name[1])) continue;
                int i = f.name[1] - '0';
                kinds[i].Mesh = f.sharedMesh;
                turns[i] = f.transform.rotation; sizes[i] = f.transform.lossyScale;
            }
            var dice = new Dice(77);
            foreach (var line in places.text.Split('\n'))
            {
                var words = line.Trim().Split(' ');
                if (words.Length < 5 || words[0] != "folk") continue;
                float n(int i) => float.Parse(words[i], CultureInfo.InvariantCulture);
                var at = new Vector3(n(1), n(3), n(2));
                float turn = n(4);
                if (at.z <= StripLook.Seam) Stand(at);
                if (at.z > StripLook.Seam - StripLook.Again) Stand(at + Vector3.forward * StripLook.Again);
                void Stand(Vector3 here)
                {
                    int kind = Mathf.Min(Kinds - 1, (int)(dice.Next() * Kinds));
                    kinds[kind].All.Add(new Person
                    {
                        Z = here.z, Eager = dice.Range(0.55f, 1.1f), At = Matrix4x4.TRS(here, Quaternion.Euler(0f, turn, 0f) * turns[kind], sizes[kind] * dice.Range(0.94f, 1.05f)),
                        Shirt = shirts[(int)(dice.Next() * (shirts.Length - 0.001f))], Origin = new Vector4(here.x, here.y, here.z, 1f),
                    });
                }
            }
        }

        /// <summary>viewers: how far along each camera is. first, second: how far along the cars are, and how fast (0 to 1). excited: how happy everyone is anyway.</summary>
        public void Draw(float[] viewers, int count, Vector2 first, Vector2 second, float excited)
        {
            foreach (var k in kinds)
            {
                if (k.Mesh == null) continue;
                int n = 0;
                foreach (var p in k.All)
                {
                    bool seen = false;
                    for (int v = 0; v < count; v++) { float d = p.Z - viewers[v]; seen |= d > -Behind && d < Ahead; }
                    if (!seen || n >= Most) continue;
                    float near = Mathf.Max(Near(p.Z, first), Near(p.Z, second));
                    k.At[n] = p.At; k.Shirt[n] = p.Shirt;
                    k.Origin[n++] = new Vector4(p.Origin.x, p.Origin.y, p.Origin.z, p.Eager * Mathf.Max(0.12f, near, excited));
                }
                if (n > 0) Batch(k, n);
            }
        }

        static float Near(float z, Vector2 car) => (0.35f + 0.65f * car.y) * Mathf.Clamp01(1.2f - Mathf.Abs(z - car.x) / 45f);

        void Batch(Kind k, int n)
        {
            const UnityEngine.Rendering.ShadowCastingMode off = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (many)
            {
                k.Block.SetVectorArray(team, k.Shirt); k.Block.SetVectorArray(origin, k.Origin);
                Graphics.DrawMeshInstanced(k.Mesh, 0, look, k.At, n, k.Block, off, false);
                return;
            }
            for (int i = 0; i < n; i++)
            {
                k.One.SetVector(team, k.Shirt[i]); k.One.SetVector(origin, k.Origin[i]);
                Graphics.DrawMesh(k.Mesh, k.At[i], look, 0, null, 0, k.One, off, false);
            }
        }
    }
}
