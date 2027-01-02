using HalfPipe.Sim;
using UnityEngine;

namespace HalfPipe
{
    /// <summary>
    /// What films it: a camera behind a bike that puts the world onto a film, twice as fine as the screen where that isn't too much, and
    /// another one that has HalfFilm make the picture of that. On the film are the numbers a screen shows, whatever colour space the project
    /// has, and in its alpha what glows. That way it looks the same everywhere, and the same as the pictures it comes from.
    /// </summary>
    public sealed class HalfEye
    {
        public readonly Camera World;
        public readonly HalfPicture Picture;
        readonly Camera shown;
        readonly Transform sky;
        RenderTexture film;
        /// <summary>How far round the camera is, and how far the picture opens.</summary>
        public float Roll, Fov = 62f;
        float shake, clock, slow, fine = 2f;

        public HalfEye(Transform parent, Material air)
        {
            var go = new GameObject("Camera (race)");
            go.transform.SetParent(parent, false);
            World = go.AddComponent<Camera>();
            World.clearFlags = CameraClearFlags.SolidColor;
            World.backgroundColor = new Color(0f, 0f, 0f, 0f);
            World.allowHDR = false;
            World.renderingPath = RenderingPath.Forward;
            World.nearClipPlane = 0.3f; World.farClipPlane = 2000f;
            World.cullingMask = 1;
            World.depth = -10;

            var heap = new HalfHeap();
            var k = new Vector4(0f, 0f, 0f, (float)Kind.Sky);
            heap.Flat(new Vector3(-1f, -1f, 1f), new Vector3(-1f, 1f, 1f), new Vector3(1f, 1f, 1f), new Vector3(1f, -1f, 1f), k);
            sky = HalfLook.Thing(go.transform, "Sky", heap.Into(null, true), air).transform;

            shown = Make.Cam(parent, "Camera", Color.black);
            Object.Destroy(shown.GetComponent<PostFx>()); // this has a look of its own
            shown.allowHDR = shown.allowMSAA = false;
            shown.cullingMask = 0;
            Picture = shown.gameObject.AddComponent<HalfPicture>();
        }

        public void Shake(float much) => shake = Mathf.Max(shake, much);
        /// <summary>Straight behind it at once.</summary>
        public void Behind(float s, float a) { Roll = Track.Wrap(a * Mathf.Lerp(0.62f, 1f, Track.Tunnel(s))); shake = 0f; }

        /// <summary>Behind a bike that is there and this fast. zero: what is the middle of the world just now.</summary>
        public void Follow(float s, float a, float v, Vector3 zero, float dt)
        {
            const float r = Track.R;
            float shut = Track.Tunnel(s), f = Mathf.Min(1.12f, v / Rules.Top);
            clock += dt;
            // It comes up the wall behind you, but not as far as you do. In a tunnel it goes all the way round
            Roll = Track.Wrap(Roll + Track.Wrap(a * Mathf.Lerp(0.62f, 1f, shut) - Roll) * Mathf.Min(1f, dt * 7f));
            Fov += (60f + 34.1f * Mathf.Pow(f, 1.65f) + 12f * shut - Fov) * (dt > 0f ? Mathf.Min(1f, dt * 4f) : 1f);
            float back = Mathf.Lerp(11.5f, 12f, shut), high = Mathf.Lerp(4.6f, 6.2f, shut), look = Mathf.Lerp(3.4f, 5.6f, shut);

            Vector3 up = Track.Inward(s - back, Roll), from = Track.Point(s - back, Roll, r - high), to = Track.Point(s + 22f, Roll + Track.Wrap(a - Roll) * 0.3f, r - look);
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.8f);
            float much = shake * shake * 0.5f + 0.035f * Mathf.Max(0f, f - 0.7f);
            from += up * (Mathf.Sin(clock * 71f) * much) + Vector3.Cross(up, to - from).normalized * (Mathf.Sin(clock * 57f) * much);
            World.transform.localPosition = from - zero;
            World.transform.localRotation = Quaternion.LookRotation(to - from, up);
            World.fieldOfView = Fov;
            Film(dt);
            float t = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * 1950f;
            sky.localScale = new Vector3(t * World.aspect * 1.02f, t * 1.02f, 1950f);
        }

