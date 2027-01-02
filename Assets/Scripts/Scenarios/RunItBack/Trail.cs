using System.Collections.Generic;
using Tapes.Sim;
using UnityEngine;

namespace Tapes
{
    /// <summary>What a tape leaves behind in the yard: a strip of it along the way they took, and rings where the next moves were.</summary>
    public sealed class Trail
    {
        const int Rings = 3, Each = 4;
        const float Before = 0.6f, After = 3.4f; // seconds of it that are there

        readonly Mesh strip = new Mesh { name = "Strip", hideFlags = HideFlags.DontSave }, ring;
        readonly Material paint;
        readonly MeshRenderer strips;
        readonly Material[] inks = new Material[Rings];
        readonly MeshRenderer[] rings = new MeshRenderer[Rings];
        readonly Texture2D round;
        readonly List<Vector3> at = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Vector4> uv = new List<Vector4>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> corners = new List<int>();

        public Trail(Transform parent)
        {
            strip.MarkDynamic();
            paint = TapesLook.Paint("TapeGhost"); paint.SetTexture(TapesLook.Main, TapesLook.Plain); paint.SetFloat(TapesLook.Test, (float)UnityEngine.Rendering.CompareFunction.LessEqual);
            strips = Shape.Hang(parent, "Strip", strip, paint, false);
            var p = new Pix(24, 24); var white = new Color32(255, 255, 255, 255);
            p.Disc(12f, 12f, 11.4f, 11.4f, white, 0.80f); p.Disc(12f, 12f, 5f, 5f, white, 0.55f);
            for (int i = 0; i < p.All.Length; i++) if (p.All[i].a < 128) p.All[i] = default;
            round = p.Done("Ring", false);
            var s = new Shape(); s.Side(new Vector3(-0.75f, -0.75f, 0f), Vector3.right * 1.5f, Vector3.up * 1.5f, true); ring = s.Mesh("Ring");
            for (int i = 0; i < Rings; i++)
            {
                inks[i] = TapesLook.Paint("TapeGhost"); inks[i].SetTexture(TapesLook.Main, round); inks[i].SetVector(TapesLook.Kind, new Vector4(2f, 0f, 0f, 0f)); inks[i].SetFloat(TapesLook.Test, (float)UnityEngine.Rendering.CompareFunction.LessEqual);
                rings[i] = Shape.Hang(parent, "Ring " + i, ring, inks[i], false);
            }
            Hide();
        }

        public void Destroy() { Object.Destroy(strip); Object.Destroy(ring); Object.Destroy(paint); Object.Destroy(round); foreach (var m in inks) Object.Destroy(m); }

        public void Hide() { strips.enabled = false; foreach (var r in rings) r.enabled = false; }

        /// <summary>The strip.</summary>
        /// <param name="now">Seconds on the tape.</param>
        /// <param name="there">0: none.</param>
        public void Strip(Reel reel, int whose, float now, float there)
        {
            strips.enabled = there > 0.02f && reel.Length > 8;
            if (!strips.enabled) return;
            at.Clear(); normals.Clear(); uv.Clear(); colors.Clear(); corners.Clear();
            int from = Mathf.Max(0, Mathf.FloorToInt((now - Before) / Rules.Frame / Each) * Each), to = Mathf.Min(reel.Length - 1, Mathf.CeilToInt((now + After) / Rules.Frame));
            var side = Vector3.right;
            for (int i = from; i <= to; i += Each)
            {
                var f = reel.At(i); Vector3 a = reel.At(i - Each).At, b = reel.At(i + Each).At; b -= a; b.y = 0f;
                if (b.sqrMagnitude > 0.0004f) { b.Normalize(); side = new Vector3(b.z, 0f, -b.x); }
                float high = f.Mode == Mode.Run || f.Mode == Mode.Slide || f.Mode == Mode.Roll ? 0.06f : 0.4f;
                // A strip of tape doesn't lie flat
                float t = i * Rules.Frame; var p = f.At + Vector3.up * (high + 0.03f * Mathf.Sin(t * 6f)); var tilt = side * 0.13f + Vector3.up * (0.05f * Mathf.Sin(t * 3.7f));
                int c = at.Count; at.Add(p - tilt); at.Add(p + tilt);
                for (int k = 0; k < 2; k++) { normals.Add(Vector3.up); colors.Add(new Color32(255, 255, 255, 255)); uv.Add(new Vector4(t, k * 2f - 1f, 0f, 0f)); }
                if (c >= 2) { corners.Add(c - 2); corners.Add(c - 1); corners.Add(c); corners.Add(c - 1); corners.Add(c + 1); corners.Add(c); }
            }
            strip.Clear();
            strip.SetVertices(at); strip.SetNormals(normals); strip.SetUVs(0, uv); strip.SetColors(colors); strip.SetTriangles(corners, 0);
            strip.bounds = new Bounds(Vector3.zero, Vector3.one * 200f);
            var ink = TapesLook.Team[whose];
            paint.SetVector(TapesLook.Kind, new Vector4(1f, now, 0f, 0f)); paint.SetVector(TapesLook.Tint, new Vector4(ink.r, ink.g, ink.b, there));
        }

        /// <summary>One of the rings: on the ground, or on the wall if that's where the move was.</summary>
        public void Ring(int i, in Move m, int whose, float there, float beat)
        {
            var r = rings[i]; r.enabled = there > 0.02f;
            if (!r.enabled) return;
            var ink = TapesLook.Team[whose]; inks[i].SetVector(TapesLook.Tint, new Vector4(ink.r, ink.g, ink.b, there));
            Vector3 p = m.At + Vector3.up * 0.05f, n = Vector3.up;
            if (m.Kind == Kind.WallRun || m.Kind == Kind.WallKick || m.Kind == Kind.WallFlip)
            {
                float near = 1f;
                foreach (var b in Yard.Boxes)
                {
                    if (b.Soft || b.Y1 < m.At.y + 1f || b.Y0 > m.At.y + 1f) continue;
                    float x = Mathf.Clamp(m.At.x, b.X0, b.X1), z = Mathf.Clamp(m.At.z, b.Z0, b.Z1); var off = new Vector3(m.At.x - x, 0f, m.At.z - z);
                    if (off.magnitude >= near || off.sqrMagnitude < 0.0001f) continue;
                    near = off.magnitude; n = off.normalized; p = new Vector3(x, m.At.y + 0.8f, z) + n * 0.05f;
                }
            }
            r.transform.position = p; r.transform.rotation = Quaternion.LookRotation(-n, n.y > 0.5f ? Vector3.forward : Vector3.up); r.transform.localScale = Vector3.one * (1f + 0.10f * beat);
        }
        public void NoRing(int i) => rings[i].enabled = false;
        public const int Most = Rings;
    }
}
