using System;
using System.Collections.Generic;
using HalfPipe.Sim;
using UnityEngine;

namespace HalfPipe
{
    /// <summary>The pipe with its rails and hoops, the towers beside it and the gates, in pieces of 200 units that come and go.</summary>
    public sealed class HalfRoad
    {
        const float Piece = 200f, R = Track.R;
        const int Sides = 120, Behind = 1, Ahead = 6;

        sealed class Part { public GameObject Go; public Mesh Mesh; public Vector3 From; public int Which = -1; }
        sealed class Door { public GameObject Go; public Mesh Mesh; public Vector3 At; public Quaternion Turn; }

        readonly Transform parent;
        readonly Material paint;
        readonly Part[] parts = new Part[Behind + Ahead + 1];
        readonly Door[] doors = new Door[Track.Gates.Length];
        readonly HalfHeap heap = new HalfHeap();
        /// <summary>The towers beside each piece, once somebody has asked.</summary>
        struct Tower { public Vector3 At; public float Wide, Top, Low, Yaw; }
        readonly List<Tower>[] towers = new List<Tower>[(int)(Track.Long / Piece) + 5];

        public HalfRoad(Transform parent, Material paint)
        {
            this.parent = parent; this.paint = paint;
            for (int i = 0; i < parts.Length; i++) parts[i] = new Part();
        }

        /// <summary>What is seen from here. all: even if that takes a while.</summary>
        public void Draw(float s, float time, bool[] broken, Vector3 zero, bool all)
        {
            int now = Mathf.FloorToInt(s / Piece), first = Mathf.Max(0, now - Behind), last = Mathf.Min(towers.Length - 1, now + Ahead);
            for (int k = first; k <= last; k++)
            {
                var part = parts[k % parts.Length];
                if (part.Which == k) continue;
                Make(part, k);
                if (!all) break; // one in a frame, the nearest first
            }
            foreach (var part in parts)
            {
                if (part.Go == null) continue;
                part.Go.SetActive(part.Which >= first && part.Which <= last);
                part.Go.transform.localPosition = part.From - zero;
            }
            for (int i = 0; i < doors.Length; i++)
            {
                var g = Track.Gates[i];
                bool there = !broken[i] && g.S > s - 60f && g.S < s + 1150f;
                if (!there) { if (doors[i] != null) doors[i].Go.SetActive(false); continue; }
                var d = doors[i] ?? (doors[i] = Door_(g));
                d.Go.SetActive(true);
                d.Go.transform.localPosition = d.At - zero;
                d.Go.transform.localRotation = d.Turn * Quaternion.AngleAxis(g.At(0, time), Vector3.forward);
            }
        }

