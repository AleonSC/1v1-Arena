using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Den
{
    /// <summary>
    /// A golden line round what our own player can use: what they stand at, and what they point at. It goes on the room's camera after PostFx, so that it's the same gold by any light,
    /// and it's switched off while there's nothing to show. DenRoom.Outline says which models it goes round.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class DenOutline : MonoBehaviour
    {
        /// <summary>A mesh that belongs to it, or what's in a box if that has more in it.</summary>
        public struct Piece
        {
            public Renderer Of;
            public Vector3 Mid;
            /// <summary>Half the box's size. w is 1 for a disc: how wide it is from its middle, and half its height.</summary>
            public Vector4 Half;
            /// <summary>From the scene to where the box was measured.</summary>
            public Matrix4x4 Into;
        }

        sealed class Line
        {
            public readonly List<Piece> Pieces = new List<Piece>();
            public int Round = -1; // a number for whatever it is, or -1
            public float On;
        }

        const float Rise = 0.12f; // seconds until it's all there
        static readonly int into = Shader.PropertyToID("_DenLineInto"), mid = Shader.PropertyToID("_DenLineMid"), half = Shader.PropertyToID("_DenLineHalf"), which = Shader.PropertyToID("_DenLineWhich"),
            shape = Shader.PropertyToID("_DenLineShape"), on = Shader.PropertyToID("_DenLineOn"), gold = Shader.PropertyToID("_Gold");

        static Material material;
        static bool unavailable;
        readonly Line[] lines = { new Line(), new Line() };
        Camera cam;
        CommandBuffer work;
        RenderTexture shapes;

        static bool Ready()
        {
            if (material != null) return true;
            if (unavailable) return false;
            var shader = Resources.Load<Shader>("Den/DenOutline");
            if (shader == null || !shader.isSupported) { unavailable = true; return false; }
            material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            material.SetColor(gold, Pixel.Gold);
            return true;
        }

        /// <summary>What one of the two lines goes round from now on. round: a number for that, or -1 for nothing. Returns the list to fill if it's something new.</summary>
        public List<Piece> Show(int line, int round)
        {
            var l = lines[line];
            if (round == l.Round) return null;
            l.Round = round;
            if (round < 0) return null; // what it was round fades away
            l.On = 0f;
            l.Pieces.Clear();
            return l.Pieces;
        }

        public void Step(float dt)
        {
            bool any = false;
            foreach (var l in lines)
            {
                l.On = Mathf.MoveTowards(l.On, l.Round >= 0 && l.Pieces.Count > 0 ? 1f : 0f, dt / Rise);
                any |= l.On > 0f;
            }
            any &= Ready();
            if (enabled != any) enabled = any;
        }

        void OnEnable()
        {
            if (cam == null) cam = GetComponent<Camera>();
            if (work == null) work = new CommandBuffer { name = "Outline" };
            cam.AddCommandBuffer(CameraEvent.BeforeImageEffects, work);
        }

        void OnDisable()
        {
            if (cam != null && work != null) cam.RemoveCommandBuffer(CameraEvent.BeforeImageEffects, work);
            Drop();
        }

        void OnDestroy() => work?.Release();

        void Drop()
        {
            if (shapes != null) RenderTexture.ReleaseTemporary(shapes);
            shapes = null;
        }

        void OnPreCull() => cam.depthTextureMode |= DepthTextureMode.Depth;

        void OnPreRender()
        {
            Drop();
            work.Clear();
            if (!Ready()) return;
            shapes = RenderTexture.GetTemporary(cam.pixelWidth, cam.pixelHeight, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            shapes.filterMode = FilterMode.Bilinear;
            shapes.wrapMode = TextureWrapMode.Clamp;
            work.SetRenderTarget(shapes);
            work.ClearRenderTarget(false, true, Color.clear);
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].On <= 0f) continue;
                work.SetGlobalVector(which, new Vector4(i == 0 ? 1f : 0f, i == 1 ? 1f : 0f, 0f, 0f));
                foreach (var p in lines[i].Pieces)
                {
                    if (p.Of == null || !p.Of.enabled || !p.Of.gameObject.activeInHierarchy) continue; // the yard's are gone once you're in, and the album is while somebody reads it
                    work.SetGlobalMatrix(into, p.Into);
                    work.SetGlobalVector(mid, p.Mid);
                    work.SetGlobalVector(half, p.Half);
                    for (int k = 0; k < p.Of.sharedMaterials.Length; k++) work.DrawRenderer(p.Of, material, k, 0);
                }
            }
            work.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (shapes == null) { Graphics.Blit(source, destination); return; }
            material.SetTexture(shape, shapes);
            material.SetVector(on, new Vector4(Mathf.SmoothStep(0f, 1f, lines[0].On), Mathf.SmoothStep(0f, 1f, lines[1].On), 0f, 0f));
            Graphics.Blit(source, destination, material, 1);
            Drop();
        }
    }
}
