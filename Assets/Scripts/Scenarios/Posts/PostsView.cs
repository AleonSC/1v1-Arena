using Posts.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using Pose = Posts.Sim.Pose;

namespace Posts
{
    /// <summary>
    /// The fight as it is seen, on every machine. It only looks at the game and never changes it. There are no objects in the scene
    /// for it: each player's eye paints the picture itself (PostsLens).
    /// </summary>
    public sealed class PostsView
    {
        static readonly int bones = Shader.PropertyToID("_Bones"), whose = Shader.PropertyToID("_Who"), lit = Shader.PropertyToID("_Lit"), hooks = Shader.PropertyToID("_Hooks");

        readonly PostsLens[] lenses = new PostsLens[2];
        readonly PostsBody[] bodies = { new PostsBody(), new PostsBody() };
        readonly MaterialPropertyBlock[] blocks = { new MaterialPropertyBlock(), new MaterialPropertyBlock() };
        readonly MaterialPropertyBlock wood = new MaterialPropertyBlock();
        readonly Vector4[] men = new Vector4[2];
        readonly PostsMarks marks = new PostsMarks();
        readonly PostsAudio audio;

        // Between two steps of the game, and what is left of a mistake that a joiner's machine has made
        readonly Pose[] was = { new Pose(), new Pose() }, now = { new Pose(), new Pose() }, shown = { new Pose(), new Pose() }, off = { new Pose(), new Pose() };
        bool still;
        float clock, film = -1f;

        /// <summary>Seconds into the film before the round (PostsFilm), or below 0. Past its cut, it is seen as in a fight.</summary>
        internal float Film => film < PostsFilm.Cut ? film : -1f;
        internal Pose Shown(int who) => shown[who];

        public PostsMarks Marks => marks;
        public float Clock => clock;

        public PostsView(Transform parent)
        {
            wood.SetVector(whose, new Vector4(0.5f, 0f));
            PostsLook.Prepare();
            for (int p = 0; p < 2; p++) lenses[p] = PostsLens.New(parent, p, this);
            audio = new PostsAudio(lenses[0].gameObject);
        }

        /// <summary>A new fight, or the first the joiner hears of it.</summary>
        public void Reset(Game g)
        {
            for (int i = 0; i < 2; i++)
            {
                Copy(g.Poses[i], was[i]); Copy(g.Poses[i], now[i]); Copy(g.Poses[i], shown[i]);
                for (int k = 0; k < Stance.Bones; k++) { off[i].At[k] = Vector3.zero; off[i].Turn[k] = Quaternion.identity; }
                bodies[i].Reset();
                lenses[i].Reset();
            }
            marks.Reset();
        }

        static void Copy(Pose from, Pose to) { from.At.CopyTo(to.At, 0); from.Turn.CopyTo(to.Turn, 0); }

        /// <summary>After every step of the game.</summary>
        public void Tick(Game g)
        {
            still = g.Stop > 0;
            for (int i = 0; i < 2; i++) { Copy(now[i], was[i]); Copy(g.Poses[i], now[i]); }
        }

        /// <summary>Joiner: the host sees it a little differently. It slides over, and doesn't jump.</summary>
        public void Corrected(Game g)
        {
            for (int i = 0; i < 2; i++)
                for (int k = 0; k < Stance.Bones; k++)
                {
                    Vector3 d = now[i].At[k] - g.Poses[i].At[k];
                    var turn = now[i].Turn[k] * Quaternion.Inverse(g.Poses[i].Turn[k]);
                    off[i].At[k] += d; was[i].At[k] -= d; now[i].At[k] = g.Poses[i].At[k];
                    off[i].Turn[k] = off[i].Turn[k] * turn; was[i].Turn[k] = Quaternion.Inverse(turn) * was[i].Turn[k]; now[i].Turn[k] = g.Poses[i].Turn[k];
                }
        }

        public void Happen(Game g, Sim.Event e)
        {
            if (e.Kind == Ev.Hit)
            {
                float hard = e.M == 1 || Game.Kind(e.N) != Blow.Jab && Game.Kind(e.N) != Blow.Kick ? 1f : 0.55f;
                for (int p = 0; p < 2; p++) lenses[p].Struck(e.Way * (p == e.Who ? 0.95f : 0.5f) * (0.5f + 0.5f * hard), hard);
            }
            else if (e.Kind == Ev.Grab || e.Kind == Ev.Catch) for (int p = 0; p < 2; p++) lenses[p].Struck(e.Way * 0.25f, 0.2f);
            else if (e.Kind == Ev.Block) lenses[e.Who].Struck(e.Way * 0.3f, 0.12f);
            else if (e.Kind == Ev.Out) for (int p = 0; p < 2; p++) lenses[p].Struck(e.Way * 0.8f, 1f);
            marks.Happen(e);
            audio.Happen(g, e);
        }

