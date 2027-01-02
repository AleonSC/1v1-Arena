using UnityEngine;

namespace Shoulder
{
    /// <summary>The last thing that happens to the picture: glare, the sun in the lens or grain, and the colours of the film. See ShoulderFilm.shader.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class ShoulderFilm : MonoBehaviour
    {
        static readonly int glow = Shader.PropertyToID("_Glow"), wide = Shader.PropertyToID("_Wide"), sun = Shader.PropertyToID("_Sun"), film = Shader.PropertyToID("_Film"), way = Shader.PropertyToID("_Way");

        /// <summary>Where on the screen the sun is (x, y) and how much of it is seen (z).</summary>
        public Vector3 Sun;
        /// <summary>How much picture there is (0 black), how hurt they are, how white a flash is, and how high the black bars are, as a share of the picture.</summary>
        public float Light = 1f, Hurt, Flash, Bars;
        Material material;

        void OnDestroy() { if (material != null) Destroy(material); }

        static RenderTexture New(RenderTexture like, int size)
        {
            var t = RenderTexture.GetTemporary(Mathf.Max(8, like.width / size), Mathf.Max(8, like.height / size), 0, like.format);
            t.filterMode = FilterMode.Bilinear; t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        void Blur(RenderTexture a, RenderTexture b)
        {
            material.SetVector(way, new Vector4(1f / a.width, 0f, 0f, 0f)); Graphics.Blit(a, b, material, 1);
            material.SetVector(way, new Vector4(0f, 1f / a.height, 0f, 0f)); Graphics.Blit(b, a, material, 1);
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null) material = ShoulderLook.Paint("ShoulderFilm");
            material.SetVector(sun, new Vector4(Sun.x, Sun.y, Sun.z, (float)source.height / source.width));
            material.SetVector(film, new Vector4(Light, Hurt, Flash, Bars));
            if (!PostFx.On)
            {
                material.SetTexture(glow, Texture2D.blackTexture); material.SetTexture(wide, Texture2D.blackTexture);
                Graphics.Blit(source, destination, material, 2);
                return;
            }
            RenderTexture a = New(source, 4), b = New(source, 4), c = New(source, 16), d = New(source, 16);
            Graphics.Blit(source, a, material, 0);
            Blur(a, b);
            material.SetVector(way, new Vector4(1f / a.width, 0f, 0f, 0f)); Graphics.Blit(a, c, material, 1);
            Blur(c, d); Blur(c, d);
            material.SetTexture(glow, a); material.SetTexture(wide, c);
            Graphics.Blit(source, destination, material, 2);
            RenderTexture.ReleaseTemporary(a); RenderTexture.ReleaseTemporary(b); RenderTexture.ReleaseTemporary(c); RenderTexture.ReleaseTemporary(d);
        }
    }
}
