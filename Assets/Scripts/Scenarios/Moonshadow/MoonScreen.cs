using UnityEngine;

namespace Moon
{
    /// <summary>
    /// What a player's picture goes through last (Resources/Moonshadow/MoonScreen.shader): some 216 large dots from top to bottom
    /// and 32 shades of each colour. It takes the place of PostFx, and is there with "Glow effects" off too: it's how the game looks.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class MoonScreen : MonoBehaviour
    {
        const float Lines = 216f;
        static readonly int pixel = Shader.PropertyToID("_MoonPixel"), cell = Shader.PropertyToID("_Cell"), look = Shader.PropertyToID("_Look"), shadows = Shader.PropertyToID("_Shadows");

        /// <summary>How many of the screen's own pixels a dot is wide.</summary>
        public static int Cell => Mathf.Max(1, Mathf.RoundToInt(Screen.height / Lines));

        public float Saturation = 1f, Vignette = 0.35f;
        /// <summary>Red and blue apart towards the edges, in dots; and a sense of speed, 0 to 1.</summary>
        public float Fringe, Rush;
        /// <summary>What the dark parts are multiplied by.</summary>
        public Color Shadows = Color.white;
        Material material;

        /// <summary>Puts it on a camera that Make.Cam made, instead of what that came with.</summary>
        public static MoonScreen On(Camera cam)
        {
            Destroy(cam.GetComponent<PostFx>());
            cam.allowMSAA = false; // it would smooth the very edges that should be seen
            return cam.gameObject.AddComponent<MoonScreen>();
        }

        /// <summary>The shaders in the village have to know how large the dots are, too.</summary>
        void OnPreRender() => Shader.SetGlobalFloat(pixel, Cell);

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null) material = MoonLook.New("Screen", "MoonScreen");
            material.SetFloat(cell, Cell);
            material.SetVector(look, new Vector4(Saturation, Vignette, Fringe, Rush));
            material.SetVector(shadows, new Vector4(Shadows.r, Shadows.g, Shadows.b, 1f));
            Graphics.Blit(source, destination, material);
        }
    }
}
