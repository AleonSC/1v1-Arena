using UnityEngine;

namespace Fair
{
    /// <summary>
    /// One picture on the screen, and what it takes: a camera that sees the fair, up to twice as large as it's shown, as keys and tones
    /// (Resources/PopEm/Fair.cginc), and another one that has FairPage.shader draw a page of an old cartoon from that.
    /// </summary>
    public sealed class FairEye
    {
        /// <summary>Sees the fair.</summary>
        public readonly Camera World;
        readonly Camera shown;
        readonly FairLens lens;
        readonly FairPage page;
        RenderTexture film;

        public Seen Seen;
        /// <summary>It's on this machine's screen at all.</summary>
        public bool On { get; private set; }
        /// <summary>Which part of the screen it has.</summary>
        public Rect Part { get; private set; }
        public float Wide => shown.aspect;

        public FairEye(Transform parent, string name)
        {
            var go = new GameObject(name + " (fair)");
            go.transform.SetParent(parent, false);
            World = go.AddComponent<Camera>();
            World.clearFlags = CameraClearFlags.SolidColor;
            World.backgroundColor = Color.clear;
            World.allowHDR = World.allowMSAA = false; // keys can't be mixed
            World.renderingPath = RenderingPath.Forward;
            World.nearClipPlane = 0.12f; World.farClipPlane = 420f;
            World.cullingMask = 1;
            World.depth = -10;
            World.enabled = false;
            lens = go.AddComponent<FairLens>();

            shown = Make.Cam(parent, name, Color.black);
            Object.Destroy(shown.GetComponent<PostFx>()); // this has a look of its own
            shown.allowHDR = shown.allowMSAA = false;
            shown.cullingMask = 0;
            shown.enabled = false;
            page = shown.gameObject.AddComponent<FairPage>();
        }

        /// <summary>Puts it there. Null: nowhere.</summary>
        public void Show(Rect? part)
        {
            On = part.HasValue;
            shown.enabled = World.enabled = On;
            if (!On) return;
            Part = part.Value;
            shown.rect = Part;
            // Drawn twice as large as it is, as long as that isn't absurd
            int w = Mathf.Max(1, shown.pixelWidth), h = Mathf.Max(1, shown.pixelHeight);
            float over = Mathf.Clamp(2160f / h, 1f, 2f);
            int fw = Mathf.RoundToInt(w * over), fh = Mathf.RoundToInt(h * over);
            if (film == null || film.width != fw || film.height != fh)
            {
                Free();
                film = new RenderTexture(fw, fh, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "Fair film", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, antiAliasing = 1, useMipMap = false };
            }
            World.targetTexture = film;
            page.Film = film;
            page.Over = over;
        }

        /// <summary>iris: where it closes, and how large what's left is in heights of the picture; 3 is all of it.</summary>
        public void Look(in Seen seen, float now, float flash, Vector3 iris)
        {
            Seen = seen;
            World.transform.SetPositionAndRotation(seen.Eye, seen.Turn);
            World.fieldOfView = seen.Fov;
            lens.Now = now;
            page.Flash = flash;
            page.Iris = new Vector4(iris.x, iris.y, iris.z, seen.Wide);
        }

        public void Free()
        {
            if (film == null) return;
            if (World != null) World.targetTexture = null;
            film.Release();
            Object.Destroy(film);
            film = null;
        }
    }

    /// <summary>Tells the shaders how this camera sees, right before it does: there may be two of them.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class FairLens : MonoBehaviour
    {
        static readonly int sun = Shader.PropertyToID("_FairSun"), air = Shader.PropertyToID("_FairAir");
        static readonly Vector3 from = new Vector3(-1.1f, 1.4f, -1.9f).normalized;
        public float Now;
        Camera cam;

        void Awake() => cam = GetComponent<Camera>();

        void OnPreRender()
        {
            Shader.SetGlobalVector(sun, new Vector4(from.x, from.y, from.z, Now));
            Shader.SetGlobalVector(air, new Vector4(16f, 75f, 0f, 1f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)));
        }
    }

    /// <summary>Makes a page of what that saw: ink, paint, and ninety years in a tin (Resources/PopEm/FairPage.shader).</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class FairPage : MonoBehaviour
    {
        static readonly int page = Shader.PropertyToID("_Page"), iris = Shader.PropertyToID("_Iris"), odd = Shader.PropertyToID("_Odd");
        public RenderTexture Film;
        public float Over = 2f, Flash;
        public Vector4 Iris = new Vector4(0.5f, 0.5f, 3f, 1f);
        Material material;

        static float Any(int n) => Mathf.Abs(Mathf.Sin(n * 12.9898f) * 43.7585f % 1f);

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (Film == null) { Graphics.Blit(source, destination); return; }
            if (material == null) material = new Material(FairStage.Get("FairPage")) { hideFlags = HideFlags.DontSave };
            int now = Mathf.FloorToInt(Time.time * 12f);
            material.SetVector(page, new Vector4(Film.height / 900f * 2.1f, Over, 1f, Flash));
            material.SetVector(iris, Iris);
            material.SetVector(odd, new Vector4(Any(now) * 50f, Any(now + 7) * 50f, Any(now + 13), Any(Mathf.FloorToInt(Time.time * 60f))));
            Graphics.Blit(Film, destination, material);
        }

        void OnDestroy() { if (material != null) Destroy(material); }
    }
}