        void Film(float dt)
        {
            // Too much for this computer? Then coarser
            if (dt > 0f) slow = Mathf.Clamp(slow + (Time.unscaledDeltaTime > 1f / 42f ? Time.unscaledDeltaTime : -Time.unscaledDeltaTime * 0.5f), 0f, 2.5f);
            if (slow >= 2.5f && fine > 1f) { fine -= 0.5f; slow = 0f; }
            int w = Mathf.Max(1, shown.pixelWidth), h = Mathf.Max(1, shown.pixelHeight);
            float over = Mathf.Min(fine, Mathf.Clamp(2160f / h, 1f, 2f));
            int fw = Mathf.RoundToInt(w * over), fh = Mathf.RoundToInt(h * over);
            if (film == null || film.width != fw || film.height != fh)
            {
                Drop();
                film = new RenderTexture(fw, fh, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "Half Light film", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, antiAliasing = over > 1.9f ? 1 : 4, useMipMap = false };
            }
            World.allowMSAA = film.antiAliasing > 1;
            World.targetTexture = film;
            World.aspect = Mathf.Max(0.5f, (float)w / h);
            Picture.Film = film;
        }

        /// <summary>Where something is in the picture: 0 to 1, from the bottom left. z: how far away.</summary>
        public Vector3 Seen(Vector3 at) => World.WorldToViewportPoint(at);

        void Drop()
        {
            if (film == null) return;
            if (World != null) World.targetTexture = null;
            film.Release();
            Object.Destroy(film);
            film = null;
        }

        public void Free() => Drop();
    }

    /// <summary>Makes the picture of what that saw (Resources/HalfLight/HalfFilm.shader).</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class HalfPicture : MonoBehaviour
    {
        public RenderTexture Film;
        /// <summary>How white it all is, 0 to 1.</summary>
        public float White;
        Material material;
        static readonly string[] names = { "_B0", "_B1", "_B2", "_B3", "_B4" };
        readonly RenderTexture[] soft = new RenderTexture[5];

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (Film == null) { Graphics.Blit(source, destination); return; }
            if (material == null)
            {
                material = HalfLook.Get("HalfFilm");
                material.SetVectorArray("_HalfC", HalfLook.Light);
            }
            int w = source.width, h = source.height;
            RenderTexture from = Film;
            for (int i = 0; i < 5; i++)
            {
                int tw = Mathf.Max(1, w >> i + 1), th = Mathf.Max(1, h >> i + 1);
                var across = Soft(tw, th);
                soft[i] = Soft(tw, th);
                for (int twice = 0; twice < 2; twice++)
                {
                    material.SetVector("_Step", new Vector4(1f / tw, 0f, 0f, 0f));
                    Graphics.Blit(from, across, material, from == Film ? 0 : 1);
                    material.SetVector("_Step", new Vector4(0f, 1f / th, 0f, 0f));
                    Graphics.Blit(across, soft[i], material, 1);
                    from = soft[i];
                }
                RenderTexture.ReleaseTemporary(across);
            }
            for (int i = 0; i < 5; i++) material.SetTexture(names[i], soft[i]);
            material.SetVector("_Out", new Vector4(1f / w, 1f / h, QualitySettings.activeColorSpace == ColorSpace.Linear ? 1f : 0f, White));
            Graphics.Blit(Film, destination, material, 2);
            for (int i = 0; i < 5; i++) RenderTexture.ReleaseTemporary(soft[i]);
        }

        static RenderTexture Soft(int w, int h)
        {
            var t = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            t.filterMode = FilterMode.Bilinear; t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        void OnDestroy() { if (material != null) Destroy(material); }
    }
}
