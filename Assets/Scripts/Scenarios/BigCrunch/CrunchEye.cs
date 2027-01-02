using System;
using UnityEngine;

namespace Crunch
{
    /// <summary>
    /// What films it: a camera high in front of both galaxies that puts them onto a film, and another one that has CrunchFilm make the
    /// picture of that. On the film are the numbers a screen shows, whatever colour space the project has, and in its alpha how much of the
    /// sky something covers. That way it looks the same everywhere.
    /// </summary>
    public sealed class CrunchEye
    {
        public const float Angle = 30f;
        public readonly Camera World;
        public readonly CrunchPicture Picture;
        /// <summary>How many dots of the film there are for one of the screen. Pictures without Unity ask for more, because they have nothing else to smooth edges with.</summary>
        public static float Fine = 1f;
        readonly Camera shown;
        RenderTexture film;
        Vector3 at;
        float far = 95f, clock, less = 1f, slow;
        public float Shake;

        public CrunchEye(Transform parent)
        {
            var go = new GameObject("Camera (galaxies)");
            go.transform.SetParent(parent, false);
            World = go.AddComponent<Camera>();
            World.clearFlags = CameraClearFlags.SolidColor;
            World.backgroundColor = new Color(0f, 0f, 0f, 0f);
            World.allowHDR = false;
            World.renderingPath = RenderingPath.Forward;
            World.nearClipPlane = 5f; World.farClipPlane = 400f;
            World.fieldOfView = Angle;
            World.cullingMask = 1;
            World.depth = -10;
            shown = Make.Cam(parent, "Camera", Color.black);
            UnityEngine.Object.Destroy(shown.GetComponent<PostFx>()); // this has a look of its own
            shown.allowHDR = shown.allowMSAA = false;
            shown.cullingMask = 0;
            Picture = shown.gameObject.AddComponent<CrunchPicture>();
        }