        // ---------------------------------------------------------------- one picture

        /// <summary>t: how far from the last step to the next this picture is. at: seconds into the film before the round, or below 0.</summary>
        public void Draw(Game g, float t, bool started, float at, float dt)
        {
            if (film >= 0f && film < PostsFilm.Cut && (at >= PostsFilm.Cut || started)) for (int p = 0; p < 2; p++) lenses[p].Struck(Vector3.zero, 1f); // the cut comes with a blow
            film = at;
            float real = Time.timeScale > 0f ? Mathf.Min(0.1f, Time.unscaledDeltaTime) : 0f;
            clock += real;
            float moves = still ? 0f : dt, eases = 1f - Mathf.Exp(-real * 16f);
            for (int i = 0; i < 2; i++)
            {
                for (int k = 0; k < Stance.Bones; k++)
                {
                    off[i].At[k] = Vector3.Lerp(off[i].At[k], Vector3.zero, eases);
                    off[i].Turn[k] = Quaternion.Slerp(off[i].Turn[k], Quaternion.identity, eases);
                    shown[i].At[k] = Vector3.LerpUnclamped(was[i].At[k], now[i].At[k], t) + off[i].At[k];
                    shown[i].Turn[k] = off[i].Turn[k] * Quaternion.SlerpUnclamped(was[i].Turn[k], now[i].Turn[k], t);
                }
                bodies[i].Set(shown[i], moves);
                blocks[i].SetVectorArray(bones, bodies[i].Rows);
                blocks[i].SetVector(whose, new Vector4(0.05f + 0.4f * i, g.F[i].SinceHurt < 0.45f || g.F[i].Act == Act.Out ? 1f : 0f));
                blocks[i].SetVector(lit, PostsMarks.Lit(g.F[i]));
                blocks[i].SetVector(hooks, PostsMarks.Hooks(g.F[i]));
                var feet = shown[i].At[0];
                men[i] = new Vector4(feet.x, feet.z, shown[i].Face.y, i == 0 ? 0.2f : -0.2f);
            }
            marks.Tick(g, shown, moves);
            for (int p = 0; p < 2; p++) lenses[p].Tick(g, real);
            audio.Draw(g, started, film, dt, real);
        }

        /// <summary>The light, seen from where it is: how far away the first thing is.</summary>
        internal void Shade(CommandBuffer to)
        {
            for (int i = 0; i < 2; i++) to.DrawMesh(PostsLook.Master(i), Matrix4x4.identity, PostsLook.Body, 0, 3, blocks[i]);
            to.DrawMesh(PostsLook.Posts, Matrix4x4.identity, PostsLook.Body, 0, 4, wood);
        }

        internal void Things(CommandBuffer to)
        {
            to.SetGlobalVectorArray("_Stakes", PostsShapes.Stakes);
            to.SetGlobalVectorArray("_Men", men);
            to.SetGlobalVectorArray("_Rings", marks.Rings);
            for (int i = 0; i < 2; i++) to.DrawMesh(PostsLook.Master(i), Matrix4x4.identity, PostsLook.Body, 0, 0, blocks[i]);
            to.DrawMesh(PostsLook.Posts, Matrix4x4.identity, PostsLook.Body, 0, 1, wood);
            to.DrawMesh(PostsLook.Lake, Matrix4x4.identity, PostsLook.Body, 0, 2, wood);
        }
    }

    /// <summary>
    /// The camera of one player. It keeps the place on the screen, and fills it with a painting: the shadows first, then everything
    /// in flat ink and twice as big (PostsBody), the hills and the outlines (PostsPaint), what flies about (PostsMarks), and at last the paper.
    /// </summary>
    public sealed class PostsLens : MonoBehaviour
    {
        const int Dark = 1024;

        int who;
        PostsView view;
        PostsEye eye;
        Camera cam;
        CommandBuffer first, then;
        Mesh strokes;
        float mood, low;
        bool ready;

        public static PostsLens New(Transform parent, int player, PostsView view)
        {
            var go = new GameObject("Eye " + (player + 1));
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = PostsLook.Paper;
            c.cullingMask = 0;
            c.allowHDR = c.allowMSAA = false;
            go.AddComponent<PlayerView>().Player = player;
            var l = go.AddComponent<PostsLens>();
            l.who = player; l.view = view; l.cam = c; l.eye = new PostsEye(player);
            l.strokes = new Mesh { name = "Strokes", hideFlags = HideFlags.HideAndDontSave };
            l.strokes.MarkDynamic();
            return l;
        }

