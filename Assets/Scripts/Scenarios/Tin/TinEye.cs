using UnityEngine;

namespace Tin
{
    /// <summary>
    /// The camcorder: a camera that sees the street with a far too large field of view, on a film a little larger than the screen, and another one that has
    /// TinPage.shader bend that round and put it on a tape.
    /// </summary>
    public sealed class TinEye
    {
        /// <summary>Sees the street.</summary>
        public readonly Camera World;
        readonly Camera shown;
        readonly TinGlass glass;
        readonly TinPage page;
        RenderTexture film;

        public Seen Seen;
        public float Wide => Mathf.Max(0.5f, shown.aspect);

        public TinEye(Transform parent)
        {
            var go = new GameObject("Camera (street)");
            go.transform.SetParent(parent, false);
            World = go.AddComponent<Camera>();
            World.clearFlags = CameraClearFlags.SolidColor;
            World.backgroundColor = new Color(0f, 0f, 0f, 1f);
            World.allowHDR = false; World.allowMSAA = true;
            World.renderingPath = RenderingPath.Forward;
            World.nearClipPlane = 0.05f; World.farClipPlane = 260f;
            World.cullingMask = 1;
            World.depth = -10;
            glass = go.AddComponent<TinGlass>();

            shown = Make.Cam(parent, "Camera", Color.black);
            Object.Destroy(shown.GetComponent<PostFx>()); // this has a look of its own
            shown.allowHDR = shown.allowMSAA = false;
            shown.cullingMask = 0;
            shown.rect = new Rect(0f, 0f, 1f, 1f);
            page = shown.gameObject.AddComponent<TinPage>();
        }

        /// <summary>Once every picture. thumbs: from the left and the right, and whose. open: how much of the picture there is, 0 to 1.</summary>
        public void Look(in Seen seen, float now, float wild, float jolt, float open, Vector4 thumbs)
        {
            int w = Mathf.Max(1, shown.pixelWidth), h = Mathf.Max(1, shown.pixelHeight);
            // What's in the middle gets the fewest points: that takes a larger film, as long as it isn't absurd
            float over = Mathf.Clamp(2160f / h, 1f, 1.4f);
            int fw = Mathf.RoundToInt(w * over), fh = Mathf.RoundToInt(h * over);
            if (film == null || film.width != fw || film.height != fh)
            {
                Free();
                film = new RenderTexture(fw, fh, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "Tin film", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, antiAliasing = 4, useMipMap = false };
            }
            World.targetTexture = film;
            World.aspect = seen.Wide;
            World.fieldOfView = TinLens.Fov(seen.Wide);
            World.transform.SetPositionAndRotation(seen.Eye, seen.Turn);
            Seen = seen;
            glass.Now = now;
            page.Film = film;
            page.Lens = new Vector4(0f, TinLens.Per(seen.Wide), seen.Wide, TinLens.Half(seen.Wide));
            page.Tape = new Vector4(now, wild, jolt, open);
            page.Thumbs = thumbs;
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

    /// <summary>Tells the shaders where the sun is, right before the street is drawn.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class TinGlass : MonoBehaviour
    {
        static readonly int sun = Shader.PropertyToID("_TinSun");
        /// <summary>FROM in Art/Tin/street.py is the same.</summary>
        static readonly Vector3 from = new Vector3(-0.42f, 0.60f, 1f).normalized;
        public float Now;

        void OnPreRender() => Shader.SetGlobalVector(sun, new Vector4(from.x, from.y, from.z, Now));
    }

    /// <summary>Puts what that saw on a tape (Resources/Tin/TinPage.shader).</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class TinPage : MonoBehaviour
    {
        static readonly int lens = Shader.PropertyToID("_Lens"), tape = Shader.PropertyToID("_Tape"), thumbs = Shader.PropertyToID("_Thumbs");
        public RenderTexture Film;
        public Vector4 Lens, Tape, Thumbs;
        Material material;

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (Film == null) { Graphics.Blit(source, destination); return; }
            if (material == null) material = new Material(TinStage.Get("TinPage")) { hideFlags = HideFlags.DontSave };
            material.SetVector(lens, Lens);
            material.SetVector(tape, Tape);
            material.SetVector(thumbs, Thumbs);
            Graphics.Blit(Film, destination, material);
        }

        void OnDestroy() { if (material != null) Destroy(material); }
    }
}
