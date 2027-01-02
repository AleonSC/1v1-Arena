using UnityEngine;

namespace Bull
{
    /// <summary>
    /// What films it: a camera in the stalls that has BullStage light the stage, on a film larger than the screen, and another one that has
    /// BullPage make that look like 1903.
    /// </summary>
    public sealed class BullEye
    {
        const float Down = 2f;
        /// <summary>Half of the picture's height and width, one metre away: what has to fit in.</summary>
        const float HalfHigh = 0.2446f, HalfWide = 0.4348f;
        static readonly Vector3 rest = new Vector3(0f, 3.7f, -12.6f), back = new Vector3(0f, 3.9f, -13.8f);
        /// <summary>Which way the large lamp shines.</summary>
        public static readonly Vector3 Lamp = new Vector3(7f, -6.6f, 13f).normalized;
        /// <summary>So many pictures a second, as they did then. What moves on the stage isn't that slow: one has to play.</summary>
        const float Rate = 16f;

        public readonly Camera World;
        readonly Camera shown;
        readonly BullPage page;
        RenderTexture film;
        float shake, far;
        static readonly int lampId = Shader.PropertyToID("_BullLamp");

        /// <summary>The shutter: where in the picture it closes, and how far it is open, 0 to 1.</summary>
        public Vector2 IrisAt = new Vector2(0.5f, 0.5f);
        public float Iris = 1f;
        /// <summary>1: a little further away, for the end.</summary>
        public float Back;

        public BullEye(Transform parent)
        {
            var go = new GameObject("Camera (stage)");
            go.transform.SetParent(parent, false);
            World = go.AddComponent<Camera>();
            World.clearFlags = CameraClearFlags.SolidColor;
            World.backgroundColor = Color.black;
            World.allowHDR = World.allowMSAA = false;
            World.renderingPath = RenderingPath.Forward;
            World.nearClipPlane = 2f; World.farClipPlane = 80f;
            World.cullingMask = 1;
            World.depth = -10;
            World.transform.localPosition = rest;
            World.transform.localRotation = Quaternion.Euler(Down, 0f, 0f);

            shown = Make.Cam(parent, "Camera", Color.black);
            Object.Destroy(shown.GetComponent<PostFx>()); // this has a look of its own
            shown.allowHDR = shown.allowMSAA = false;
            shown.cullingMask = 0;
            page = shown.gameObject.AddComponent<BullPage>();
        }

        public void Shake(float much) => shake = Mathf.Max(shake, much);

        public void Show(float now, float fury, float dt)
        {
            int w = Mathf.Max(1, shown.pixelWidth), h = Mathf.Max(1, shown.pixelHeight);
            float aspect = Mathf.Max(0.5f, shown.aspect), over = Mathf.Clamp(1620f / h, 1f, 1.5f);
            int fw = Mathf.RoundToInt(w * over), fh = Mathf.RoundToInt(h * over);
            if (film == null || film.width != fw || film.height != fh)
            {
                Drop();
                film = new RenderTexture(fw, fh, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "Bull film", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, antiAliasing = 1, useMipMap = false };
            }
            World.targetTexture = film;
            World.aspect = aspect;
            World.fieldOfView = 2f * Mathf.Atan(Mathf.Max(HalfHigh, HalfWide / aspect)) * Mathf.Rad2Deg;
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.6f);
            far = Back;
            World.transform.localPosition = Vector3.Lerp(rest, back, far) + new Vector3(Mathf.Sin(now * 71f), Mathf.Sin(now * 83f + 1f), 0f) * (0.09f * shake * shake + 0.008f * fury);
            bool moves = NightFilm.Flicker;
            float n = Mathf.Floor(now * (moves ? Rate : 6f)) % 997f;
            page.Film = film;
            page.Page = new Vector4(aspect, n, moves ? 1f : 0f, QualitySettings.activeColorSpace == ColorSpace.Linear ? 1f : 0f);
            page.Iris = new Vector4(IrisAt.x, IrisAt.y, Iris >= 1f ? 9f : Mathf.Max(0f, Iris) * 1.9f, moves ? 1f + 0.03f * Mathf.Sin(n * 2.4f) + 0.022f * Mathf.Sin(n * 5.1f + 1f) : 1f);
            Shader.SetGlobalVector(lampId, new Vector4(-Lamp.x, -Lamp.y, -Lamp.z, fury));
            Shader.SetGlobalTexture("_BullGrain", BullLook.Grain);
        }

        /// <summary>Where something on the stage is in the picture, from 0, 0 at the bottom left.</summary>
        public Vector2 Spot(Vector3 at) { var v = World.WorldToViewportPoint(at); return new Vector2(v.x, v.y); }

        void Drop()
        {
            if (film == null) return;
            if (World != null) World.targetTexture = null;
            film.Release();
            Object.Destroy(film);
            film = null;
        }

        public void Free() => Drop();
    }

    /// <summary>Makes an old film of what that saw (Resources/TinBull/BullPage.shader).</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class BullPage : MonoBehaviour
    {
        public RenderTexture Film;
        public Vector4 Page, Iris;
        Material material;

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (Film == null) { Graphics.Blit(source, destination); return; }
            if (material == null)
            {
                material = new Material(BullLook.Get("BullPage")) { hideFlags = HideFlags.DontSave };
                material.SetTexture("_Grain", BullLook.Grain);
            }
            material.SetVector("_Page", Page);
            material.SetVector("_Iris", Iris);
            Graphics.Blit(Film, destination, material, 0);
        }

        void OnDestroy() { if (material != null) Destroy(material); }
    }
}
