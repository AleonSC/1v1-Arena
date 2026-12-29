using UnityEngine;

namespace Cursed
{
    /// <summary>
    /// Makes a picture of the light one player's camera catches: an old home video. See CurseTape.shader. It takes the place
    /// of PostFx, and isn't one of the "Glow effects" a player can switch off: without it there's only raw light.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CurseTape : MonoBehaviour
    {
        /// <summary>The house is seen at this many lines at most, however big the screen is.</summary>
        const int Lines = 620;
        static readonly int tape = Shader.PropertyToID("_Tape"), wide = Shader.PropertyToID("_TapeWide"), least = Shader.PropertyToID("_Least"), self = Shader.PropertyToID("_CurseSelf");
        static readonly int[] glows = { Shader.PropertyToID("_Glow1"), Shader.PropertyToID("_Glow2"), Shader.PropertyToID("_Glow3"), Shader.PropertyToID("_Glow4") };

        /// <summary>How near it is, how hard the camera has just been knocked, and how much of the picture is gone, 0 to 1.</summary>
        public float Near, Jolt, Black;
        /// <summary>Whose eyes these are, as their own shadow isn't seen. -1 for nobody's.</summary>
        public int Self;

        readonly RenderTexture[] chain = new RenderTexture[6];
        Material material;

        void OnPreRender() => Shader.SetGlobalFloat(self, Self);

        void OnDestroy() { if (material != null) Destroy(material); }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null)
            {
                var s = Resources.Load<Shader>("CurseTape");
                if (s == null || !s.isSupported) { Graphics.Blit(source, destination); return; }
                material = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
            }
            float aspect = source.width / (float)source.height;
            RenderTexture Smaller(RenderTexture from, float lines, float keep = 0f)
            {
                int h = Mathf.Max(2, Mathf.RoundToInt(lines));
                var to = RenderTexture.GetTemporary(Mathf.Max(2, Mathf.RoundToInt(lines * aspect)), h, 0, RenderTextureFormat.ARGBHalf);
                to.filterMode = FilterMode.Bilinear;
                to.wrapMode = TextureWrapMode.Clamp;
                material.SetFloat(least, keep);
                Graphics.Blit(from, to, material, 0);
                return to;
            }

            var light = source;
            while (light.height > Lines)
            {
                var less = Smaller(light, Mathf.Max(Lines, light.height / 2f));
                if (light != source) RenderTexture.ReleaseTemporary(light);
                light = less;
            }
            float full = Mathf.Min(720, source.height);
            for (int i = 0; i < chain.Length; i++) chain[i] = Smaller(i == 0 ? light : chain[i - 1], full / (2 << i), i == 0 ? 0.55f : 0f);
            for (int i = 0; i < glows.Length; i++) material.SetTexture(glows[i], chain[i < 3 ? i + 1 : 5]);
            material.SetVector(tape, new Vector4(Near, Jolt, Black, Time.unscaledTime % 600f));
            material.SetFloat(wide, aspect);
            Graphics.Blit(light, destination, material, 1);

            foreach (var g in chain) RenderTexture.ReleaseTemporary(g);
            if (light != source) RenderTexture.ReleaseTemporary(light);
        }
    }
}
