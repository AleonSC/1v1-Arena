using UnityEngine;

namespace Showroom
{
    /// <summary>The last thing that happens to the picture: joints, scorched edges and polish. See ShowFilm.shader.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class ShowFilm : MonoBehaviour
    {
        static readonly int film = Shader.PropertyToID("_Film");

        /// <summary>How much of the picture there is (0 black), and how warm its edge glows: the light is on whoever plays here.</summary>
        public float Light = 1f, Glow;
        Material material;

        void OnDestroy() { if (material != null) Destroy(material); }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null) material = ShowLook.Paint("ShowFilm");
            material.SetVector(film, new Vector4(Mathf.Max(0.8f, source.height / 1080f), Light, Glow, 0f));
            Graphics.Blit(source, destination, material, 0);
        }
    }
}
