using UnityEngine;

namespace Hang
{
    /// <summary>The last thing that happens to the picture: rain, silver and scratches, and light round the two of them. See HangFilm.shader.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class HangFilm : MonoBehaviour
    {
        static readonly int film = Shader.PropertyToID("_Film"), shock = Shader.PropertyToID("_Shock");

        /// <summary>Seconds, how much rain leans, how much of the picture there is (0 black), and how much of a hit is still to be seen.</summary>
        public float Now, Lean, Light = 1f, Shock;
        Material material;

        void OnDestroy() { if (material != null) Destroy(material); }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null) material = HangLook.Paint("HangFilm");
            bool shaky = NightFilm.Flicker; // the player's setting for flickering film
            material.SetVector(film, new Vector4(Now % 1000f, Mathf.Max(0.8f, source.height / 760f), shaky ? 1f : 0f, Lean));
            material.SetVector(shock, new Vector4(shaky && Shock > 0.6f ? 1f : 0f, Light, 0f, 0f));
            Graphics.Blit(source, destination, material, 0);
        }
    }
}
