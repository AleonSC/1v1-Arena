using UnityEngine;

namespace Gods
{
    /// <summary>
    /// The last thing that happens to the picture: big pixels, few colours and a worn tape (see GodsFilm.shader). Corners jump from
    /// one of the big pixels to the next too, for which the other shaders have to know how many there are.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class GodsFilm : MonoBehaviour
    {
        /// <summary>About this many big pixels are on top of each other.</summary>
        const float Lines = 380f;
        const float Shades = 31f;

        static readonly int film = Shader.PropertyToID("_Film"), grid = Shader.PropertyToID("_Grid"), corners = Shader.PropertyToID("_GodsGrid");

        /// <summary>How much the tape is worn, and how dark it has become: 0 to 1.</summary>
        public float Worn = 1f, Dark;
        Material material;
        Camera cam;

        void Awake() => cam = GetComponent<Camera>();
        void OnDestroy() { if (material != null) Destroy(material); }

        /// <summary>How many of the screen's pixels one of the big ones is wide.</summary>
        static int Big(int high) => Mathf.Max(1, Mathf.RoundToInt(high / Lines));

        void OnPreRender()
        {
            int k = Big(cam.pixelHeight);
            Shader.SetGlobalVector(corners, new Vector4(cam.pixelWidth / (float)k, cam.pixelHeight / (float)k, 0f, 0f));
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null)
            {
                var s = Resources.Load<Shader>("SmallGods/GodsFilm");
                if (s == null || !s.isSupported) { Graphics.Blit(source, destination); return; }
                material = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
            }
            float k = Big(source.height);
            source.filterMode = FilterMode.Point;
            material.SetVector(film, new Vector4(Shades, Worn, Mathf.Floor(Time.unscaledTime * 15f) / 15f % 60f, Dark));
            material.SetVector(grid, new Vector4(source.width / k, source.height / k, 0f, 0f));
            Graphics.Blit(source, destination, material, 0);
        }
    }
}
