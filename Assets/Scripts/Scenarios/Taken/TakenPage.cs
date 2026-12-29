using UnityEngine;

namespace Abduction
{
    /// <summary>
    /// Turns a player's picture into a page of an old comic (Resources/Taken/TakenPage.shader): ink along every edge, dots, and paper
    /// round it. It takes the place of PostFx, and is there with "Glow effects" off too: it's how the game looks.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class TakenPage : MonoBehaviour
    {
        static readonly int unitId = Shader.PropertyToID("_Unit"), moodId = Shader.PropertyToID("_Mood"), edgeId = Shader.PropertyToID("_Edge"), oddId = Shader.PropertyToID("_Odd"), inkId = Shader.PropertyToID("_TakenInk");

        /// <summary>0 to 1: lines of speed; colours printed beside where they belong; a page that's hardly printed at all; dark corners.</summary>
        public float Rush, Slip, Blind, Dark;
        /// <summary>What creeps in from the edges, and in its alpha how much of it.</summary>
        public Color Edge;
        Material material;

        /// <summary>Puts it on a camera that Make.Cam made, instead of what that came with.</summary>
        public static TakenPage On(Camera cam)
        {
            Destroy(cam.GetComponent<PostFx>());
            // Lines are found by the picture's alpha, which has to get here as the shaders left it.
            cam.allowHDR = false; cam.allowMSAA = false;
            cam.depthTextureMode |= DepthTextureMode.Depth;
            return cam.gameObject.AddComponent<TakenPage>();
        }

        static float Any(int n) => Mathf.Abs(Mathf.Sin(n * 12.9898f) * 43.7585f % 1f) * 50f;

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null) material = TakenLook.Get("TakenPage");
            float unit = source.height / 1080f;
            int now = Mathf.FloorToInt(Time.time * 12f);
            material.SetVector(unitId, new Vector4(unit, 1f / unit, source.width / unit, source.height / unit));
            material.SetVector(moodId, new Vector4(Rush, Slip, Blind, 0f));
            material.SetVector(edgeId, new Vector4(Edge.r, Edge.g, Edge.b, Edge.a));
            material.SetVector(oddId, new Vector4(Any(now), Any(now + 7), Any(now + 13), Dark));
            var ink = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.R8, RenderTextureReadWrite.Linear);
            ink.filterMode = FilterMode.Bilinear;
            Graphics.Blit(source, ink, material, 0);
            material.SetTexture(inkId, ink);
            Graphics.Blit(source, destination, material, 1);
            RenderTexture.ReleaseTemporary(ink);
        }
    }
}
