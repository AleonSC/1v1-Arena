using UnityEngine;

namespace Quiet
{
    /// <summary>The last thing that happens to the picture: a little glow, and dark corners. See QuietFilm.shader.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class QuietFilm : MonoBehaviour
    {
        static readonly int film = Shader.PropertyToID("_Film"), side = Shader.PropertyToID("_Side"), glow = Shader.PropertyToID("_Glow");
        Material material;

        void OnDestroy() { if (material != null) Destroy(material); }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null) material = QuietLook.Paint("QuietFilm");
            int w = Mathf.Max(1, source.width / 4), h = Mathf.Max(1, source.height / 4);
            RenderTexture a = RenderTexture.GetTemporary(w, h, 0, source.format), b = RenderTexture.GetTemporary(w, h, 0, source.format);
            a.filterMode = b.filterMode = FilterMode.Bilinear;
            Graphics.Blit(source, a, material, 0);
            for (int i = 0; i < 2; i++)
            {
                float far = (1f + i * 1.6f) * h / 270f;
                material.SetVector(side, new Vector4(far, 0f, 0f, 0f)); Graphics.Blit(a, b, material, 1);
                material.SetVector(side, new Vector4(0f, far, 0f, 0f)); Graphics.Blit(b, a, material, 1);
            }
            material.SetVector(film, new Vector4(0.75f, 0.62f, 0.05f, NightFilm.Flicker ? Mathf.Floor(Time.unscaledTime * 12f) % 97f : 0f));
            material.SetTexture(glow, a);
            Graphics.Blit(source, destination, material, 2);
            RenderTexture.ReleaseTemporary(a); RenderTexture.ReleaseTemporary(b);
        }
    }
}
