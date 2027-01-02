using UnityEngine;

namespace Rc
{
    /// <summary>
    /// The camera. It never moves: the place it looks at is a picture that was taken from exactly there (Resources/ShortCircuit/RcSet.shader puts it on).
    /// That shows more than fits on most screens, so that there is always enough of it.
    /// </summary>
    public sealed class RcEye
    {
        /// <summary>Half as wide and as high as the picture is, one metre away, and how much of that has to be on the screen. As in Art/ShortCircuit/sets.py.</summary>
        const float Wide = 0.5119f, High = 0.2879f, LeastWide = 0.3839f, LeastHigh = 0.2159f;
        static readonly int sun = Shader.PropertyToID("_RcSun"), sunLook = Shader.PropertyToID("_RcSunLook"), sky = Shader.PropertyToID("_RcSky"), ground = Shader.PropertyToID("_RcGround"), shade = Shader.PropertyToID("_RcShade"), span = Shader.PropertyToID("_RcSpan"),
            eye = Shader.PropertyToID("_RcEye"), right = Shader.PropertyToID("_RcRight"), up = Shader.PropertyToID("_RcUp"), ahead = Shader.PropertyToID("_RcAhead");

        public readonly Camera World;
        readonly RcPage page;
        readonly Transform light;
        Scene scene;
        float shake;
        /// <summary>Half as wide and as high as what is on the screen, one metre away.</summary>
        public Vector2 Half { get; private set; } = new Vector2(LeastWide, LeastHigh);

        public RcEye(Transform parent)
        {
            World = Make.Cam(parent, "Camera", Color.black);
            Object.Destroy(World.GetComponent<PostFx>()); // the picture is finished as it is
            World.allowHDR = false; World.allowMSAA = true;
            World.renderingPath = RenderingPath.Forward;
            World.nearClipPlane = 3f; World.farClipPlane = 70f;
            page = World.gameObject.AddComponent<RcPage>();
            var l = Make.Sun(parent, Color.white, 1f, Vector3.zero);
            l.shadowStrength = 1f; l.shadowBias = 0.02f; l.shadowNormalBias = 0.2f;
            light = l.transform;
        }

        /// <summary>To another place.</summary>
        public void Go(Scene to)
        {
            scene = to;
            World.transform.localPosition = to.Eye;
            World.transform.localRotation = Quaternion.LookRotation(to.To - to.Eye);
            light.localRotation = Quaternion.LookRotation(-to.ToSun);
        }

        public void Shake(float much) => shake = Mathf.Max(shake, much);

        /// <summary>there: 0 if all is black.</summary>
        public void Show(float now, float dt, float there)
        {
            // Wider than the picture there is nothing: black on both sides
            float whole = (float)Screen.width / Screen.height, most = Wide / LeastHigh, aspect = Mathf.Min(whole, most);
            World.rect = whole > most ? new Rect(0.5f - 0.5f * most / whole, 0f, most / whole, 1f) : new Rect(0f, 0f, 1f, 1f);
            float half = Mathf.Clamp(LeastWide / aspect, LeastHigh, High);
            Half = new Vector2(half * aspect, half);
            World.fieldOfView = 2f * Mathf.Atan(half) * Mathf.Rad2Deg;
            shake = Mathf.MoveTowards(shake, 0f, dt * 2.2f);
            var turn = Quaternion.LookRotation(scene.To - scene.Eye);
            // As if it were nudged: the picture moves along
            World.transform.localRotation = turn * Quaternion.Euler(0.16f * shake * shake * Mathf.Sin(now * 71f), 0.16f * shake * shake * Mathf.Sin(now * 83f + 1f), 0f);
            page.There = there;

            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            Vector3 s = scene.ToSun, r = turn * Vector3.right, u = turn * Vector3.up, a = turn * Vector3.forward, e = World.transform.position;
            Shader.SetGlobalVector(sun, new Vector4(s.x, s.y, s.z, now));
            Shader.SetGlobalVector(sunLook, new Vector4(scene.Light.r, scene.Light.g, scene.Light.b, linear ? 1f : 0f));
            Shader.SetGlobalVector(sky, new Vector4(scene.Sky.r, scene.Sky.g, scene.Sky.b, scene.Agx ? 1f : 0f));
            Shader.SetGlobalVector(ground, new Vector4(scene.Ground.r, scene.Ground.g, scene.Ground.b, scene.Exposed));
            Shader.SetGlobalVector(shade, scene.Shade);
            Shader.SetGlobalVector(span, RcLook.Span);
            Shader.SetGlobalVector(eye, new Vector4(e.x, e.y, e.z, Wide));
            Shader.SetGlobalVector(right, new Vector4(r.x, r.y, r.z, High));
            Shader.SetGlobalVector(up, new Vector4(u.x, u.y, u.z, 0f));
            Shader.SetGlobalVector(ahead, new Vector4(a.x, a.y, a.z, 0f));
        }

        /// <summary>Where something in the world is on the HUD (1080 high).</summary>
        public Vector2 Spot(Vector3 at)
        {
            var v = World.WorldToViewportPoint(at);
            return new Vector2((World.rect.x + v.x * World.rect.width) * UI.W, (1f - v.y) * 1080f);
        }
    }

    /// <summary>Finishes the picture (Resources/ShortCircuit/RcPage.shader).</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class RcPage : MonoBehaviour
    {
        public float There = 1f;
        Material material;

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null) material = new Material(RcLook.Get("RcPage")) { hideFlags = HideFlags.DontSave };
            material.SetVector("_Page", new Vector4(There, 0.22f, 0f, 0f));
            Graphics.Blit(source, destination, material, 0);
        }

        void OnDestroy() { if (material != null) Destroy(material); }
    }
}
