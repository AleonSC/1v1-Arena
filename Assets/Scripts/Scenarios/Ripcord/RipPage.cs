using UnityEngine;

namespace Rip
{
    /// <summary>
    /// Makes a drawing of the camera's picture: ink, glow, what burns round the beasts, and whoever is cut in. See RipPage.shader. It
    /// takes the place of PostFx, and is there with "Glow effects" off too: it's how the game looks.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class RipPage : MonoBehaviour
    {
        const int Inked = 0, Beasts = 1, Shines = 2, Blurs = 3, All = 4, Last = 5, Alone = 6;
        const float Small = 270f; // how high the pictures are that get blurred

        static int Id(string name) => Shader.PropertyToID(name);
        static readonly int unitId = Id("_Unit"), blurId = Id("_Blur"), inkId = Id("_Ink"), maskA = Id("_MaskA"), maskB = Id("_MaskB"), bloomA = Id("_BloomA"), bloomB = Id("_BloomB"), auraA = Id("_AuraA"), auraB = Id("_AuraB"), auraFar = Id("_AuraFar"),
            hushId = Id("_Hush"), linesId = Id("_Lines"), lineTone = Id("_LineTone"), gradeId = Id("_Grade"), cutId = Id("_Cut"), cutTone = Id("_CutTone"), cutDark = Id("_CutDark"), kidId = Id("_Kid");

        /// <summary>What burns round each player's beast, in its alpha how strongly, and how far from the camera that is.</summary>
        public readonly Color[] Aura = { Color.clear, Color.clear };
        public readonly float[] AuraFar = new float[2];
        /// <summary>What the world is tinted while a beast has it, and in its alpha how much.</summary>
        public Color Hush = Color.clear;
        /// <summary>Lines that run to a spot of the picture (0 to 1 each way), how many of them there are, 0 to 1, and how far from it they end, in dots of 1080.</summary>
        public Vector2 LinesTo;
        public float Lines, LinesFrom = 430f;
        public Color LineTone = Color.white;
        /// <summary>0 to 1: dark corners, a flash, black. And how colourful it is, 1 as it was drawn.</summary>
        public float Corners = 0.3f, Flash, Black, Colourful = 1.06f;
        /// <summary>Whoever is cut in: how far, 0 to 1, and who.</summary>
        public float Cut;
        public int CutWho;
        public Texture Kid;
        /// <summary>This camera has nothing in its picture but them.</summary>
        public bool Portrait;
        Material material;

        /// <summary>Puts it on a camera that Make.Cam made, instead of what that came with.</summary>
        public static RipPage On(Camera cam)
        {
            Destroy(cam.GetComponent<PostFx>());
            // What a spot is stands in the picture's alpha, which has to get here as the shaders left it.
            cam.allowHDR = false; cam.allowMSAA = false;
            cam.depthTextureMode |= DepthTextureMode.Depth;
            return cam.gameObject.AddComponent<RipPage>();
        }

        static RenderTexture Get(int wide, int high, RenderTextureFormat format)
        {
            var t = RenderTexture.GetTemporary(wide, high, 0, format, RenderTextureReadWrite.Linear);
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        /// <summary>of, blurred so far (in its own dots). gone: it isn't needed any more after that.</summary>
        RenderTexture Blur(RenderTexture of, float far, bool gone)
        {
            RenderTexture half = Get(of.width, of.height, of.format), done = Get(of.width, of.height, of.format);
            material.SetVector(blurId, new Vector4(1f, 0f, far, 0f)); Graphics.Blit(of, half, material, Blurs);
            material.SetVector(blurId, new Vector4(0f, 1f, far, 0f)); Graphics.Blit(half, done, material, Blurs);
            RenderTexture.ReleaseTemporary(half);
            if (gone) RenderTexture.ReleaseTemporary(of);
            return done;
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null) material = RipLook.Page();
            source.filterMode = FilterMode.Bilinear;
            float unit = source.height / 1080f;
            material.SetVector(unitId, new Vector4(unit, 1f / unit, source.width / unit, source.height / unit));
            if (Portrait) { Graphics.Blit(source, destination, material, Alone); return; }

            var ink = Get(source.width, source.height, RenderTextureFormat.R8);
            Graphics.Blit(source, ink, material, Inked);
            int high = (int)Small, wide = Mathf.Max(1, Mathf.RoundToInt(Small * source.width / source.height));
            for (int p = 0; p < 2; p++) { var c = Aura[p]; material.SetVector(p == 0 ? auraA : auraB, new Vector4(c.r, c.g, c.b, c.a)); }
            material.SetVector(auraFar, new Vector4(AuraFar[0], AuraFar[1], 0f, 0f));
            var mask = Get(wide, high, RenderTextureFormat.ARGB32);
            Graphics.Blit(source, mask, material, Beasts);
            RenderTexture near = Blur(mask, 2.75f, true), far = Blur(near, 5.9f, false);
            var shine = Get(wide, high, RenderTextureFormat.ARGB32);
            Graphics.Blit(source, shine, material, Shines);
            RenderTexture close = Blur(shine, 1.5f, true), broad = Blur(close, 5.8f, false);

            material.SetTexture(inkId, ink); material.SetTexture(maskA, near); material.SetTexture(maskB, far); material.SetTexture(bloomA, close); material.SetTexture(bloomB, broad);
            material.SetVector(hushId, new Vector4(Hush.r, Hush.g, Hush.b, Hush.a));
            var page = Get(source.width, source.height, RenderTextureFormat.ARGB32);
            Graphics.Blit(source, page, material, All);

            int now = Mathf.FloorToInt(Time.time * 14f);
            material.SetVector(linesId, new Vector4(LinesTo.x, LinesTo.y, Lines, LinesFrom));
            material.SetVector(lineTone, new Vector4(LineTone.r, LineTone.g, LineTone.b, now % 97));
            material.SetVector(gradeId, new Vector4(Corners, Colourful, Flash, Black));
            material.SetVector(cutId, new Vector4(Cut, CutWho, now % 89, 0f));
            material.SetVector(cutTone, RipLook.Seen(RipLook.Bright(CutWho))); material.SetVector(cutDark, RipLook.Seen(RipLook.Deep(CutWho)));
            material.SetTexture(kidId, Kid != null ? Kid : Texture2D.blackTexture);
            Graphics.Blit(page, destination, material, Last);
            foreach (var t in new[] { ink, near, far, close, broad, page }) RenderTexture.ReleaseTemporary(t);
        }

        void OnDestroy() { if (material != null) Destroy(material); }
    }
}
