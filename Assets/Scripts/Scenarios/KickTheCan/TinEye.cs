using UnityEngine;

namespace Tin
{
    /// <summary>
    /// What films it: a camera that sees the street with a far too large field of view, on a film a little larger than the screen, and another one that has
    /// TinPage.shader bend that round and make a photograph of it. The small ones that the two of them hold work the same way, and end up in a corner of that picture.
    /// </summary>
    public sealed class TinEye
    {
        readonly Transform parent;
        readonly TinReel world;
        readonly TinReel[] held = new TinReel[2];
        readonly Camera shown;
        readonly TinPage page;

        /// <summary>Sees the street.</summary>
        public Camera World => world.Camera;
        public Seen Seen;
        public float Wide => Mathf.Max(0.5f, shown.aspect);

        public TinEye(Transform parent)
        {
            this.parent = parent;
            world = new TinReel(parent, "Camera (street)", -10);

            shown = Make.Cam(parent, "Camera", Color.black);
            Object.Destroy(shown.GetComponent<PostFx>()); // this has a look of its own
            shown.allowHDR = shown.allowMSAA = false;
            shown.cullingMask = 0;
            shown.rect = new Rect(0f, 0f, 1f, 1f);
            page = shown.gameObject.AddComponent<TinPage>();
            page.Small = new Vector4(0f, TinLens.HeldPer, TinLens.HeldWide, TinLens.Half(TinLens.HeldWide, TinLens.HeldPer));
        }

        /// <summary>The small camera somebody at this machine holds. It isn't there until it's asked for.</summary>
        public Camera Held(int p) => (held[p] ??= new TinReel(parent, p == 0 ? "Camera (Red's)" : "Camera (Blue's)", -12 + p)).Camera;

        /// <summary>Once every picture. thumbs: from the left and the right, and whose. open: how much of the picture there is, 0 to 1.</summary>
        public void Look(in Seen seen, float now, float wild, float jolt, float open, Vector4 thumbs)
        {
            int w = Mathf.Max(1, shown.pixelWidth), h = Mathf.Max(1, shown.pixelHeight);
            // What's in the middle gets the fewest points: that takes a larger film, as long as it isn't absurd
            float over = Mathf.Clamp(2160f / h, 1f, 1.4f);
            world.Shoot(seen, TinLens.Half(seen.Wide), Mathf.RoundToInt(w * over), Mathf.RoundToInt(h * over), now);
            Seen = seen;
            page.Film = world.Film;
            page.Lens = new Vector4(0f, TinLens.Per(seen.Wide), seen.Wide, TinLens.Half(seen.Wide));
            page.Tape = new Vector4(now, wild, jolt, open);
            page.Thumbs = thumbs;
        }

        /// <summary>The same for the small one in somebody's hand. open: 0 puts it away.</summary>
        public void Hold(int p, in Seen seen, float now, float open)
        {
            var camera = Held(p);
            camera.enabled = open > 0f;
            var at = TinLens.Inset(Wide, p);
            if (camera.enabled)
            {
                int high = Mathf.Clamp(Mathf.RoundToInt(at.w * shown.pixelHeight * 1.8f), 64, 1080);
                held[p].Shoot(seen, page.Small.w, Mathf.RoundToInt(high * TinLens.HeldWide), high, now);
                page.Small.x = 1f / high;
            }
            // It opens like a television
            at.w *= Mathf.Clamp01(open);
            page.Held[p] = held[p].Film;
            page.Insets[p] = at;
        }

        public void Free()
        {
            world.Free();
            foreach (var h in held) h?.Free();
        }
    }

    /// <summary>One camera on the street, and the film in it.</summary>
    sealed class TinReel
    {
        public readonly Camera Camera;
        public RenderTexture Film;
        readonly TinGlass glass;

        public TinReel(Transform parent, string name, int depth)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Camera = go.AddComponent<Camera>();
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = new Color(0f, 0f, 0f, 1f);
            Camera.allowHDR = false; Camera.allowMSAA = true;
            Camera.renderingPath = RenderingPath.Forward;
            Camera.nearClipPlane = 0.05f; Camera.farClipPlane = 260f;
            Camera.cullingMask = 1;
            Camera.depth = depth;
            glass = go.AddComponent<TinGlass>();
        }

        /// <summary>half: half the height of what it sees, one step ahead. w, h: how many points the film has.</summary>
        public void Shoot(in Seen seen, float half, int w, int h, float now)
        {
            if (Film == null || Film.width != w || Film.height != h)
            {
                Free();
                Film = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "Tin film", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, antiAliasing = 4, useMipMap = false };
            }
            Camera.targetTexture = Film;
            Camera.aspect = seen.Wide;
            Camera.fieldOfView = 2f * Mathf.Atan(half) * Mathf.Rad2Deg;
            Camera.transform.SetPositionAndRotation(seen.Eye, seen.Turn);
            glass.Now = now;
        }

        public void Free()
        {
            if (Film == null) return;
            if (Camera != null) Camera.targetTexture = null;
            Film.Release();
            Object.Destroy(Film);
            Film = null;
        }
    }

    /// <summary>Tells the shaders where the lamp is, right before the street is drawn.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class TinGlass : MonoBehaviour
    {
        static readonly int sun = Shader.PropertyToID("_TinSun");
        /// <summary>FROM in Art/KickTheCan/street.py is the same.</summary>
        static readonly Vector3 from = new Vector3(-0.50f, 0.86f, 0.62f).normalized;
        public float Now;

        void OnPreRender() => Shader.SetGlobalVector(sun, new Vector4(from.x, from.y, from.z, Now));
    }

    /// <summary>Makes a photograph of what that saw (Resources/KickTheCan/TinPage.shader).</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class TinPage : MonoBehaviour
    {
        static readonly int lens = Shader.PropertyToID("_Lens"), tape = Shader.PropertyToID("_Tape"), thumbs = Shader.PropertyToID("_Thumbs"), small = Shader.PropertyToID("_Small");
        static readonly int[] held = { Shader.PropertyToID("_HeldA"), Shader.PropertyToID("_HeldB") }, insets = { Shader.PropertyToID("_InsetA"), Shader.PropertyToID("_InsetB") };
        public RenderTexture Film;
        public Vector4 Lens, Tape, Thumbs, Small;
        /// <summary>What the small ones saw, and where that goes: see TinLens.Inset.</summary>
        public readonly RenderTexture[] Held = new RenderTexture[2];
        public readonly Vector4[] Insets = new Vector4[2];
        Material material;

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (Film == null) { Graphics.Blit(source, destination); return; }
            if (material == null) material = new Material(TinStage.Get("TinPage")) { hideFlags = HideFlags.DontSave };
            material.SetVector(lens, Lens);
            material.SetVector(tape, Tape);
            material.SetVector(thumbs, Thumbs);
            material.SetVector(small, Small);
            for (int p = 0; p < 2; p++)
            {
                if (Held[p] != null) material.SetTexture(held[p], Held[p]);
                material.SetVector(insets[p], Held[p] != null ? Insets[p] : Vector4.zero);
            }
            Graphics.Blit(Film, destination, material);
        }

        void OnDestroy() { if (material != null) Destroy(material); }
    }
}
