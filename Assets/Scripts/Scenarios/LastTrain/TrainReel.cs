using UnityEngine;

namespace Train
{
    /// <summary>
    /// One picture on the screen, and what it takes: a camera that sees the train, up to twice as large as it's shown, as light and
    /// inks (Resources/LastTrain/TrainSolid), and another one that has TrainPage print that.
    /// </summary>
    public sealed class TrainReel
    {
        /// <summary>Sees the train.</summary>
        public readonly Camera World;
        readonly Camera shown;
        readonly TrainPage page;
        RenderTexture film;

        /// <summary>How wide the picture is for its height.</summary>
        public float Wide => shown.aspect;

        public TrainReel(Transform parent, string name, int depth)
        {
            var go = new GameObject(name + " (inks)");
            go.transform.SetParent(parent, false);
            World = go.AddComponent<Camera>();
            World.clearFlags = CameraClearFlags.SolidColor;
            World.backgroundColor = Color.clear; // the sky
            World.allowHDR = World.allowMSAA = false; // inks can't be mixed
            World.renderingPath = RenderingPath.Forward;
            World.nearClipPlane = 0.12f; World.farClipPlane = 2300f;
            World.cullingMask = 1;
            World.depth = depth - 10;
            World.enabled = false;

            shown = Make.Cam(parent, name, Color.black);
            Object.Destroy(shown.GetComponent<PostFx>()); // this has a look of its own
            shown.allowHDR = shown.allowMSAA = false;
            shown.cullingMask = 0;
            shown.depth = depth;
            shown.enabled = false;
            page = shown.gameObject.AddComponent<TrainPage>();
            page.World = World;
        }

        /// <summary>What's done to it after that: only in the intro.</summary>
        public TrainCut Cut { set => page.Cut = value; }

        /// <summary>Puts it there. Null: nowhere.</summary>
        public void Show(Rect? part)
        {
            shown.enabled = World.enabled = part.HasValue;
            if (!part.HasValue) return;
            shown.rect = part.Value;
            // As large as it can be drawn without that being absurd
            int w = Mathf.Max(1, shown.pixelWidth), h = Mathf.Max(1, shown.pixelHeight);
            float over = Mathf.Clamp(2160f / h, 1f, 2f);
            int fw = Mathf.RoundToInt(w * over), fh = Mathf.RoundToInt(h * over);
            if (film == null || film.width != fw || film.height != fh)
            {
                Free();
                film = new RenderTexture(fw, fh, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "Train film", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, antiAliasing = 1, useMipMap = false };
            }
            World.targetTexture = film;
            page.Film = film;
            page.Over = over;
        }

        /// <summary>low: where the sun goes down.</summary>
        public void Point(Vector3 at, Vector3 look, float fov, Vector3 low, float time)
        {
            World.transform.localPosition = at;
            World.transform.localRotation = Quaternion.LookRotation(look - at, Vector3.up);
            World.fieldOfView = fov;
            World.aspect = shown.aspect;
            page.Low = low;
            page.Now = time;
        }

        public void Free()
        {
            if (film == null) return;
            if (World != null) World.targetTexture = null;
            film.Release();
            Object.Destroy(film);
            film = null;
        }
    }

    /// <summary>Prints what that saw (Resources/LastTrain/TrainPage.shader).</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class TrainPage : MonoBehaviour
    {
        static readonly int inks = Shader.PropertyToID("_Inks"), page = Shader.PropertyToID("_Page"), low = Shader.PropertyToID("_Low"),
            ahead = Shader.PropertyToID("_Ahead"), aside = Shader.PropertyToID("_Aside"), above = Shader.PropertyToID("_Above");
        public Camera World;
        public RenderTexture Film;
        public float Over = 1f, Now;
        public Vector3 Low = Vector3.forward;
        public TrainCut Cut;
        Material material;
        Texture2D table;

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (Film == null) { Graphics.Blit(source, destination); return; }
            if (material == null)
            {
                table = new Texture2D(4, TrainInk.Rows, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                table.LoadRawTextureData(TrainInk.Bytes());
                table.Apply();
                material = new Material(TrainLook.Get("TrainPage")) { hideFlags = HideFlags.DontSave };
                material.SetTexture(inks, table);
            }
            var eye = World.transform;
            float tall = Mathf.Tan(World.fieldOfView * 0.5f * Mathf.Deg2Rad);
            // Lines, crayon and the paper's edge are as large on every screen.
            material.SetVector(page, new Vector4(Mathf.Max(1, Screen.height) * Over / 1080f, Over, Now, 0f));
            material.SetVector(ahead, (Vector4)eye.forward);
            material.SetVector(aside, (Vector4)(eye.right * (tall * World.aspect)));
            material.SetVector(above, (Vector4)(eye.up * tall));
            material.SetVector(low, new Vector4(Low.x, Low.y, Low.z, tall * 2f));
            if (Cut == null || !Cut.Busy) { Graphics.Blit(Film, destination, material); return; }
            var printed = RenderTexture.GetTemporary(Mathf.RoundToInt(Film.width / Over), Mathf.RoundToInt(Film.height / Over), 0, RenderTextureFormat.ARGB32);
            printed.wrapMode = TextureWrapMode.Clamp; printed.filterMode = FilterMode.Bilinear;
            Graphics.Blit(Film, printed, material);
            Cut.Finish(printed, Film, destination);
            RenderTexture.ReleaseTemporary(printed);
        }

        void OnDestroy() { if (material != null) Destroy(material); if (table != null) Destroy(table); }
    }
}
