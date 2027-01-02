using UnityEngine;

namespace Robed
{
    /// <summary>
    /// The finish of the picture, on its camera: what is bright spreads a little, a hard blow blurs and splits the edges, focus takes the
    /// colour out. The shaders of Dress Code hand over light, so this always runs; only the glow goes with the player's setting for it.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class DressFilm : MonoBehaviour
    {
        const int Levels = 6;
        /// <summary>0 to 1 each.</summary>
        public float Hit, Focus, Slip, Dark;

        readonly RenderTexture[] chain = new RenderTexture[Levels];
        Material material;

        void OnDestroy() { if (material != null) Destroy(material); }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null) material = DressLook.Paint("DressFilm");
            int w = source.width / 2, h = source.height / 2, used = 0;
            for (int i = 0; PostFx.On && i < Levels && w >= 4 && h >= 4; i++, w /= 2, h /= 2)
            {
                chain[i] = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.DefaultHDR);
                chain[i].filterMode = FilterMode.Bilinear;
                Graphics.Blit(i == 0 ? source : chain[i - 1], chain[i], material, i == 0 ? 0 : 1);
                used++;
            }
            for (int i = used - 1; i > 0; i--) Graphics.Blit(chain[i], chain[i - 1], material, 2);
            material.SetVector("_Film", new Vector4(Hit, Focus, Slip, Dark));
            material.SetFloat("_Bright", used > 0 ? 1f : 0f);
            material.SetTexture("_Spread", used > 0 ? (Texture)chain[0] : Texture2D.blackTexture);
            Graphics.Blit(source, destination, material, 3);
            for (int i = 0; i < used; i++) { RenderTexture.ReleaseTemporary(chain[i]); chain[i] = null; }
        }
    }
}
