using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bmx
{
    /// <summary>What it is, to the page. Pen: nothing but lines, like the crowd. The last two are what the riders draw behind them.</summary>
    public enum Ink { Paper, Park, Town, Pen, Red, Blue, Gold, RedLine, BlueLine, Count }

    /// <summary>Everything there is to see. No renderers: each player's page (BmxPage) draws it, and so does the sun, for the shadows.</summary>
    public sealed class BmxStage
    {
        sealed class Thing { public Transform At; public Mesh Shape; public Ink Ink; public bool Moves, Casts; }

        /// <summary>A little thing that flies about for a moment.</summary>
        struct Bit { public Mesh Shape; public Ink Ink; public Vector3 At, Way, Axis; public float Turn, Whirl, Fall, Size, Grow, Age, Life; }

        const int Wide = 2048, Narrow = 1024, Most = 160;
        const float Reach = 44f, Deep = 90f;

        static readonly int whose = Shader.PropertyToID("_Whose"), see = Shader.PropertyToID("_BmxSee"), picture = Shader.PropertyToID("_BmxPicture"), map = Shader.PropertyToID("_BmxMap"),
            still = Shader.PropertyToID("_BmxStill"), moving = Shader.PropertyToID("_BmxMoving"), stillMap = Shader.PropertyToID("_BmxStillMap"), movingMap = Shader.PropertyToID("_BmxMovingMap"),
            sun = Shader.PropertyToID("_BmxSun"), gold = Shader.PropertyToID("_BmxGold");

        readonly List<Thing> things = new List<Thing>();
        readonly List<Bit> bits = new List<Bit>();
        readonly MaterialPropertyBlock[] marks = new MaterialPropertyBlock[(int)Ink.Count];
        RenderTexture parkMap, riderMap;
        bool parkDrawn;
        Matrix4x4 onPark, onRiders;
        int drawn = -1;

        /// <summary>Where the riders are, for their shadows.</summary>
        public Vector3 Middle;
        public float Around = 8f;
        /// <summary>Which spot is the gold one, and how gold.</summary>
        public Vector2 Gold = new Vector2(-1f, 0f);

        public BmxStage()
        {
            for (int i = 0; i < marks.Length; i++) { marks[i] = new MaterialPropertyBlock(); marks[i].SetFloat(whose, i); }
        }

        /// <summary>moves: it is somewhere else every time, so its shadow is too.</summary>
        public Transform Put(Transform parent, Mesh shape, Ink ink, string name, bool moves = false, bool casts = true)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            things.Add(new Thing { At = t, Shape = shape, Ink = ink, Moves = moves, Casts = casts });
            return t;
        }

        public void Throw(Mesh shape, Ink ink, Vector3 at, Vector3 way, float size, float life, float fall = 9f, float whirl = 300f, float grow = 0f)
        {
            if (bits.Count >= Most) bits.RemoveAt(0);
            bits.Add(new Bit { Shape = shape, Ink = ink, At = at, Way = way, Size = size, Life = life, Fall = fall, Whirl = whirl, Grow = grow, Axis = Random.onUnitSphere, Turn = Random.Range(0f, 360f) });
        }

        public void Update(float dt)
        {
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                if ((b.Age += dt) >= b.Life) { bits.RemoveAt(i); continue; }
                b.Way.y -= b.Fall * dt; b.At += b.Way * dt; b.Turn += b.Whirl * dt; b.Size += b.Grow * dt;
                bits[i] = b;
            }
        }

        /// <summary>Curls of dust always face you: from the side they are only a scribble.</summary>
        static Quaternion Turned(Bit b, Camera eye) => b.Shape == BmxBits.Puff ? eye.transform.rotation * Quaternion.AngleAxis(b.Turn, Vector3.forward) : Quaternion.AngleAxis(b.Turn, b.Axis);

        public void Clear() => bits.Clear();

        public void Free()
        {
            foreach (var t in new[] { parkMap, riderMap }) if (t != null) { t.Release(); Object.Destroy(t); }
            parkMap = riderMap = null;
        }

        // ---------------------------------------------------------------- the sun

        static RenderTexture Map(int size, string name) => new RenderTexture(size, size, 24, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, useMipMap = false };

        /// <summary>How the sun sees it, looking at `to`.</summary>
        static Matrix4x4 FromSun(Vector3 to)
        {
            Vector3 z = BmxLook.Sun, x = Vector3.Cross(Vector3.up, z).normalized, y = Vector3.Cross(z, x);
            var m = Matrix4x4.identity;
            m.SetRow(0, new Vector4(x.x, x.y, x.z, -Vector3.Dot(x, to)));
            m.SetRow(1, new Vector4(y.x, y.y, y.z, -Vector3.Dot(y, to)));
            m.SetRow(2, new Vector4(z.x, z.y, z.z, -Vector3.Dot(z, to)));
            return m;
        }

        /// <summary>From the world to a spot on that map: 0 to 1 each way, and 0 to 1 away from the sun.</summary>
        static Matrix4x4 OnMap(Matrix4x4 from, float half, float deep)
        {
            var m = Matrix4x4.identity;
            m.SetRow(0, from.GetRow(0) * (0.5f / half) + new Vector4(0f, 0f, 0f, 0.5f));
            m.SetRow(1, from.GetRow(1) * (0.5f / half) + new Vector4(0f, 0f, 0f, 0.5f));
            m.SetRow(2, from.GetRow(2) * (-0.5f / deep) + new Vector4(0f, 0f, 0f, 0.5f));
            return m;
        }

        Matrix4x4 Shadows(CommandBuffer to, RenderTexture into, Vector3 middle, float half, float deep, bool moves)
        {
            Matrix4x4 from = FromSun(middle), on = OnMap(from, half, deep);
            to.SetRenderTarget(into);
            to.ClearRenderTarget(true, true, Color.white);
            to.SetGlobalMatrix(picture, GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(-half, half, -half, half, -deep, deep), true) * from);
            to.SetGlobalMatrix(map, on);
            foreach (var t in things) if (t.Casts && t.Moves == moves && t.At != null && t.At.gameObject.activeInHierarchy) to.DrawMesh(t.Shape, t.At.localToWorldMatrix, BmxLook.Ink, 0, 1);
            return on;
        }

        // ---------------------------------------------------------------- the picture

        /// <summary>Everything, as this camera sees it, into the two pictures that the page is drawn from.</summary>
        public void Draw(CommandBuffer to, Camera eye, RenderTexture paint, RenderTexture shape)
        {
            if (parkMap == null) { parkMap = Map(Wide, "Bmx park shadows"); riderMap = Map(Narrow, "Bmx rider shadows"); }
            if (!parkMap.IsCreated()) parkDrawn = false; // lost with the graphics device
            if (!parkDrawn) { onPark = Shadows(to, parkMap, Vector3.zero, Reach, Deep, false); parkDrawn = true; }
            if (drawn != Time.frameCount) { drawn = Time.frameCount; onRiders = Shadows(to, riderMap, Middle, Around, 40f, true); }

            to.SetRenderTarget(new RenderTargetIdentifier[] { paint.colorBuffer, shape.colorBuffer }, paint.depthBuffer);
            to.ClearRenderTarget(true, true, Color.clear);
            to.SetGlobalMatrix(see, eye.worldToCameraMatrix);
            to.SetGlobalMatrix(picture, GL.GetGPUProjectionMatrix(eye.projectionMatrix, true) * eye.worldToCameraMatrix);
            to.SetGlobalMatrix(still, onPark);
            to.SetGlobalMatrix(moving, onRiders);
            to.SetGlobalTexture(stillMap, parkMap);
            to.SetGlobalTexture(movingMap, riderMap);
            to.SetGlobalVector(sun, BmxLook.Sun);
            to.SetGlobalVector(gold, Gold);
            foreach (var t in things) if (t.At != null && t.At.gameObject.activeInHierarchy) to.DrawMesh(t.Shape, t.At.localToWorldMatrix, BmxLook.Ink, 0, 0, marks[(int)t.Ink]);
            foreach (var b in bits)
            {
                float size = b.Size * Mathf.Clamp01((b.Life - b.Age) * 6f / b.Life);
                to.DrawMesh(b.Shape, Matrix4x4.TRS(b.At, Turned(b, eye), Vector3.one * Mathf.Max(0.001f, size)), BmxLook.Ink, 0, 0, marks[(int)b.Ink]);
            }
        }
    }

    /// <summary>On each player's camera, which sees nothing itself: has the page drawn, and fills its part of the screen with it.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class BmxPage : MonoBehaviour
    {
        const float Again = 8f; // so often a second it's all drawn anew

        static readonly int size = Shader.PropertyToID("_Size"), mood = Shader.PropertyToID("_Mood"), paintTex = Shader.PropertyToID("_BmxPaint"), shapeTex = Shader.PropertyToID("_BmxShape");
        public BmxStage Stage;
        /// <summary>0 to 1 each.</summary>
        public float Rush, Hurt;
        Camera cam;
        CommandBuffer work;

        void Awake() => cam = GetComponent<Camera>();
        void OnDestroy() => work?.Release();

        static RenderTexture Sheet(int w, int h, int depth, RenderTextureFormat format, FilterMode filter)
        {
            var t = RenderTexture.GetTemporary(w, h, depth, format, RenderTextureReadWrite.Linear);
            t.filterMode = filter; t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (Stage == null || BmxLook.Ink == null || BmxLook.Page == null) { Graphics.Blit(source, destination); return; }
            int w = source.width, h = source.height;
            // Whose it is and how far away can't be mixed with what's next to it, so there is no smoothing here
            RenderTexture paint = Sheet(w, h, 24, RenderTextureFormat.ARGB32, FilterMode.Point), shape = Sheet(w, h, 0, RenderTextureFormat.ARGBHalf, FilterMode.Point), sheet = Sheet(w, h, 0, RenderTextureFormat.ARGB32, FilterMode.Bilinear);
            if (work == null) work = new CommandBuffer { name = "Big Air" };
            work.Clear();
            Stage.Draw(work, cam, paint, shape);
            Graphics.ExecuteCommandBuffer(work);

            var page = BmxLook.Page;
            page.SetTexture(paintTex, paint);
            page.SetTexture(shapeTex, shape);
            page.SetVector(size, new Vector4(w, h, Mathf.Max(0.7f, h / 600f), Mathf.Floor(Time.unscaledTime * Again) % 600f));
            page.SetVector(mood, new Vector4(Rush, Hurt, 0f, 0f));
            Graphics.Blit(source, sheet, page, 0);
            Graphics.Blit(sheet, destination, page, 1);
            RenderTexture.ReleaseTemporary(paint); RenderTexture.ReleaseTemporary(shape); RenderTexture.ReleaseTemporary(sheet);
        }
    }
}
