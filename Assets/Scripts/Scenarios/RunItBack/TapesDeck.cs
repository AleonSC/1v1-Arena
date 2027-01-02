using UnityEngine;

namespace Tapes
{
    /// <summary>
    /// Makes the picture of a camera into one off an old tape: few large dots, few colours, lines round things, and everything that goes
    /// wrong on a tape on top (Resources/RunItBack/TapeDeck.shader). What the camcorder writes into the picture (TapesOsd) goes on with it.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class TapesDeck : MonoBehaviour
    {
        /// <summary>How many dots high the picture is.</summary>
        public const int High = 270;

        static readonly int size = Shader.PropertyToID("_Size"), tape = Shader.PropertyToID("_Tape"), mood = Shader.PropertyToID("_Mood"), letters = Shader.PropertyToID("_Letters");
        static Material deck;

        /// <summary>How worn the tape is, 0 to 1; how badly it tears right now; how fast it winds; a white flash.</summary>
        public float Wear, Torn, Wind, Flash, Dark = 1f;
        public Texture2D Letters;
        Camera cam;

        /// <summary>How many dots across the picture is, for a camera.</summary>
        public static int Across(Camera cam) => Mathf.Max(16, Mathf.RoundToInt(High * (float)cam.pixelWidth / Mathf.Max(1, cam.pixelHeight)));

        /// <summary>What the shaders of the yard want to know, before a picture is taken.</summary>
        public void Ready(float haze)
        {
            if (cam == null) cam = GetComponent<Camera>();
            cam.depthTextureMode |= DepthTextureMode.Depth;
            Shader.SetGlobalVector(TapesLook.Now, new Vector4(cam.pixelHeight / (float)High, Time.unscaledTime % 600f, haze, 0f));
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (deck == null)
            {
                var shader = Resources.Load<Shader>("RunItBack/TapeDeck");
                if (shader == null || !shader.isSupported) { Graphics.Blit(source, destination); return; }
                deck = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            int w = Mathf.Max(16, Mathf.RoundToInt(High * (float)source.width / Mathf.Max(1, source.height)));
            deck.SetVector(size, new Vector4(w, High, 1f / w, 1f / High));
            deck.SetVector(tape, new Vector4(Time.unscaledTime % 600f, Wear, Torn, Wind));
            deck.SetVector(mood, new Vector4(Flash, Dark, 0f, 0f));
            deck.SetTexture(letters, Letters != null ? Letters : Texture2D.blackTexture);
            source.filterMode = FilterMode.Point;
            var small = RenderTexture.GetTemporary(w, High, 0, RenderTextureFormat.ARGB32);
            small.filterMode = FilterMode.Point;
            Graphics.Blit(source, small, deck, 0);
            Graphics.Blit(small, destination, deck, 1);
            RenderTexture.ReleaseTemporary(small);
        }
    }
}