        void OnDestroy()
        {
            first?.Release(); then?.Release();
            if (strokes != null) Destroy(strokes);
        }

        public void Reset() { eye.Reset(); mood = low = 0f; ready = false; }

        /// <summary>Something has landed. hard: 0 to 1.</summary>
        public void Struck(Vector3 way, float hard) { eye.Bump(way, 0.7f * hard); mood = Mathf.Max(mood, hard); }

        public void Tick(Game g, float dt)
        {
            eye.Tick(g, cam.aspect, dt);
            if (view.Film >= 0f) PostsFilm.Look(eye, view.Shown(0), view.Shown(1), view.Film, cam.aspect);
            mood *= Mathf.Exp(-(g.Stop > 0 ? 0f : 9f) * dt);
            float left = g.F[who].Health;
            low = Mathf.MoveTowards(low, left < 25f && !g.Over ? 1f - left / 25f : 0f, dt * 1.5f);
            ready = true;
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (!ready) { Graphics.Blit(source, destination); return; }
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

            float film = view.Film;
            var sun = film >= 0f ? new PostsSun(PostsFilm.Light(film), eye.Wide / eye.High, PostsFilm.Disc) : new PostsSun(who, eye.Wide / eye.High);
            Matrix4x4 look = eye.View, onto = GL.GetGPUProjectionMatrix(eye.Projection, true) * look;
            if (first == null) { first = new CommandBuffer { name = "Post Haste" }; then = new CommandBuffer { name = "Post Haste, strokes" }; }
            first.Clear();
            first.SetGlobalVector("_PostsEye", eye.At);
            first.SetGlobalVector("_PostsAhead", eye.Ahead);
            first.SetGlobalMatrix("_PostsLook", look);
            first.SetGlobalVector("_PostsSize", new Vector4(w, h, h / 720f, more));
            first.SetGlobalFloat("_PostsTime", view.Clock);
            first.SetGlobalFloat("_PostsLake", Rules.Water);
            first.SetGlobalTexture("_PostsNoise", PostsLook.Noise);
            first.SetGlobalVector("_PostsSun", sun.Way);
            first.SetGlobalMatrix("_PostsMap", sun.ToMap);
            first.SetGlobalMatrix("_PostsSunPicture", GL.GetGPUProjectionMatrix(PostsSun.Projection, true) * sun.View);
            first.SetRenderTarget(shade);
            first.ClearRenderTarget(true, true, new Color(99f, 99f, 99f, 99f));
            view.Shade(first);

            first.SetGlobalTexture("_PostsShade", shade);
            first.SetGlobalMatrix("_PostsPicture", onto);
            first.SetRenderTarget(new RenderTargetIdentifier[] { drawn.colorBuffer, shape.colorBuffer }, drawn.depthBuffer);
            first.ClearRenderTarget(true, true, Color.clear);
            view.Things(first);
            Graphics.ExecuteCommandBuffer(first);

            var paint = PostsLook.Paint;
            paint.SetTexture("_PostsDrawn", drawn);
            paint.SetTexture("_PostsShape", shape);
            paint.SetVector("_PostsRight", eye.Right * eye.Wide);
            paint.SetVector("_PostsUp", eye.Up * eye.High);
            paint.SetVector("_PostsDisc", sun.Disc);
            paint.SetFloat("_PostsRound", film >= 0f ? PostsFilm.Round(eye, film) : 0f);
            paint.SetVector("_PostsMood", new Vector4(mood, low));
            Graphics.Blit(source, picture, paint, 0);

            var m = view.Marks;
            m.Fill(eye);
            if (m.Triangles.Count > 0)
            {
                strokes.Clear();
                strokes.SetVertices(m.At); strokes.SetColors(m.Colors); strokes.SetUVs(0, m.Spot); strokes.SetUVs(1, m.More); strokes.SetTriangles(m.Triangles, 0);
                then.Clear();
                then.SetGlobalMatrix("_PostsPlain", eye.Projection * look);
                then.SetGlobalTexture("_PostsShape", shape);
                then.SetRenderTarget(picture);
                then.DrawMesh(strokes, Matrix4x4.identity, PostsLook.Marks, 0, 0);
                Graphics.ExecuteCommandBuffer(then);
            }
            Graphics.Blit(picture, destination, paint, 1);

            RenderTexture.ReleaseTemporary(shade); RenderTexture.ReleaseTemporary(drawn);
            RenderTexture.ReleaseTemporary(shape); RenderTexture.ReleaseTemporary(picture);
        }
    }
}
