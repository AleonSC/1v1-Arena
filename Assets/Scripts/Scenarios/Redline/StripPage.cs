using UnityEngine;

namespace Strip
{
    /// <summary>
    /// What a player's picture goes through last (Resources/Redline/StripPage.shader): ink along every edge, lines of speed, and paper. It
    /// takes the place of PostFx, and is there with "Glow effects" off too: it's how the game looks.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class StripPage : MonoBehaviour
    {
        static readonly int page = Shader.PropertyToID("_Page"), burst = Shader.PropertyToID("_Burst"), odd = Shader.PropertyToID("_Odd");

        /// <summary>0 to 1: how fast it goes; how far the page is turned, until there's nothing left to see; and how far spikes reach in from the edges.</summary>
        public float Rush, Turn, Burst;
        public Color Color = Color.yellow;
        Camera cam;
        Material material;

        /// <summary>Pixels between the dots everything is printed in.</summary>
        public static float Dots => Mathf.Max(4f, Screen.height / 150f);

        /// <summary>Puts it on a camera that Make.Cam made, instead of what that came with.</summary>
        public static StripPage On(Camera cam)
        {
            Destroy(cam.GetComponent<PostFx>());
            // The outlines are found by the picture's alpha, which has to get here as the shaders left it.
            cam.allowHDR = false; cam.allowMSAA = false;
            return cam.gameObject.AddComponent<StripPage>();
        }

        static float Any(int n) => Mathf.Abs(Mathf.Sin(n * 12.9898f) * 43.7585f % 1f) * 50f;

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null) { material = StripLook.Get("Page"); cam = GetComponent<Camera>(); }
            // Where the road ends.
            var far = cam.WorldToViewportPoint(cam.transform.position + Vector3.forward * 1000f);
            if (far.z <= 0f) far = new Vector3(0.5f, 0.5f);
            int now = Mathf.FloorToInt(Time.time * 12f);
            material.SetVector(page, new Vector4(Rush, Turn, Burst, Mathf.Max(1f, Screen.height / 760f)));
            material.SetVector(burst, new Vector4(Color.r, Color.g, Color.b, Mathf.Clamp(far.y, 0.2f, 0.8f)));
            material.SetVector(odd, new Vector4(Any(now), Any(now + 7), Any(now + 13), Mathf.Clamp(far.x, 0.2f, 0.8f)));
            Graphics.Blit(source, destination, material);
        }
    }
}
