using Sumo.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sumo
{
    /// <summary>
    /// The bout as it is seen, on every machine, from nothing but a SumoState. There are no objects in the scene for it: one camera, the
    /// same for both players, that prints the picture itself (SumoLens).
    /// </summary>
    public sealed class SumoView
    {
        static readonly int bones = Shader.PropertyToID("_Bones"), whose = Shader.PropertyToID("_Who");
        const int Bones = 72; // as many rows as in the shader, always: a block keeps the length it had first

        public readonly SumoFigure[] Figures = { new SumoFigure(0), new SumoFigure(1) };
        public readonly SumoMarks Marks = new SumoMarks();
        public readonly SumoEye Eye = new SumoEye();
        public float Clock { get; private set; }

        readonly SumoLens lens;
        readonly MaterialPropertyBlock[] men = { new MaterialPropertyBlock(), new MaterialPropertyBlock() };
        readonly MaterialPropertyBlock ring = new MaterialPropertyBlock(), still = new MaterialPropertyBlock(), floats = new MaterialPropertyBlock(), rice = new MaterialPropertyBlock();
        readonly Vector4[] rows = new Vector4[Bones], lamps = new Vector4[SumoScene.Lamps], feet = new Vector4[2], guard = new Vector4[2], own = new Vector4[2];
        Vector4 round;
        SumoState state;
        int heard = -1;
        float riceSize;

        public SumoView(Transform parent)
        {
            SumoLook.Prepare();
            ring.SetVector(whose, new Vector4(0.5f, 0f, 1f, 0f));
            still.SetVector(whose, new Vector4(0.6f, 0f, 0f, 0f));
            floats.SetVector(whose, new Vector4(0.72f, 0f, 0f, 0f));
            rice.SetVector(whose, new Vector4(0.9f, 0f, 1f, 0f));
            for (int i = 0; i < 2; i++) { Color c = SumoMarks.Players[i]; own[i] = new Vector4(c.r, c.g, c.b, 1f); }
            Clock = Random.Range(0f, 40f); // the boats aren't always in the same place
            lens = SumoLens.New(parent, this);
        }

        /// <summary>dt: in the game's seconds, which slow motion makes longer.</summary>
        public void Update(SumoState s, float dt)
        {
            float real = Time.timeScale > 0f ? Mathf.Min(0.1f, Time.unscaledDeltaTime) : 0f;
            bool first = state == null;
            state = s;
            Clock += dt;

            if (heard < 0 || heard > s.Count) heard = s.Count; // whoever comes in later hasn't missed anything
            for (heard = Mathf.Max(heard, s.Count - SumoState.Kept); heard < s.Count; heard++)
            {
                var e = s.Moments[heard % SumoState.Kept];
                Marks.Happen(s, e);
                Eye.Happen(e);
                foreach (var f in Figures) f.Happen(e);
            }

            for (int i = 0; i < 2; i++)
            {
                var f = Figures[i];
                f.Set(s, dt);
                if (f.Stamped) Marks.Stamp(f.Feet);
                f.Rows.CopyTo(rows, 0);
                men[i].SetVectorArray(bones, rows);
                men[i].SetVector(whose, new Vector4(0.1f + 0.2f * i, f.Strain, 1f, 0f));
                feet[i] = SumoScene.Feet(s, i); guard[i] = SumoScene.Guard(s, i);
            }
            SumoScene.Rows(Clock, rows);
            floats.SetVectorArray(bones, rows);
            riceSize = s.Rice ? Mathf.MoveTowards(riceSize, 1f, dt * 5f) : 0f;
            SumoScene.Rice(s, Clock, riceSize, rows);
            rice.SetVectorArray(bones, rows);
            SumoScene.Shine(Clock, lamps);
            round = SumoScene.Ring(s, Clock);
            Marks.Tick(s, Figures, Clock, dt);
            for (int k = first ? 200 : 1; k > 0; k--) Eye.Tick(s, lens.Aspect, first ? 0.016f : dt, first ? 0.016f : real);
        }

        internal void Fill() => Marks.Fill(state, Figures, Eye, Clock);
        internal bool Ready => state != null;

        internal void Say(CommandBuffer to)
        {
            to.SetGlobalVector("_SumoRing", round);
            to.SetGlobalVectorArray("_SumoLamps", lamps);
            to.SetGlobalVectorArray("_SumoFeet", feet);
            to.SetGlobalVectorArray("_SumoGuard", guard);
            to.SetGlobalVectorArray("_SumoOwn", own);
        }

        static void Draw(CommandBuffer to, SumoLook.Part part, int pass, MaterialPropertyBlock block) => to.DrawMesh(SumoLook.Shape(part), Matrix4x4.identity, SumoLook.Solid, 0, pass, block);

        /// <summary>What the moon sees, as far as it throws a shadow: the two, the rice ball and the ring.</summary>
        internal void Shade(CommandBuffer to)
        {
            for (int i = 0; i < 2; i++) Draw(to, (SumoLook.Part)i, 3, men[i]);
            if (riceSize > 0f) Draw(to, SumoLook.Part.Rice, 3, rice);
            Draw(to, SumoLook.Part.Ring, 4, ring);
        }

        internal void Things(CommandBuffer to)
        {
            for (int i = 0; i < 2; i++) Draw(to, (SumoLook.Part)i, 0, men[i]);
            if (riceSize > 0f) Draw(to, SumoLook.Part.Rice, 0, rice);
            Draw(to, SumoLook.Part.Ring, 2, ring);
            Draw(to, SumoLook.Part.Still, 1, still);
            Draw(to, SumoLook.Part.Floats, 0, floats);
        }
    }

    /// <summary>
    /// The camera. It keeps the place on the screen, and fills it with a print: the shadows first, then everything in flat ink and twice as
    /// big (SumoSolid), the lake and the outlines (SumoPaint), what flies about (SumoMarks), and at last the paper.
    /// </summary>
    public sealed class SumoLens : MonoBehaviour
    {
        const int Dark = 2048;

        SumoView view;
        Camera cam;
        CommandBuffer first, then;
        Mesh strokes;

        public float Aspect => cam.aspect;

        public static SumoLens New(Transform parent, SumoView view)
        {
            var go = new GameObject("Eye");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = SumoHud.Paper;
            c.cullingMask = 0;
            c.allowHDR = c.allowMSAA = false;
            var l = go.AddComponent<SumoLens>();
            l.view = view; l.cam = c;
            l.strokes = new Mesh { name = "Strokes", hideFlags = HideFlags.HideAndDontSave };
            l.strokes.MarkDynamic();
            return l;
        }

        void OnDestroy()
        {
            first?.Release(); then?.Release();
            if (strokes != null) Destroy(strokes);
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (!view.Ready) { Graphics.Blit(source, destination); return; }
            // Twice as big makes smooth lines. On a very big screen they are small enough as they are
            int w = source.width, h = source.height;
            float more = h <= 1200 ? 2f : h <= 1600 ? 1.5f : 1f;
            int wide = Mathf.RoundToInt(w * more), high = Mathf.RoundToInt(h * more);
            var shade = RenderTexture.GetTemporary(Dark, Dark, 24, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear);
            var drawn = RenderTexture.GetTemporary(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var shape = RenderTexture.GetTemporary(wide, high, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            var picture = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            shade.filterMode = shape.filterMode = FilterMode.Point; // how far away something is can't be mixed
            drawn.filterMode = picture.filterMode = FilterMode.Bilinear;
            shade.wrapMode = drawn.wrapMode = shape.wrapMode = picture.wrapMode = TextureWrapMode.Clamp;

            var eye = view.Eye;
            Matrix4x4 look = eye.View;
            if (first == null) { first = new CommandBuffer { name = "Sumo Ring" }; then = new CommandBuffer { name = "Sumo Ring, strokes" }; }
            first.Clear();
            first.SetGlobalVector("_SumoEye", eye.At);
            first.SetGlobalVector("_SumoAhead", eye.Ahead);
            first.SetGlobalMatrix("_SumoLook", look);
            first.SetGlobalVector("_SumoSize", new Vector4(w, h, h / 720f, more));
            first.SetGlobalFloat("_SumoTime", view.Clock);
            first.SetGlobalTexture("_SumoNoise", SumoLook.Noise);
            first.SetGlobalVector("_SumoMoon", SumoMoon.Way);
            first.SetGlobalMatrix("_SumoMap", SumoMoon.ToMap);
            first.SetGlobalMatrix("_SumoMoonPicture", GL.GetGPUProjectionMatrix(SumoMoon.Projection, true) * SumoMoon.View);
            view.Say(first);
            first.SetRenderTarget(shade);
            first.ClearRenderTarget(true, true, new Color(99f, 99f, 99f, 99f));
            view.Shade(first);

            first.SetGlobalTexture("_SumoShade", shade);
            first.SetGlobalMatrix("_SumoPicture", GL.GetGPUProjectionMatrix(eye.Projection, true) * look);
            first.SetRenderTarget(new RenderTargetIdentifier[] { drawn.colorBuffer, shape.colorBuffer }, drawn.depthBuffer);
            first.ClearRenderTarget(true, true, Color.clear);
            view.Things(first);
            Graphics.ExecuteCommandBuffer(first);

            var paint = SumoLook.Paint;
            paint.SetTexture("_SumoDrawn", drawn);
            paint.SetTexture("_SumoShape", shape);
            paint.SetVector("_SumoRight", eye.Right * eye.Wide);
            paint.SetVector("_SumoUp", eye.Up * eye.High);
            paint.SetVectorArray("_SumoRipples", view.Marks.Ripples);
            Graphics.Blit(source, picture, paint, 0);

            view.Fill();
            var m = view.Marks;
            if (m.Triangles.Count > 0)
            {
                strokes.Clear();
                strokes.SetVertices(m.At); strokes.SetColors(m.Colors); strokes.SetUVs(0, m.Spot); strokes.SetUVs(1, m.More); strokes.SetTriangles(m.Triangles, 0);
                then.Clear();
                then.SetGlobalMatrix("_SumoPlain", eye.Projection * look);
                then.SetGlobalTexture("_SumoShape", shape);
                then.SetRenderTarget(picture);
                then.DrawMesh(strokes, Matrix4x4.identity, SumoLook.Marks, 0, 0);
                Graphics.ExecuteCommandBuffer(then);
            }
            Graphics.Blit(picture, destination, paint, 1);

            RenderTexture.ReleaseTemporary(shade); RenderTexture.ReleaseTemporary(drawn);
            RenderTexture.ReleaseTemporary(shape); RenderTexture.ReleaseTemporary(picture);
        }
    }
}
