using Spy.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Spy
{
    /// <summary>
    /// The island on the screen. There are no objects in the scene for it: each player's eye draws the meshes itself, first as amounts
    /// of ink (SpyInk.shader) at twice the size, and then prints that (SpyPrint.shader).
    /// </summary>
    public sealed class SpyView
    {
        const float Pop = 0.9f; // how long something found jumps for

        readonly SpyEye[] eyes = new SpyEye[2];
        readonly float[] since = new float[Rules.Around]; // found that long ago
        readonly int[] whose = new int[Rules.Around];
        readonly MaterialPropertyBlock[] stamps = new MaterialPropertyBlock[3];
        SpyModel model;
        Hunt hunt;

        public SpyView(Transform parent)
        {
            for (int i = 0; i < 3; i++)
            {
                stamps[i] = new MaterialPropertyBlock();
                stamps[i].SetVector("_Stamp", i == 0 ? Vector4.zero : new Vector4(SpyLook.Players[i - 1].r, SpyLook.Players[i - 1].g, SpyLook.Players[i - 1].b, 1f)); // as they are, whatever the colour space
            }
            for (int p = 0; p < 2; p++) eyes[p] = SpyEye.New(parent, p, this);
        }

        public bool Ready => model != null && model.Ready;

        public void Reset(Hunt h)
        {
            if (hunt == h) return;
            model?.Destroy();
            hunt = h;
            model = new SpyModel(h);
            for (int i = 0; i < since.Length; i++) { since[i] = 99f; whose[i] = -1; }
        }

        public void Destroy() => model?.Destroy();

        /// <summary>Somebody has found it just now.</summary>
        public void Found(int placed) => since[placed] = 0f;

        public void Tick(Lens[] lenses, float dt)
        {
            if (model == null) return;
            model.Collect();
            for (int i = 0; i < since.Length; i++) since[i] += dt;
            for (int e = 0; e < hunt.List.Length; e++) whose[hunt.List[e]] = hunt.Owner[e];
            for (int p = 0; p < 2; p++) eyes[p].Lens = lenses[p];
        }

        /// <summary>It jumps, turns right round, and lands.</summary>
        Matrix4x4 Where(int i)
        {
            float k = Mathf.Clamp01(since[i] / Pop), hop = Mathf.Sin(k * Mathf.PI), size = 1f + 0.55f * hop + (whose[i] >= 0 ? 0.12f : 0f);
            float ease = 1f - (1f - k) * (1f - k);
            return Matrix4x4.TRS(hunt.At(i) + Vector3.up * (hop * 0.9f), Quaternion.Euler(0f, hunt.All[i].Yaw + 360f * ease, 0f), Vector3.one * size);
        }

        /// <summary>Everything, into the two pictures it is printed from.</summary>
        public void Draw(CommandBuffer to, Lens lens)
        {
            var ink = SpyLook.InkMaterial;
            to.SetGlobalMatrix("_SpyView", lens.View);
            to.SetGlobalMatrix("_SpyPicture", GL.GetGPUProjectionMatrix(lens.Projection, true) * lens.View);
            to.SetGlobalMatrix("_SpyMap", Sun.ToMap);
            to.SetGlobalVector("_SpyWay", new Vector4(Sun.Way.x, Sun.Way.y, Sun.Way.z, 1f));
            to.SetGlobalTexture("_SpySun", model.Shadows);
            to.DrawMesh(model.Island, Matrix4x4.identity, ink, 0, 0, stamps[0]);
            for (int i = 0; i < whose.Length; i++) to.DrawMesh(model.Thing(i), Where(i), ink, 0, 0, stamps[whose[i] + 1]);
        }
    }

    /// <summary>The camera of one player: it only keeps the place on the screen, and fills it with the print.</summary>
    public sealed class SpyEye : MonoBehaviour
    {
        SpyView view;
        Camera cam;
        CommandBuffer work;
        public Lens Lens;

        public static SpyEye New(Transform parent, int player, SpyView view)
        {
            var go = new GameObject("Eye " + (player + 1));
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = SpyLook.Paper;
            c.cullingMask = 0;
            c.allowHDR = c.allowMSAA = false;
            go.AddComponent<PlayerView>().Player = player;
            var e = go.AddComponent<SpyEye>();
            e.view = view; e.cam = c;
            return e;
        }

        void OnDestroy() => work?.Release();

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (Lens == null || !view.Ready) { Graphics.Blit(source, destination); return; }
            // Twice as big makes smooth lines. On a very big screen they are small enough as they are
            int w = source.width, h = source.height;
            float more = h <= 1200 ? 2f : h <= 1600 ? 1.5f : 1f;
            int wide = Mathf.RoundToInt(w * more), high = Mathf.RoundToInt(h * more);
            var inks = RenderTexture.GetTemporary(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var shape = RenderTexture.GetTemporary(wide, high, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            inks.filterMode = shape.filterMode = FilterMode.Bilinear;
            inks.wrapMode = shape.wrapMode = TextureWrapMode.Clamp;

            if (work == null) work = new CommandBuffer { name = "Eye Spy" };
            work.Clear();
            work.SetRenderTarget(new RenderTargetIdentifier[] { inks.colorBuffer, shape.colorBuffer }, inks.depthBuffer);
            work.ClearRenderTarget(true, true, Color.clear);
            view.Draw(work, Lens);
            Graphics.ExecuteCommandBuffer(work);

            var print = SpyLook.PrintMaterial;
            print.SetTexture("_SpyInks", inks);
            print.SetTexture("_SpyShape", shape);
            print.SetVector("_SpySize", new Vector4(w, h, h / 1080f, 0.85f + 0.25f * Mathf.Min(2f, Lens.Zoom - 1f)));
            Graphics.Blit(source, destination, print);
            RenderTexture.ReleaseTemporary(inks);
            RenderTexture.ReleaseTemporary(shape);
        }
    }
}