        /// <summary>Has both in the picture, with room for the gods above them. close: only the first, from nearby.</summary>
        public void Follow(Vector3 a, Vector3 b, bool wider, bool close, bool still, float dt)
        {
            Film(dt);
            clock += dt;
            Vector3 mid = close ? a : (a + b) * 0.5f;
            float half = close ? 11.5f : Mathf.Abs(a.x - b.x) * 0.5f + 11f + Mathf.Abs(a.z - b.z) * 0.15f, deep = close ? 0f : Mathf.Abs(a.z - b.z) * 0.5f, tall = close ? 14.5f : 20f, rim = close ? 4f : 11f, down = close ? 0.46f : 0.66f;
            float t = Mathf.Tan(Angle * 0.5f * Mathf.Deg2Rad), cos = Mathf.Cos(down), sin = Mathf.Sin(down), top = tall * cos + deep * sin, below = (deep * 1.45f + rim) * sin * 1.15f; // the lower one stays above the powers
            float want = Mathf.Max(half / (t * World.aspect), Mathf.Max((top + below) * 0.5f / t, close ? 20f : 62f)) * (wider ? 1.12f : 1f), k = still ? 1f : 1f - Mathf.Exp(-dt * 2.4f);
            far += (want - far) * k;
            at += (new Vector3(mid.x, (top - below) * 0.5f / cos, mid.z) - at) * k;
            Shake *= Mathf.Exp(-dt * 5f);
            var to = at + new Vector3(Mathf.Sin(clock * 71f), Mathf.Sin(clock * 83f), 0f) * Shake;
            World.transform.localPosition = to + new Vector3(0f, sin * far, -cos * far);
            World.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, -sin, cos), Vector3.up);
            float wide = World.aspect;
            Picture.Part = new Vector4(Mathf.Min(1f, wide / 1.6f) * 0.9f, Mathf.Min(1f, 1.6f / wide) * 0.9f, at.x * 0.0012f, at.z * 0.0012f);
        }

        void Film(float dt)
        {
            // Too much for this computer? Then coarser
            if (dt > 0f) slow = Mathf.Clamp(slow + (Time.unscaledDeltaTime > 1f / 42f ? Time.unscaledDeltaTime : -Time.unscaledDeltaTime * 0.5f), 0f, 2.5f);
            if (slow >= 2.5f && less > 0.55f) { less -= 0.2f; slow = 0f; }
            int w = Mathf.Max(1, shown.pixelWidth), h = Mathf.Max(1, shown.pixelHeight);
            float over = Fine * less * Mathf.Min(1f, 1620f / h); // on a 4K screen nobody sees the difference
            int fw = Mathf.RoundToInt(w * over), fh = Mathf.RoundToInt(h * over);
            if (film == null || film.width != fw || film.height != fh)
            {
                Free();
                film = new RenderTexture(fw, fh, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "Big Crunch film", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, antiAliasing = Fine > 1f ? 1 : 4, useMipMap = false };
            }
            World.allowMSAA = true;
            World.targetTexture = film;
            World.aspect = Mathf.Max(0.5f, (float)w / h);
            Picture.Film = film;
        }

        /// <summary>How many dots high the film is.</summary>
        public float High => film.height;
        public static float Lens => 1f / Mathf.Tan(Angle * 0.5f * Mathf.Deg2Rad);

        /// <summary>Where something is in the picture: 0 to 1, from the bottom left. z: how far away.</summary>
        public Vector3 Seen(Vector3 p) => World.WorldToViewportPoint(p);

        /// <summary>What a point of the screen lies on, in the plane of the galaxies. From the middle, in heights of the screen.</summary>
        public Vector2 Ground(Vector2 point)
        {
            var eye = World.transform;
            var way = eye.forward * Lens + eye.right * (point.x * 2f) + eye.up * (point.y * 2f);
            var from = eye.localPosition;
            if (way.y > -0.01f) way.y = -0.01f;
            var p = from - way * (from.y / way.y);
            return new Vector2(p.x, p.z);
        }

        public void Free()
        {
            if (film == null) return;
            if (World != null) World.targetTexture = null;
            film.Release();
            UnityEngine.Object.Destroy(film);
            film = null;
        }
    }

    /// <summary>Makes the picture of what that saw (Resources/BigCrunch/CrunchFilm.shader).</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CrunchPicture : MonoBehaviour
    {
        public RenderTexture Film;
        /// <summary>Which part of the sky is seen: how much of it, and how far from its middle.</summary>
        public Vector4 Part = new Vector4(0.9f, 0.9f, 0f, 0f);
        /// <summary>Where the black holes are in the picture, how large in heights of it (0: there is none), and how much each bends light.</summary>
        public readonly Vector4[] Holes = new Vector4[7];
        /// <summary>How dark it all is, 0 to 1.</summary>
        public float Dark;
        Material material;
        RenderTexture sky;

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (Film == null) { Graphics.Blit(source, destination); return; }
            if (material == null) material = CrunchLook.Get("CrunchFilm");
            if (sky == null) sky = new RenderTexture(2048, 1280, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "Big Crunch sky", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            if (!sky.IsCreated()) { sky.Create(); Graphics.Blit(Texture2D.blackTexture, sky, material, 0); } // the graphics card may forget it
            int w = source.width, h = source.height, sh = 270, sw = Mathf.Max(1, sh * w / h);
            float wide = (float)w / h;
            material.SetTexture("_Sky", sky);
            material.SetVector("_Part", Part);
            RenderTexture a = Soft(sw, sh), b = Soft(sw, sh);
            material.SetVector("_Step", new Vector4(1f / (1080f * wide), 1f / 1080f, 0f, 0f));
            Graphics.Blit(Film, a, material, 1);
            for (int i = 0; i < 2; i++)
            {
                material.SetVector("_Step", new Vector4((1f + i * 1.6f) / sw, 0f, 0f, 0f));
                Graphics.Blit(a, b, material, 2);
                material.SetVector("_Step", new Vector4(0f, (1f + i * 1.6f) / sh, 0f, 0f));
                Graphics.Blit(b, a, material, 2);
            }
            material.SetTexture("_Soft", a);
            material.SetVectorArray("_Holes", Holes);
            material.SetVector("_Out", new Vector4(wide, w, QualitySettings.activeColorSpace == ColorSpace.Linear ? 1f : 0f, Dark));
            Graphics.Blit(Film, destination, material, 3);
            RenderTexture.ReleaseTemporary(a); RenderTexture.ReleaseTemporary(b);
        }

        static RenderTexture Soft(int w, int h)
        {
            var t = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            t.filterMode = FilterMode.Bilinear; t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (sky != null) { sky.Release(); Destroy(sky); }
        }
    }
}
