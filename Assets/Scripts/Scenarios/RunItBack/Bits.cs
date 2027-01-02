using System.Collections.Generic;
using UnityEngine;

namespace Tapes
{
    /// <summary>Everything small and quickly gone: dust under the shoes, and sparks. Flat squares that look at the camera, a few pictures each.</summary>
    public sealed class Bits
    {
        struct Bit { public Vector3 At, Speed; public Color32 Ink; public float Age, Life, Size, Pull; public int Row; }

        readonly List<Bit> bits = new List<Bit>();
        readonly List<Vector3> at = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Vector4> uv = new List<Vector4>();
        readonly List<Color32> inks = new List<Color32>();
        readonly List<int> corners = new List<int>();
        readonly Mesh mesh = new Mesh { name = "Bits", hideFlags = HideFlags.DontSave };
        readonly Material paint;
        readonly Texture2D sheet;
        static readonly Color32 Dust = Pix.C(0xE6CFA6), Dark = Pix.C(0xB9987C);

        public Bits(Transform parent)
        {
            mesh.MarkDynamic();
            // Upper row: a puff that comes apart. Lower row: a spark
            var p = new Pix(64, 32);
            for (int k = 0; k < 4; k++)
            {
                int x = k * 16; var c = new Color32(255, 255, 255, 255); var low = new Color32(214, 206, 220, 255);
                if (k < 3) { p.Disc(x + 8, 8.5f, 4f + k, 3.6f + k * 0.8f, low); p.Disc(x + 7.5f, 7.5f, 3.4f + k, 3f + k * 0.8f, c); p.Disc(x + 11, 10, 2.4f + k * 0.6f, 2.2f, low); if (k == 2) { p.Fill(x + 6, 6, 4, 4, default); p.Disc(x + 8, 8, 3f, 2.4f, c, 0.6f); } }
                else { p.Fill(x + 3, 6, 3, 3, low); p.Fill(x + 10, 9, 2, 2, low); p.Fill(x + 8, 3, 2, 2, c); }
                int s = 6 - k * 2; p.Fill(x + 8 - s / 2 - 1, 23, s + 2, 2, c); p.Fill(x + 7, 24 - s / 2 - 1, 2, s + 2, c); if (k < 2) p.Fill(x + 6, 22, 4, 4, c);
            }
            if (p.All.Length > 0) for (int i = 0; i < p.All.Length; i++) if (p.All[i].a < 128) p.All[i] = default;
            sheet = p.Done("Bits", false);
            paint = TapesLook.Paint("TapeGhost"); paint.SetTexture(TapesLook.Main, sheet); paint.SetVector(TapesLook.Kind, new Vector4(2f, 0f, 0f, 0f)); paint.SetVector(TapesLook.Tint, Vector4.one);
            paint.SetFloat(TapesLook.Test, (float)UnityEngine.Rendering.CompareFunction.LessEqual);
            Shape.Hang(parent, "Bits", mesh, paint, false);
        }

        public void Destroy() { Object.Destroy(mesh); Object.Destroy(paint); Object.Destroy(sheet); }
        public void Clear() => bits.Clear();

        /// <summary>Dust round their feet.</summary>
        public void Puff(Vector3 at, int n, float big)
        {
            for (int i = 0; i < n && bits.Count < 160; i++)
            {
                float a = (i + Random.value * 0.6f) / n * 6.283f; var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                bits.Add(new Bit { At = at + way * 0.15f + Vector3.up * 0.10f, Speed = way * (1.5f * big) + Vector3.up * (0.3f + 0.4f * Random.value), Ink = Random.value < 0.35f ? Dark : Dust, Life = 0.28f + 0.22f * Random.value, Size = 0.34f * big, Pull = 0.4f });
            }
        }

        /// <summary>Something went well.</summary>
        public void Sparks(Vector3 at, Color32 ink, int n, float fast)
        {
            for (int i = 0; i < n && bits.Count < 160; i++)
                bits.Add(new Bit { At = at, Speed = Random.onUnitSphere * (fast * (0.5f + 0.8f * Random.value)) + Vector3.up * fast * 0.4f, Ink = Random.value < 0.3f ? new Color32(255, 255, 255, 255) : ink, Life = 0.3f + 0.3f * Random.value, Size = 0.30f, Pull = -7f, Row = 1 });
        }

        public void Draw(Transform eye, float dt)
        {
            at.Clear(); normals.Clear(); uv.Clear(); inks.Clear(); corners.Clear();
            Vector3 right = eye.right, up = eye.up, n = -eye.forward;
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                if ((b.Age += dt) >= b.Life) { bits.RemoveAt(i); continue; }
                b.At += b.Speed * dt; b.Speed *= Mathf.Exp(-2.2f * dt); b.Speed.y += b.Pull * dt;
                bits[i] = b;
                float k = b.Age / b.Life, s = b.Size * (b.Row == 0 ? 0.7f + 0.7f * k : 1f) * 0.5f, u = Mathf.Min(3, (int)(k * 4f)) * 0.25f, v = b.Row == 0 ? 0.5f : 0f; int c = at.Count;
                at.Add(b.At - right * s - up * s); at.Add(b.At - right * s + up * s); at.Add(b.At + right * s + up * s); at.Add(b.At + right * s - up * s);
                uv.Add(new Vector4(u, v, 0f, 0f)); uv.Add(new Vector4(u, v + 0.5f, 0f, 0f)); uv.Add(new Vector4(u + 0.25f, v + 0.5f, 0f, 0f)); uv.Add(new Vector4(u + 0.25f, v, 0f, 0f));
                for (int q = 0; q < 4; q++) { normals.Add(n); inks.Add(b.Ink); }
                corners.Add(c); corners.Add(c + 1); corners.Add(c + 2); corners.Add(c); corners.Add(c + 2); corners.Add(c + 3);
            }
            mesh.Clear();
            mesh.SetVertices(at); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetColors(inks); mesh.SetTriangles(corners, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200f);
        }
    }
}
