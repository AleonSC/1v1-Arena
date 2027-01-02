using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rc
{
    /// <summary>What cars leave behind: tracks on the ground that wear off, dust, and the light round a battery. Everything is one shape of flat pieces (RcMark.shader).</summary>
    public sealed class RcMarks
    {
        struct Piece { public Vector3 A, B, C, D; public float Born; public Color Hue; }
        sealed class Puff { public Vector3 At, Vel; public float T, Lasts, Size, Luck; public Color Hue; }
        const int Most = 460, Puffs = 170;
        const float Stays = 14f;

        readonly Piece[] pieces = new Piece[Most];
        readonly Puff[] puffs = new Puff[Puffs];
        int nextPiece, nextPuff;
        readonly Vector3[] last = new Vector3[4], lastSide = new Vector3[4];
        readonly bool[] draws = new bool[4];
        readonly Mesh flat, dust;
        readonly GameObject flatBody, dustBody;
        readonly List<Vector3> at = new List<Vector3>(); readonly List<Color32> hue = new List<Color32>(); readonly List<Vector4> uv = new List<Vector4>(); readonly List<int> corners = new List<int>();
        readonly List<(Vector3 At, float Size, Color Hue)> rings = new List<(Vector3, float, Color)>();
        float now;

        public RcMarks(Transform parent)
        {
            (flat, flatBody) = New(parent, "Tracks", 3000); (dust, dustBody) = New(parent, "Dust", 3001);
            for (int i = 0; i < Puffs; i++) puffs[i] = new Puff { T = 9f };
        }

        static (Mesh, GameObject) New(Transform parent, string name, int queue)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = new Mesh { name = "Rc " + name };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = new Material(RcLook.Mark.shader) { renderQueue = queue };
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return (mesh, go);
        }

        public bool Shown { set { flatBody.SetActive(value); dustBody.SetActive(value); } }

        public void Clear()
        {
            for (int i = 0; i < Most; i++) pieces[i].Hue.a = 0f;
            foreach (var p in puffs) p.T = 9f;
            for (int i = 0; i < 4; i++) draws[i] = false;
        }

        /// <summary>One wheel draws a line, or has just been lifted.</summary>
        public void Draw(int wheel, bool on, Vector3 where, Vector3 way, float wide, Color c)
        {
            if (!on) { draws[wheel] = false; return; }
            var side = new Vector3(-way.z, 0f, way.x) * wide;
            if (!draws[wheel]) { draws[wheel] = true; last[wheel] = where; lastSide[wheel] = side; return; }
            float gone = (where - last[wheel]).magnitude;
            if (gone > 0.9f) { last[wheel] = where; lastSide[wheel] = side; return; }
            if (gone < 0.11f) return;
            pieces[nextPiece = (nextPiece + 1) % Most] = new Piece { A = last[wheel] - lastSide[wheel], B = last[wheel] + lastSide[wheel], C = where - side, D = where + side, Born = now, Hue = c };
            last[wheel] = where; lastSide[wheel] = side;
        }

        public void Throw(Vector3 from, Vector3 vel, float size, float lasts, Color c)
        {
            var p = puffs[nextPuff = (nextPuff + 1) % Puffs];
            p.At = from; p.Vel = vel; p.Size = size; p.Lasts = lasts; p.Hue = c; p.T = 0f; p.Luck = Random.value;
        }

        /// <summary>For this picture only.</summary>
        public void Ring(Vector3 where, float size, Color c) => rings.Add((where, size, c));

        public void Show(Transform eye, float dt)
        {
            now += dt;
            Begin();
            for (int i = 0; i < Most; i++)
            {
                ref var p = ref pieces[i];
                float a = p.Hue.a * Mathf.Clamp01((Stays - (now - p.Born)) * 0.4f);
                if (a > 0.01f) Four(p.A, p.B, p.C, p.D, new Color(p.Hue.r, p.Hue.g, p.Hue.b, a), 0f, 0f);
            }
            foreach (var r in rings) Four(r.At + new Vector3(-r.Size, 0f, -r.Size), r.At + new Vector3(r.Size, 0f, -r.Size), r.At + new Vector3(-r.Size, 0f, r.Size), r.At + new Vector3(r.Size, 0f, r.Size), r.Hue, 2f, 0f);
            rings.Clear();
            End(flat);
            Begin();
            Vector3 right = eye.right, up = eye.up;
            foreach (var p in puffs)
            {
                if (p.T >= p.Lasts) continue;
                p.T += dt;
                p.At += p.Vel * dt; p.Vel *= Mathf.Max(0f, 1f - 2.2f * dt);
                float u = p.T / p.Lasts, s = p.Size * Mathf.Lerp(0.5f, 1.6f, Mathf.Sqrt(Mathf.Clamp01(u))), a = p.Hue.a * Mathf.Clamp01(u * 9f) * (1f - u) * (1f - u * 0.4f);
                if (a > 0.01f) Four(p.At - right * s - up * s, p.At + right * s - up * s, p.At - right * s + up * s, p.At + right * s + up * s, new Color(p.Hue.r, p.Hue.g, p.Hue.b, a), 1f, p.Luck);
            }
            End(dust);
        }

        void Begin() { at.Clear(); hue.Clear(); uv.Clear(); corners.Clear(); }
        void Four(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, float kind, float luck)
        {
            int n = at.Count;
            at.Add(a); at.Add(b); at.Add(c); at.Add(d);
            Color32 q = col; hue.Add(q); hue.Add(q); hue.Add(q); hue.Add(q);
            uv.Add(new Vector4(0f, 0f, kind, luck)); uv.Add(new Vector4(1f, 0f, kind, luck)); uv.Add(new Vector4(0f, 1f, kind, luck)); uv.Add(new Vector4(1f, 1f, kind, luck));
            corners.Add(n); corners.Add(n + 2); corners.Add(n + 1); corners.Add(n + 1); corners.Add(n + 2); corners.Add(n + 3);
        }
        void End(Mesh m)
        {
            m.Clear();
            m.SetVertices(at); m.SetColors(hue); m.SetUVs(0, uv); m.SetTriangles(corners, 0);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 60f);
        }

        public void Destroy() { Object.Destroy(flat); Object.Destroy(dust); }
    }
}