        Door Door_(Gate g)
        {
            Track.At(g.S, out var p, out var t, out var u, out _);
            heap.Clear();
            const int n = 24;
            const float inner = R * 0.34f, deep = 1.6f;
            var k = new Vector4(0f, 0f, 0f, (float)Kind.Gate);
            for (int b = 0; b < g.Halves.Length; b++)
            {
                float middle = b * 360f / g.Halves.Length, h = g.Halves[b];
                Vector3 P(int i, float r, float z) { float a = (middle - h + 2f * h * i / n) * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a) * r, -Mathf.Cos(a) * r, z); }
                for (int i = 0; i < n; i++)
                {
                    heap.Flat(P(i, R, 0f), P(i + 1, R, 0f), P(i + 1, inner, 0f), P(i, inner, 0f), k);
                    heap.Flat(P(i, inner, 0f), P(i + 1, inner, 0f), P(i + 1, inner, deep), P(i, inner, deep), k);
                }
            }
            var mesh = heap.Into(null);
            return new Door { Mesh = mesh, Go = HalfLook.Thing(parent, "Gate", mesh, paint), At = p, Turn = Quaternion.LookRotation(t, u) };
        }

        void Make(Part part, int k)
        {
            part.Which = k;
            float from = k * Piece, to = from + Piece;
            part.From = Track.P[(int)(from / Track.Step)];
            var zero = part.From;
            Vector3 Point(float s, float a, float r) => Track.Point(s, a, r) - zero;
            heap.Clear();

            // The pipe: the same corners all the way, so that those over the edge fall together
            const float step = 4f;
            int rows = Mathf.RoundToInt(Piece / step);
            for (int i = 0; i <= rows; i++)
            {
                float s = from + i * step, reach = Track.Reach(s), shut = Track.Tunnel(s);
                Track.At(s, out var p, out _, out var u, out var n);
                for (int j = 0; j <= Sides; j++)
                {
                    float a = Mathf.Clamp(-180f + j * 360f / Sides, -reach, reach), sin = Mathf.Sin(a * Mathf.Deg2Rad), cos = Mathf.Cos(a * Mathf.Deg2Rad);
                    heap.Corner(p - u * (cos * R) + n * (sin * R) - zero, u * cos - n * sin, new Vector4(a, s, shut, (float)Kind.Pipe));
                }
            }
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < Sides; j++)
                {
                    int a = i * (Sides + 1) + j, b = a + Sides + 1;
                    float reach = Mathf.Max(Track.Reach(from + i * step), Track.Reach(from + (i + 1) * step));
                    if (Mathf.Abs(-180f + (j + 0.5f) * 360f / Sides) < reach + 1.5f) heap.Four(a, a + 1, b + 1, b);
                }

            // A square bar from each of these to the next: how far along, how far round, how far out
            var before = new Vector3[4]; var here = new Vector3[4];
            void Bar(int many, Func<int, Vector3> place, bool hoop, float w, float h)
            {
                bool started = false;
                for (int i = 0; i < many; i++)
                {
                    var q = place(i);
                    if (q.x < 0f && !hoop) { started = false; continue; }
                    if (hoop) { here[0] = Point(q.x, q.y, q.z); here[1] = Point(q.x, q.y, q.z + h); here[2] = Point(q.x + w, q.y, q.z + h); here[3] = Point(q.x + w, q.y, q.z); }
                    else { float d = w / R * Mathf.Rad2Deg; here[0] = Point(q.x, q.y - d, q.z - h * 0.5f); here[1] = Point(q.x, q.y + d, q.z - h * 0.5f); here[2] = Point(q.x, q.y + d, q.z + h * 0.5f); here[3] = Point(q.x, q.y - d, q.z + h * 0.5f); }
                    var k4 = new Vector4(q.y, q.x, Track.Tunnel(q.x) > 0.5f ? 1f : 0f, (float)Kind.Rail);
                    if (started) for (int e = 0; e < 4; e++) heap.Flat(before[e], before[(e + 1) % 4], here[(e + 1) % 4], here[e], k4);
                    (before, here) = (here, before);
                    started = true;
                }
            }
            for (int side = -1; side <= 1; side += 2)
                Bar(41, i => { float s = from + i * 5f, reach = Track.Reach(s); return reach < 178f ? new Vector3(s, side * (reach + 1.5f), R - 0.1f) : new Vector3(-1f, 0f, 0f); }, false, 0.35f, 0.8f);
            for (float s = from; s < to - 1f; s += 50f)
            {
                float shut = Track.Tunnel(s + 5f), at = s;
                if (shut > 0.95f) Bar(61, i => new Vector3(at, -180f + 6f * i, R - 0.3f), true, 1f, 0.28f);
                else if (shut < 0.01f && Mathf.RoundToInt(s) % 200 == 0) Bar(61, i => new Vector3(at, 84f + 3.2f * i, R + 1.5f), true, 2.6f, 1.6f);
            }

            foreach (var w in Towers(k))
            {
                Vector3 Q(int i, float y) { float a = w.Yaw + Mathf.PI / 4f + i * Mathf.PI / 2f, wide = w.Wide * 0.7f * (y == w.Top ? 0.8f : 1f); return new Vector3(w.At.x + Mathf.Sin(a) * wide, y, w.At.z + Mathf.Cos(a) * wide) - zero; }
                Vector4 low = new Vector4(k * Piece, w.Low, 0f, (float)Kind.Tower), top = new Vector4(k * Piece, w.Top, 0f, (float)Kind.Tower), roof = new Vector4(k * Piece, 0.1f, 0f, (float)Kind.Tower);
                var white = new Color32(255, 255, 255, 0);
                for (int f = 0; f < 4; f++) heap.Flat(Q(f, w.Low), Q(f + 1, w.Low), Q(f + 1, w.Top), Q(f, w.Top), low, low, top, top, white);
                heap.Flat(Q(0, w.Top), Q(1, w.Top), Q(2, w.Top), Q(3, w.Top), roof);
            }
            part.Mesh = heap.Into(part.Mesh);
            if (part.Go == null) part.Go = HalfLook.Thing(parent, "Pipe", part.Mesh, paint);
        }

        /// <summary>Nine to a piece, but none in the way of the track.</summary>
        List<Tower> Towers(int k)
        {
            if (towers[k] != null) return towers[k];
            var list = towers[k] = new List<Tower>();
            var dice = Track.Dice(k * 77 + 5);
            float Next() => (float)dice();
            for (int i = 0; i < 9; i++)
            {
                Track.At(k * Piece + Next() * Piece, out var p, out var t, out _, out var n);
                float side = Next() < 0.5f ? -1f : 1f, d = 40f + Next() * Next() * 210f, w = 7f + Next() * 15f;
                var c = p + new Vector3(n.x, 0f, n.z).normalized * (side * d);
                float top = c.y - 30f + Next() * 105f, near = w * 0.8f + R + 8f;
                bool free = true;
                for (int j = 0; j < Track.P.Length && free; j += 3)
                {
                    float x = Track.P[j].x - c.x, z = Track.P[j].z - c.z;
                    if (x * x + z * z < near * near && Track.P[j].y < top + R + 8f) free = false;
                }
                if (free) list.Add(new Tower { At = c, Wide = w, Top = top, Low = c.y - 330f, Yaw = Mathf.Atan2(t.x, t.z) });
            }
            return list;
        }

        public void Destroy()
        {
            foreach (var p in parts) if (p.Mesh != null) UnityEngine.Object.Destroy(p.Mesh);
            foreach (var d in doors) if (d != null) UnityEngine.Object.Destroy(d.Mesh);
        }
    }
}
