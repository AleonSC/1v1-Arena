using System.Collections.Generic;
using System.Threading.Tasks;
using Pointed.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pointed
{
    /// <summary>One visitor as they are drawn.</summary>
    public struct Figure
    {
        public Vector2 At;
        /// <summary>Radians. How tall, where in their step they are and how far they swing, an arm that is up, and how high off the floor.</summary>
        public float Face, Size, Step, Swing, Arm, Lift;
    }

    /// <summary>The meshes: the hall, the pointer, a ticket, and every kind of visitor twice. Made once, and kept.</summary>
    public static class PointShapes
    {
        static Task<Clay> hall;
        static Task<Clay>[] work;
        public static Mesh Hall, Arrow, Hourglass, Ticket;
        /// <summary>Cube by cube, and as plain boxes.</summary>
        public static readonly Mesh[] Near = new Mesh[(int)Kind.Count], Far = new Mesh[(int)Kind.Count];

        public static void Prepare()
        {
            if (hall != null) return;
            hall = Task.Run(HallShape.Hall);
            work = new Task<Clay>[(int)Kind.Count * 2];
            for (int i = 0; i < work.Length; i++) { int n = i; work[i] = Task.Run(() => Folk.Make((Kind)(n / 2), n % 2 == 0)); }
        }

        public static void Make()
        {
            if (Hall != null) return;
            Prepare();
            Hall = hall.Result.Mesh("Point hall");
            for (int i = 0; i < work.Length; i++) (i % 2 == 0 ? Near : Far)[i / 2] = work[i].Result.Mesh("Point " + (Kind)(i / 2));
            Arrow = HallShape.Pointer().Mesh("Point arrow"); Hourglass = HallShape.Hourglass().Mesh("Point hourglass"); Ticket = HallShape.Ticket().Mesh("Point ticket");
        }
    }

    /// <summary>
    /// The camera: it only keeps the place on the screen, and fills it with a picture it draws itself, in big dots and 55 colours. There
    /// are no objects in the scene for the hall or the 3000 visitors: each kind of them is drawn in one go, from a texture that says where
    /// everybody is. The shader is Resources/PointedOut/PointInk.shader.
    /// </summary>
    public sealed class PointEye : MonoBehaviour
    {
        /// <summary>Visitors closer than this are drawn cube by cube, but no more than so many of them.</summary>
        public const float Close = 9.5f;
        const int MostClose = 90;
        /// <summary>In place of how high somebody's arm is: only their arms, held out, and up or down with their eyes.</summary>
        public const float Arms = 9f;
        const int Across = 128, Down = 32, Room = Across * Down; // visitors in the texture
        const int Map = 3072;
        const float Reach = 58f; // how far from the middle there are shadows
        static readonly Vector3 sun = new Vector3(0.62f, 0.72f, 0.34f).normalized;

        PointView view;
        Camera cam;
        CommandBuffer work;
        Texture2D folk;
        RenderTexture dark;
        Material ink;
        MaterialPropertyBlock block;
        readonly Vector4[] rows = new Vector4[Room * 4];

        // Who comes one after the other in the texture: every kind of visitor together, then the one who hides, then those nearby
        int[] order;
        readonly int[] first = new int[(int)Kind.Count + 1], closeFrom = new int[(int)Kind.Count], closeMany = new int[(int)Kind.Count];
        readonly List<int> close = new List<int>();
        Crowd crowd;

        /// <summary>Portraits: whom they are of, and whether they are to be drawn anew.</summary>
        public readonly RenderTexture[] Cards = new RenderTexture[2];
        readonly Look[] on = new Look[2];

        public static PointEye New(Transform parent, PointView view)
        {
            var go = new GameObject("Eye");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = PointInks.Of(Hue.Black);
            c.cullingMask = 0;
            c.allowHDR = c.allowMSAA = false;
            go.AddComponent<PlayerView>();
            var e = go.AddComponent<PointEye>();
            e.view = view; e.cam = c;
            return e;
        }

        public Camera Camera => cam;
        public int Player { set => GetComponent<PlayerView>().Player = value; }

        void OnDestroy()
        {
            work?.Release();
            if (dark != null) dark.Release();
            foreach (var c in Cards) if (c != null) c.Release();
            Destroy(dark); Destroy(folk); Destroy(ink); Destroy(Cards[0]); Destroy(Cards[1]);
        }

        void SetUp()
        {
            if (ink != null) return;
            PointShapes.Make();
            ink = new Material(Resources.Load<Shader>("PointedOut/PointInk")) { hideFlags = HideFlags.HideAndDontSave };
            block = new MaterialPropertyBlock();
            work = new CommandBuffer { name = "Pointed Out" };
            folk = new Texture2D(Across * 4, Down, TextureFormat.RGBAFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            dark = new RenderTexture(Map, Map, 24, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Point shadows" };
            Cards[0] = Card(112, 148); Cards[1] = Card(88, 104);
        }
        static RenderTexture Card(int w, int h) => new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Point card" };

        /// <summary>Everybody of the same kind next to each other.</summary>
        void Sort(Crowd c)
        {
            if (crowd == c) return;
            crowd = c;
            order = new int[c.All.Count];
            int n = 0;
            for (int k = 0; k < (int)Kind.Count; k++) { first[k] = n; for (int i = 0; i < order.Length; i++) if ((int)c.All[i].Look.Kind == k) order[n++] = i; }
            first[(int)Kind.Count] = n;
            for (int i = 0; i < n; i++) Dress(i, c.All[order[i]].Look);
        }

        void Dress(int row, Look l) { rows[row * 4 + 2] = new Vector4(l.Ink[0], l.Ink[1], l.Ink[2], l.Ink[3]); rows[row * 4 + 3] = new Vector4(l.Ink[4], l.Ink[5], l.Ink[6], l.Ink[7]); }
        void Put(int row, in Figure f) { rows[row * 4] = new Vector4(f.At.x, f.At.y, f.Face, f.Size); rows[row * 4 + 1] = new Vector4(f.Step, f.Swing, f.Arm, f.Lift); }

        void Fill(PointLens lens, bool hides)
        {
            Sort(view.Game.Crowd);
            int n = order.Length, hider = n;
            for (int i = 0; i < n; i++) Put(i, view.All[order[i]]);
            Put(hider, view.Hider); Dress(hider, view.Wears);
            n++;
            // Those nearby, and in front
            var eye = new Vector2(lens.Eye.x, lens.Eye.z);
            var ahead = new Vector2(lens.Ahead.x, lens.Ahead.z).normalized;
            int kinds = (int)Kind.Count, mine = (int)view.Wears.Kind;
            for (int k = 0; k < kinds; k++)
            {
                closeFrom[k] = n; closeMany[k] = 0;
                if (!hides) continue;
                for (int i = first[k]; i < first[k + 1] && n < order.Length + 1 + MostClose; i++)
                {
                    var f = view.All[order[i]];
                    var way = f.At - eye;
                    if (way.sqrMagnitude > Close * Close || Vector2.Dot(way, ahead) < 0.45f) continue;
                    Put(n, f); Dress(n, crowd.All[order[i]].Look);
                    n++; closeMany[k]++;
                }
                if (k == mine && !view.Bare) { Put(n, view.Mine); Dress(n, view.Wears); n++; closeMany[k]++; }
            }
            folk.SetPixelData(rows, 0);
            folk.Apply(false);
        }

        static Matrix4x4 SunLook(bool map)
        {
            Vector3 right = Vector3.Cross(Vector3.up, -sun).normalized, up = Vector3.Cross(-sun, right);
            var v = Matrix4x4.identity;
            v.SetRow(0, new Vector4(right.x, right.y, right.z, 0f)); v.SetRow(1, new Vector4(up.x, up.y, up.z, 0f)); v.SetRow(2, new Vector4(sun.x, sun.y, sun.z, -80f));
            var p = Matrix4x4.Ortho(-Reach, Reach, -Reach, Reach, 1f, 170f);
            if (!map) return GL.GetGPUProjectionMatrix(p, true) * v;
            var half = Matrix4x4.identity;
            half.m00 = half.m11 = 0.5f; half.m03 = half.m13 = 0.5f;
            return half * p * v;
        }

        void Visitors(int kind, bool near, int from, int many, int pass, float off, float skip = 0f)
        {
            if (many == 0) return;
            block.SetVector("_PointMine", new Vector4(from, off, skip, 0f));
            work.DrawMeshInstancedProcedural(near ? PointShapes.Near[kind] : PointShapes.Far[kind], 0, ink, pass, many, block);
        }

        void Still(Mesh mesh, Matrix4x4 at, int pass)
        {
            block.SetVector("_PointMine", new Vector4(0f, 0.1f, 0f, 0f));
            work.DrawMesh(mesh, at, ink, 0, pass, block);
        }

        void Darken()
        {
            work.SetRenderTarget(dark);
            work.ClearRenderTarget(true, true, new Color(-999f, 0f, 0f, 0f));
            Still(PointShapes.Hall, Matrix4x4.identity, 2);
            for (int k = 0; k < (int)Kind.Count; k++) Visitors(k, false, first[k], first[k + 1] - first[k], 3, 0f);
            Visitors((int)view.Wears.Kind, false, order.Length, 1, 3, 0f);
        }

        /// <summary>What the shader has to know about where it looks from.</summary>
        void Aim(PointLens lens, bool hides, bool card)
        {
            work.SetGlobalMatrix("_PointLook", GL.GetGPUProjectionMatrix(lens.Projection, true) * lens.View);
            work.SetGlobalVector("_PointSun", new Vector4(sun.x, sun.y, sun.z, hides ? 1f : 0f));
            work.SetGlobalVector("_PointEye", new Vector4(lens.Eye.x, lens.Eye.y, lens.Eye.z, 0f));
            work.SetGlobalVector("_PointAhead", new Vector4(lens.Ahead.x, lens.Ahead.y, lens.Ahead.z, card ? 1f : 0f));
        }

        RenderTexture picture, far;
        void Begin(PointLens lens)
        {
            picture = RenderTexture.GetTemporary(lens.Wide, lens.High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            far = RenderTexture.GetTemporary(lens.Wide, lens.High, 0, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear);
            picture.filterMode = far.filterMode = FilterMode.Point;
            work.SetRenderTarget(new RenderTargetIdentifier[] { picture.colorBuffer, far.colorBuffer }, picture.depthBuffer);
            work.ClearRenderTarget(true, true, Color.clear);
        }
        void End(PointLens lens, RenderTexture source, RenderTexture to, int behind, float wide, float high)
        {
            Graphics.ExecuteCommandBuffer(work);
            ink.SetTexture("_PointPicture", picture); ink.SetTexture("_PointFar", far); ink.SetTexture("_PointTable", PointInks.Table);
            ink.SetVector("_PointSize", new Vector4(lens.Wide, lens.High, wide, high));
            ink.SetVector("_PointMood", new Vector4(view.Fear, view.Clock, 0f, 0f));
            var c = PointInks.Of(behind);
            ink.SetVector("_PointBack", new Vector4(c.r / 255f, c.g / 255f, c.b / 255f, 1f)); // as it is, whatever the colour space
            Graphics.Blit(source, to, ink, 4);
            RenderTexture.ReleaseTemporary(picture); RenderTexture.ReleaseTemporary(far);
        }

        /// <summary>Somebody's picture for a card: all of them, or their head and shoulders.</summary>
        void Portrait(int card, Look look, int behind)
        {
            if (look == null || on[card] != null && on[card].Same(look) && Cards[card].IsCreated()) return;
            on[card] = look;
            const int row = Room - 1;
            Put(row, new Figure { Face = -0.1f, Size = 1f }); Dress(row, look);
            folk.SetPixelData(rows, 0); folk.Apply(false);
            var lens = PointLens.Portrait(card == 0, Cards[card].width, Cards[card].height);
            work.Clear();
            Aim(lens, false, true);
            Begin(lens);
            Visitors((int)look.Kind, true, row, 1, 1, 0f);
            End(lens, null, Cards[card], behind, lens.Wide, lens.High);
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (view == null || view.Game == null) { Graphics.Blit(source, destination); return; }
            SetUp();
            ink.SetTexture("_PointFolk", folk); ink.SetTexture("_PointInks", PointInks.Row); ink.SetTexture("_PointArrow", PointInks.Arrow); ink.SetTexture("_PointDark", dark);
            var lens = view.Lens;
            bool hides = view.Hides;
            Fill(lens, hides);
            Portrait(0, view.Game.Crowd.Wanted, Hue.Sand);
            Portrait(1, view.Copied, Hue.Navy);

            work.Clear();
            work.SetGlobalMatrix("_PointSunLook", SunLook(false));
            work.SetGlobalMatrix("_PointSunMap", SunLook(true));
            Aim(lens, hides, false);
            Darken();
            var ax = view.PointerAcross; var ay = view.PointerUp; var an = view.PointerFace;
            work.SetGlobalVector("_PointTip", new Vector4(view.PointerTip.x, view.PointerTip.y, view.PointerTip.z, hides ? 1f : 0f));
            work.SetGlobalVector("_PointAx", ax); work.SetGlobalVector("_PointAy", ay); work.SetGlobalVector("_PointAn", new Vector4(an.x, an.y, an.z, view.IsGlass ? 1f : 0f));
            work.SetGlobalVector("_PointDoom", view.PointerLight);
            Begin(lens);
            Still(PointShapes.Hall, Matrix4x4.identity, 0);
            float skip = hides ? Close : 0f;
            for (int k = 0; k < (int)Kind.Count; k++)
            {
                Visitors(k, false, first[k], first[k + 1] - first[k], 1, 0.12f, skip);
                Visitors(k, true, closeFrom[k], closeMany[k], 1, 0.8f);
            }
            if (!hides) Visitors((int)view.Wears.Kind, false, order.Length, 1, 1, 0.12f);
            else
            {
                float size = ax.magnitude;
                Still(view.IsGlass ? PointShapes.Hourglass : PointShapes.Arrow, new Matrix4x4(ax, ay, an * size, new Vector4(view.PointerTip.x, view.PointerTip.y, view.PointerTip.z, 1f)), 0);
                for (int i = 0; i < Rules.Tickets; i++) if (!view.Game.Gone[i]) Still(PointShapes.Ticket, view.TicketAt(i), 0);
            }
            End(lens, source, destination, Hue.Black, source.width / (float)lens.Dot, source.height / (float)lens.Dot);
        }
    }
}
