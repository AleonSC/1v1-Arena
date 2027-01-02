using Cats.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cats
{
    /// <summary>
    /// The lawn. The same three patches of blades are laid all over it, for each camera anew: thick ones as far as it goes, finer ones
    /// between them nearby, and the finest right in front of the cat's nose. Where grass grows, and how long, stands in two small pictures
    /// of the garden from above, made here from its plan; the shader does the rest (CatsGrass.shader).
    /// </summary>
    public sealed class CatsGrass
    {
        const float Wide = 2f, Around = 16f; // a patch, and how far the pictures reach: GARDEN in Cats.cginc
        const int Fine = 320, Coarse = 128;
        static readonly int reachId = Shader.PropertyToID("_Reach"), lawnId = Shader.PropertyToID("_CatsLawn"), shadeId = Shader.PropertyToID("_CatsShade");

        /// <summary>From how near on it's drawn, how many blades a patch has, how wide they are.</summary>
        static readonly (float Fades, float Gone, int Blades, float Width)[] layers = { (19f, 25f, 420, 0.0085f), (8.5f, 12f, 1000, 0.0058f), (3.8f, 5.6f, 2300, 0.0042f) };

        readonly Mesh[] patches = new Mesh[layers.Length];
        readonly MaterialPropertyBlock[] blocks = new MaterialPropertyBlock[layers.Length];
        readonly Texture2D lawn, shade;
        readonly Material material;

        public CatsGrass()
        {
            material = CatsLook.Get("CatsGrass");
            for (int i = 0; i < layers.Length; i++)
            {
                patches[i] = Patch(layers[i].Blades, layers[i].Width, i, i == 0 ? 1 : 2);
                blocks[i] = new MaterialPropertyBlock();
                blocks[i].SetVector(reachId, new Vector4(layers[i].Fades, layers[i].Gone, 1f, 0f));
            }
            lawn = Picture("Lawn", Fine, Lawn); shade = Picture("Shade", Coarse, p => { float v = Open(p); return new Color(v, v, v, 1f); });
        }

        public void Drop() { foreach (var m in patches) Object.Destroy(m); Object.Destroy(lawn); Object.Destroy(shade); }

        /// <summary>Hands the pictures to everybody who asks: the ground, the bushes, the cats.</summary>
        public void Show() { Shader.SetGlobalTexture(lawnId, lawn); Shader.SetGlobalTexture(shadeId, shade); }

        /// <summary>Lays it out for one camera.</summary>
        public void Draw(Camera cam)
        {
            var eye = cam.transform.position;
            for (float z = -Garden.Z; z < Garden.Z; z += Wide)
                for (float x = -Garden.X; x < Garden.X; x += Wide)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + Wide / 2f - eye.x) - Wide / 2f), dz = Mathf.Max(0f, Mathf.Abs(z + Wide / 2f - eye.z) - Wide / 2f), far = Mathf.Sqrt(dx * dx + dz * dz);
                    for (int i = 0; i < layers.Length && far < layers[i].Gone; i++)
                        Graphics.DrawMesh(patches[i], Matrix4x4.Translate(new Vector3(x, 0f, z)), material, 0, cam, 0, blocks[i], ShadowCastingMode.Off, true, null, LightProbeUsage.Off);
                }
        }

        /// <summary>joints: how often a blade can bend. A corner is where its blade stands, how far up it is, how far to the side, and the blade's own number.</summary>
        static Mesh Patch(int blades, float width, int seed, int joints)
        {
            var luck = new System.Random(seed + 5);
            int per = joints * 2 + 1;
            var at = new Vector3[blades * per]; var uv = new Vector2[at.Length];
            var corners = new int[blades * (joints * 2 - 1) * 3];
            int side = Mathf.CeilToInt(Mathf.Sqrt(blades)), c = 0;
            for (int i = 0; i < blades; i++)
            {
                // One in each square of a grid, so that there are no bald spots.
                float x = (i % side + (float)luck.NextDouble()) / side * Wide, z = (i / side + (float)luck.NextDouble()) / side * Wide, own = (float)luck.NextDouble();
                int v = i * per;
                for (int j = 0; j <= joints; j++)
                {
                    float up = j / (float)joints, half = width * 0.5f * (1f - up * up * 0.55f);
                    if (j == joints) { at[v + j * 2] = new Vector3(x, 1f, z); uv[v + j * 2] = new Vector2(0f, own); continue; }
                    at[v + j * 2] = at[v + j * 2 + 1] = new Vector3(x, up, z);
                    uv[v + j * 2] = new Vector2(-half, own); uv[v + j * 2 + 1] = new Vector2(half, own);
                    corners[c++] = v + j * 2; corners[c++] = v + j * 2 + 2; corners[c++] = v + j * 2 + 1;
                    if (j == joints - 1) continue;
                    corners[c++] = v + j * 2 + 1; corners[c++] = v + j * 2 + 2; corners[c++] = v + j * 2 + 3;
                }
            }
            return new Mesh { name = "Grass " + seed, indexFormat = IndexFormat.UInt32, vertices = at, uv = uv, triangles = corners, bounds = new Bounds(new Vector3(Wide / 2f, 0.2f, Wide / 2f), new Vector3(Wide + 0.6f, 0.6f, Wide + 0.6f)) };
        }

        static Texture2D Picture(string name, int size, System.Func<Vector2, Color> at)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false, true) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var c = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) c[y * size + x] = at(new Vector2(x + 0.5f, y + 0.5f) / size * (2f * Around) - Vector2.one * Around);
            t.SetPixels(c);
            t.Apply(false);
            return t;
        }

        // ---------------------------------------------------------------- the garden from above

        /// <summary>Where people go all the time: from the deck to the pond, the shed and the washing line. The same as in Art/YoureWelcome/garden.py.</summary>
        static readonly Vector2[][] paths =
        {
            new[] { new Vector2(-1.5f, 7.6f), new Vector2(-2.4f, 4.4f), new Vector2(-6.0f, 0.6f), new Vector2(-8.2f, -3.4f) },
            new[] { new Vector2(-1.5f, 7.6f), new Vector2(3.0f, 5.6f), new Vector2(7.6f, 4.9f), new Vector2(10.9f, 5.6f) },
            new[] { new Vector2(-2.4f, 4.4f), new Vector2(-0.9f, -1.6f), new Vector2(-2.6f, -5.0f), new Vector2(-3.6f, -8.2f) },
        };

        static float Path(Vector2 p)
        {
            float best = 9f;
            foreach (var way in paths)
                for (int i = 0; i + 1 < way.Length; i++)
                {
                    Vector2 a = way[i], b = way[i + 1] - a;
                    best = Mathf.Min(best, (p - a - b * Mathf.Clamp01(Vector2.Dot(p - a, b) / b.sqrMagnitude)).magnitude);
                }
            return best;
        }

        static float Off(Rect r, Vector2 p) => Mathf.Max(Mathf.Abs(p.x - r.center.x) - r.width / 2f, Mathf.Abs(p.y - r.center.y) - r.height / 2f);

        /// <summary>How far outside a block p is; less than 0 inside.</summary>
        static float Off(Sim.Block b, Vector2 p)
        {
            var q = b.In(p);
            return b.Round ? q.magnitude - b.Half.x : Mathf.Max(Mathf.Abs(q.x) - b.Half.x, Mathf.Abs(q.y) - b.Half.y);
        }

        /// <summary>r: how long, g: how much, b: how dry.</summary>
        static Color Lawn(Vector2 p)
        {
            float much = 1f, tall = Garden.Long(p), near = 9f;
            foreach (var r in Garden.Beds) much = Mathf.Min(much, Off(r, p) * 9f);
            foreach (var r in Garden.Flowers) much = Mathf.Min(much, Off(r, p) * 9f);
            foreach (var b in Garden.Blocks) if (b.Low < 0.1f) { float d = Off(b, p); near = Mathf.Min(near, d); much = Mathf.Min(much, d * 14f); }
            much = Mathf.Min(much, (Garden.Pool(p) - 1.10f) * 9f);
            float worn = Mathf.Clamp01((Path(p) - 0.12f + 0.16f * (Mathf.PerlinNoise(p.x * 3f + 40f, p.y * 3f + 40f) - 0.5f)) / 0.24f);
            much = Mathf.Min(much, Mathf.Lerp(0.05f, 1f, worn));
            much = Mathf.Min(much, ((p - Garden.Tree).magnitude - 0.45f) * 2.4f); much = Mathf.Min(much, ((p - Garden.Tree2).magnitude - 0.40f) * 2.4f);
            if (Mathf.Abs(p.x) > Garden.X || Mathf.Abs(p.y) > Garden.Z || p.y > Garden.Z - 0.3f) much = 0f;
            // The mower doesn't get right up to things.
            float edge = Mathf.Clamp01(1f - near / 0.16f) * 0.30f + Mathf.Clamp01(1f - (Garden.X - Mathf.Abs(p.x)) / 0.25f) * 0.25f + Mathf.Clamp01(1f - (p.y + Garden.Z) / 0.25f) * 0.25f;
            float dry = 0.10f + 0.35f * Mathf.PerlinNoise(p.x * 0.35f + 11f, p.y * 0.35f + 7f) + 0.35f * (1f - worn) + 0.25f * tall;
            return new Color(Mathf.Max(tall, Mathf.Min(0.4f, edge)), Mathf.Clamp01(much), Mathf.Clamp01(dry), 1f);
        }

        /// <summary>How much of the sky is to be seen from the ground there.</summary>
        static float Open(Vector2 p)
        {
            float v = 1f;
            foreach (var b in Garden.Blocks)
            {
                float d = Off(b, p), high = Mathf.Min(b.Top, 1.6f);
                if (b.Top < 0.3f || b.Low > 1.7f && b.Low < 2.0f) continue; // glass doesn't count
                if (b.Low > 0.25f) v *= Mathf.Lerp(b.Low > 1f ? 0.30f : 0.42f, 1f, Mathf.SmoothStep(0f, 1f, (d + 0.12f) / (0.25f + 0.25f * b.Low)));
                else v *= Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(Mathf.Max(0f, d) / (0.55f * high + 0.08f)));
            }
            v *= Mathf.Lerp(0.62f, 1f, Mathf.InverseLerp(1.2f, 3.0f, (p - Garden.Tree).magnitude)); v *= Mathf.Lerp(0.66f, 1f, Mathf.InverseLerp(1.0f, 2.4f, (p - Garden.Tree2).magnitude));
            return Mathf.Clamp(v, 0.22f, 1f);
        }
    }
}
