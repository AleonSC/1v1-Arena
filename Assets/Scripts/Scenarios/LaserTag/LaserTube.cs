using UnityEngine;

namespace Laser
{
    /// <summary>Makes a picture tube of the screen: see LaserTube.shader. It takes the place of PostFx, and goes without the glow if that is switched off.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class LaserTube : MonoBehaviour
    {
        static readonly int step = Shader.PropertyToID("_Step"), tone = Shader.PropertyToID("_Tone");
        static readonly string[] glows = { "_Glow1", "_Glow2", "_Glow3" };
        static readonly int[] smaller = { 4, 10, 26 };

        /// <summary>Out of the game, and just hit: 0 to 1.</summary>
        public float Off, Hurt;

        readonly RenderTexture[] glow = new RenderTexture[3];
        readonly RenderTexture[] kept = new RenderTexture[2]; // this picture and the last one, by turns
        int turn;
        bool any;
        Material material;

        void OnDestroy() { Drop(); if (material != null) Destroy(material); }
        void OnDisable() => Drop();
        void Drop() { for (int i = 0; i < 2; i++) if (kept[i] != null) { kept[i].Release(); Destroy(kept[i]); kept[i] = null; } any = false; }

        /// <summary>Nothing glows on from before.</summary>
        public void Forget() => any = false;

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null)
            {
                var s = Resources.Load<Shader>("LaserTag/LaserTube");
                if (s == null || !s.isSupported) { Graphics.Blit(source, destination); return; }
                material = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
            }
            int w = source.width, h = source.height;
            if (kept[0] != null && (kept[0].width != w || kept[0].height != h)) Drop();
            if (kept[0] == null) for (int i = 0; i < 2; i++) kept[i] = new RenderTexture(w, h, 0, RenderTextureFormat.DefaultHDR, RenderTextureReadWrite.Default) { name = "kept" + i, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            RenderTexture now = kept[turn], old = kept[turn = 1 - turn];
            material.SetVector(tone, new Vector4(Mathf.Exp(-Time.unscaledDeltaTime / 0.012f), Off, Hurt, 1f));
            material.SetTexture("_Old", any ? (Texture)old : Texture2D.blackTexture);
            Graphics.Blit(source, now, material, 0);

            RenderTexture from = now;
            for (int i = 0; i < glow.Length; i++)
            {
                if (!PostFx.On) { material.SetTexture(glows[i], Texture2D.blackTexture); continue; }
                int a = Mathf.Max(2, w / smaller[i]), b = Mathf.Max(2, h / smaller[i]);
                RenderTexture x = Small(a, b), y = glow[i] = Small(a, b);
                for (int round = 0; round < 2; round++)
                {
                    material.SetVector(step, new Vector4((round == 0 ? 0.9f : 1f) / a, 0f, 0f, 0f)); Graphics.Blit(from, x, material, 1);
                    material.SetVector(step, new Vector4(0f, 1f / b, 0f, 0f)); Graphics.Blit(x, y, material, 1);
                    from = y;
                }
                RenderTexture.ReleaseTemporary(x);
                material.SetTexture(glows[i], y);
            }
            Graphics.Blit(now, destination, material, 2);
            for (int i = 0; i < glow.Length; i++) if (glow[i] != null) { RenderTexture.ReleaseTemporary(glow[i]); glow[i] = null; }
            any = true;
        }

        static RenderTexture Small(int w, int h)
        {
            var t = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.DefaultHDR);
            t.filterMode = FilterMode.Bilinear; t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }
    }
}
