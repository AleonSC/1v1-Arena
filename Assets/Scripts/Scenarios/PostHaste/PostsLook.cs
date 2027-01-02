using System.Threading.Tasks;
using Posts.Sim;
using UnityEngine;

namespace Posts
{
    /// <summary>What Post Haste is painted with: ink, paper, and the shapes. Loaded the first time it is played, then kept.</summary>
    public static class PostsLook
    {
        public static readonly Color Paper = new Color(0.945f, 0.925f, 0.872f), Ink = PostsMarks.Black, Gold = PostsMarks.Gold, Grey = new Color(0.36f, 0.36f, 0.36f);
        /// <summary>The red of a seal, which isn't anybody's.</summary>
        public static readonly Color Seal = new Color(0.72f, 0.10f, 0.08f);
        public static Color Of(int player) => PostsMarks.Players[player];

        static Material body, paint, marks;
        static Texture2D noise;
        static readonly Mesh[] masters = new Mesh[2];
        static Mesh posts, lake;
        static Task<byte[]> grain;
        static readonly Task<Solid>[] solids = new Task<Solid>[2];

        public static Material Body => body != null ? body : (body = New("PostHaste/PostsBody"));
        public static Material Paint => paint != null ? paint : (paint = New("PostHaste/PostsPaint"));
        public static Material Marks => marks != null ? marks : (marks = New("PostHaste/PostsMarks"));
        public static Mesh Posts => posts != null ? posts : (posts = Made(PostsShapes.Posts(), "Posts"));
        public static Mesh Lake => lake != null ? lake : (lake = Made(PostsShapes.Lake(), "Lake"));

        static Material New(string shader) => new Material(Resources.Load<Shader>(shader)) { hideFlags = HideFlags.HideAndDontSave };

        /// <summary>Starts on what takes a moment, on other threads: that is what the briefing is for.</summary>
        public static void Prepare()
        {
            bool threads = Application.platform != RuntimePlatform.WebGLPlayer;
            if (noise == null && grain == null) grain = threads ? Task.Run(PostsNoise.Make) : Task.FromResult(PostsNoise.Make());
            for (int i = 0; i < 2; i++)
            {
                if (masters[i] != null || solids[i] != null) continue;
                var bytes = Resources.Load<TextAsset>("PostHaste/Master" + i).bytes;
                solids[i] = threads ? Task.Run(() => PostsShapes.Master(bytes)) : Task.FromResult(PostsShapes.Master(bytes));
            }
        }

        public static Mesh Master(int who)
        {
            if (masters[who] != null) return masters[who];
            Prepare();
            masters[who] = Made(solids[who].Result, "Master " + (who + 1));
            solids[who] = null;
            return masters[who];
        }

        public static Texture2D Noise
        {
            get
            {
                if (noise != null) return noise;
                Prepare();
                noise = new Texture2D(PostsNoise.Wide, PostsNoise.Wide, TextureFormat.RGBA32, false, true) { name = "Ink", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
                noise.LoadRawTextureData(grain.Result);
                noise.Apply(false, true);
                grain = null;
                return noise;
            }
        }

        static Mesh Made(Solid s, string name)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            m.vertices = s.At; m.normals = s.Facing; m.colors32 = s.Color;
            m.SetUVs(0, s.More);
            if (s.Bone != null) { m.SetUVs(1, s.Bone); m.SetUVs(2, s.Much); }
            m.triangles = s.Triangles;
            m.UploadMeshData(true);
            return m;
        }

        // ---------------------------------------------------------------- for what is written over it

        static Texture2D brush, seal;

        /// <summary>One stroke of a brush, from left to right, that runs dry at the end. White: it takes any colour.</summary>
        public static Texture2D Brush => brush != null ? brush : (brush = Drawn(512, 64, (x, y) =>
        {
            float v = Mathf.Abs(y * 2f - 1f), hair = Fbm(x * 1.6f + 2f, y * 9f), slow = Fbm(x * 5f + 40f, y > 0.5f ? 7f : 3f);
            float ends = Mathf.Min(x * 26f + 0.25f, (1f - x) * 15f + 0.1f), wide = Mathf.Min(1f, ends) * 0.86f - (slow - 0.48f) * 0.42f;
            float dry = Mathf.Lerp(-0.2f, 0.52f, Mathf.Pow(x, 2.2f));
            return Smooth(wide, wide - 0.16f, v) * Smooth(dry, dry + 0.10f, hair + 0.08f);
        }));

        /// <summary>A stone seal's print: square, chipped at the edges, not quite even inside.</summary>
        public static Texture2D Stamp => seal != null ? seal : (seal = Drawn(256, 256, (x, y) =>
        {
            float u = Mathf.Abs(x * 2f - 1f), v = Mathf.Abs(y * 2f - 1f), far = Mathf.Pow(Mathf.Pow(u, 9f) + Mathf.Pow(v, 9f), 1f / 9f);
            return Smooth(0.95f, 0.91f, far + (Fbm(x * 9f, y * 9f) - 0.48f) * 0.16f) * (0.80f + 0.20f * Smooth(0.30f, 0.46f, Fbm(x * 14f + 30f, y * 14f)));
        }));

        static float Smooth(float a, float b, float v) { float u = Mathf.Clamp01((v - a) / (b - a)); return u * u * (3f - 2f * u); }

        static float Fbm(float x, float y)
        {
            float sum = 0f, much = 0.5f;
            for (int o = 0; o < 4; o++, x *= 2f, y *= 2f, much *= 0.5f) sum += Mathf.Clamp01(Mathf.PerlinNoise(x + 13.7f * o, y + 5.3f * o)) * much;
            return sum;
        }

        static Texture2D Drawn(int w, int h, System.Func<float, float, float> much)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) px[y * w + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(much((x + 0.5f) / w, (y + 0.5f) / h))));
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }
    }
}
