using UnityEngine;

namespace Beach
{
    /// <summary>
    /// What films it: a camera that never moves and has BeachPoster paint the beach on a film larger than the screen, and another one that
    /// has BeachPage print that, with a sky behind it.
    /// </summary>
    public sealed class BeachEye
    {
        const float Down = 14.5f;
        /// <summary>Half of the picture's height and width, one metre away: what has to fit in.</summary>
        const float HalfHigh = 0.3492f, HalfWide = 0.6207f;
        static readonly Vector3 rest = new Vector3(0f, 5.9f, -13.2f);
        /// <summary>Which way the sun's light goes: over your left shoulder, so that every shadow lies where one sees it.</summary>
        public static readonly Vector3 Sun = new Vector3(0.679f, -0.574f, 0.458f).normalized;

        public readonly Camera World;
        readonly Camera shown;
        readonly BeachPage page;
        RenderTexture film;
        float shake;
        static readonly int sunId = Shader.PropertyToID("_BeachSun");

        public BeachEye(Transform parent)
        {
            var go = new GameObject("Camera (beach)");
            go.transform.SetParent(parent, false);
            World = go.AddComponent<Camera>();
            World.clearFlags = CameraClearFlags.SolidColor;
            World.backgroundColor = new Color(0f, 0f, 0f, 0f); // where nothing is, there is sky
            World.allowHDR = World.allowMSAA = false;
            World.renderingPath = RenderingPath.Forward;
            World.nearClipPlane = 2f; World.farClipPlane = 1000f;
            World.cullingMask = 1;
            World.depth = -10;
            World.transform.localPosition = rest;
            World.transform.localRotation = Quaternion.Euler(Down, 0f, 0f);

            shown = Make.Cam(parent, "Camera", Color.black);
            Object.Destroy(shown.GetComponent<PostFx>()); // this has a look of its own
            shown.allowHDR = shown.allowMSAA = false;
            shown.cullingMask = 0;
            page = shown.gameObject.AddComponent<BeachPage>();
        }

        public void Shake(float much) => shake = Mathf.Max(shake, much);

        public void Show(float now, float dt)
        {
            int w = Mathf.Max(1, shown.pixelWidth), h = Mathf.Max(1, shown.pixelHeight);
            float aspect = Mathf.Max(0.5f, shown.aspect), over = Mathf.Clamp(2160f / h, 1f, 2f);
            int fw = Mathf.RoundToInt(w * over), fh = Mathf.RoundToInt(h * over);
            if (film == null || film.width != fw || film.height != fh)
            {
                Drop();
                film = new RenderTexture(fw, fh, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "Beach film", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, antiAliasing = 1, useMipMap = false };
            }
            float half = Mathf.Max(HalfHigh, HalfWide / aspect);
            World.targetTexture = film;
            World.aspect = aspect;
            World.fieldOfView = 2f * Mathf.Atan(half) * Mathf.Rad2Deg;
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.8f);
            World.transform.localPosition = rest + World.transform.localRotation * new Vector3(Mathf.Sin(now * 71f), Mathf.Sin(now * 83f + 1f), 0f) * (0.05f * shake * shake);
            page.Film = film; page.Over = over; page.Now = now;
            page.Sky = new Vector4(0.5f + Mathf.Tan(Down * Mathf.Deg2Rad) / (2f * half), 0.5f + 0.24f / (2f * half * aspect), aspect, 0f);
            Shader.SetGlobalVector(sunId, new Vector4(-Sun.x, -Sun.y, -Sun.z, now));
            Shader.SetGlobalTexture("_BeachGrain", BeachLook.Grain);
        }

        /// <summary>Where something in the world is on the HUD (1080 high).</summary>
        public Vector2 Spot(Vector3 at)
        {
            var v = World.WorldToViewportPoint(at);
            return new Vector2(v.x * UI.W, (1f - v.y) * 1080f);
        }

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

    /// <summary>Prints what that saw (Resources/WishYouWereHere/BeachPage.shader).</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class BeachPage : MonoBehaviour
    {
        public RenderTexture Film;
        public float Over = 1f, Now;
        public Vector4 Sky;
        Material material;

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (Film == null) { Graphics.Blit(source, destination); return; }
            if (material == null)
            {
                material = new Material(BeachLook.Get("BeachPage")) { hideFlags = HideFlags.DontSave };
                material.SetTexture("_Grain", BeachLook.Grain);
            }
            material.SetVector("_Page", new Vector4(Film.height / 2160f, Over, Now, QualitySettings.activeColorSpace == ColorSpace.Linear ? 1f : 0f));
            material.SetVector("_Sky", Sky);
            Graphics.Blit(Film, destination, material, 0);
        }

        void OnDestroy() { if (material != null) Destroy(material); }
    }
}
