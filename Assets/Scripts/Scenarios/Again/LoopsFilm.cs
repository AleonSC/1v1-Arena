using UnityEngine;

namespace Loops
{
    /// <summary>
    /// Makes brush strokes of the ship, once it has been drawn and before anybody is drawn into it. See LoopsPaint.shader.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class LoopsPaint : MonoBehaviour
    {
        static readonly int paint = Shader.PropertyToID("_Paint");
        Material material;

        void OnDestroy() { if (material != null) Destroy(material); }

        [ImageEffectOpaque]
        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null)
            {
                var s = Resources.Load<Shader>("Loops/LoopsPaint");
                if (s == null || !s.isSupported) { Graphics.Blit(source, destination); return; }
                material = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
            }
            float unit = source.height / 900f;
            material.SetVector(paint, new Vector4(1.25f * unit, 5f * unit, 0f, 0f));
            Graphics.Blit(source, destination, material, 0);
        }
    }

    /// <summary>The last thing that happens to the picture: paper, and the film it is on. See LoopsPaper.shader. Comes after PostFx.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class LoopsPaper : MonoBehaviour
    {
        static readonly int film = Shader.PropertyToID("_Film");

        /// <summary>How fast the film runs backwards, how dark and how white the picture is, and how much it shakes: 0 to 1.</summary>
        public float Back, Dark, White, Shake;
        Material material;

        void OnDestroy() { if (material != null) Destroy(material); }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null)
            {
                var s = Resources.Load<Shader>("Loops/LoopsPaper");
                if (s == null || !s.isSupported) { Graphics.Blit(source, destination); return; }
                material = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
            }
            material.SetVector(film, new Vector4(Back, Dark, White, Shake));
            Graphics.Blit(source, destination, material, 0);
        }
    }
}
