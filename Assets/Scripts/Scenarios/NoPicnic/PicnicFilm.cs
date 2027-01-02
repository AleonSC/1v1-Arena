using UnityEngine;

namespace Picnic
{
    /// <summary>Makes a page of a storybook of what the camera sees: see PicnicFilm.shader.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class PicnicFilm : MonoBehaviour
    {
        Material material;

        void OnDestroy() { if (material != null) Destroy(material); }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null) material = PicnicLook.Paint("PicnicFilm");
            source.filterMode = FilterMode.Bilinear; source.wrapMode = TextureWrapMode.Clamp;
            Graphics.Blit(source, destination, material, 0);
        }
    }
}
