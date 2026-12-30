using System;
using UnityEngine;

namespace Scrap.Sim
{
    /// <summary>
    /// What has come off: plates, wheels, teeth, nuts. Each is a rigid box of its own that falls, tumbles, gets kicked by the robots
    /// and comes to rest. It pushes nobody back, so it isn't sent: each machine has its own.
    /// </summary>
    public sealed class Litter
    {
        public struct Piece
        {
            public bool On, Rests;
            /// <summary>What it is, for whoever draws it: see Shed.</summary>
            public int Kind, Who, What;
            public Vector3 At, Vel, Spin, Half;
            public Quaternion Turn;
            public float Age, Mass;
        }

        public const int Plate = 0, Square = 1, Wheel = 2, Weapon = 3, Nut = 4, Shard = 5;
        public readonly Piece[] All = new Piece[90];
        int next;

        public int Shed(int kind, int who, int what, Vector3 at, Quaternion turn, Vector3 half, float mass, Vector3 vel, Vector3 spin)
        {
            // The oldest small thing makes room.
            for (int i = 0; i < All.Length; i++)
            {
                int k = (next + i) % All.Length;
                if (All[k].On && All[k].Kind <= Weapon && i < All.Length - 1) continue;
                next = k + 1;
                All[k] = new Piece { On = true, Kind = kind, Who = who, What = what, At = at, Turn = turn, Half = half, Mass = mass, Vel = vel, Spin = Vector3.ClampMagnitude(spin, 45f) };
                return k;
            }
            return -1;
        }

        public void Clear() { for (int i = 0; i < All.Length; i++) All[i] = default; }

        public void Step(Box box, float dt)
        {
            float h = dt * 0.5f;
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < All.Length; i++) if (All[i].On) One(ref All[i], box, h);
        }

        static void One(ref Piece p, Box box, float h)
        {
            p.Age += h;
            if (p.Kind >= Nut && p.Age > 14f || p.At.y < -4f) { p.On = false; return; }
            // Somebody drives into it?
            for (int r = 0; r < 2; r++)
            {
                var o = box.Robots[r];
                float near = o.Spec.Reach + p.Half.magnitude;
                if ((p.At - o.At).sqrMagnitude > near * near || p.Age < 0.15f && p.Who == r) continue;
                Vector3 q = o.Local(p.At), half = p.Half;
                float deep = o.Spec.Depth(q, out int f) + Mathf.Min(half.x, Mathf.Min(half.y, half.z));
                if (deep <= 0f) continue;
                Vector3 n = o.Out(o.Spec.Normals[f]);
                if (n.y < -0.5f) n = o.Az; // from under it, it comes out in front
                float into = Vector3.Dot(o.VelAt(p.At) - p.Vel, n);
                if (into > 0f) { p.Vel += n * (into * 1.3f) + Vector3.up * Mathf.Min(1f, into * 0.2f); p.Spin += Vector3.Cross(Vector3.up, n) * into * 2f; }
                p.At += n * Mathf.Min(deep, 0.02f);
                p.Rests = false;
            }
            bool gone = box.PitOpen && Mathf.Abs(p.At.x) < Rules.PitHalf && Mathf.Abs(p.At.z) < Rules.PitHalf;
            if (p.Rests && !gone) return;
            p.Rests = false;
            p.Vel.y -= Rules.Gravity * h;
            Vector3 ax = p.Turn * Vector3.right, ay = p.Turn * Vector3.up, az = p.Turn * Vector3.forward, e = p.Half * 2f;
            // As heavy to turn as a box is, but never quite like a needle.
            float ix = 12f / Mathf.Max(0.0016f, e.y * e.y + e.z * e.z), iy = 12f / Mathf.Max(0.0016f, e.x * e.x + e.z * e.z), iz = 12f / Mathf.Max(0.0016f, e.x * e.x + e.y * e.y);
            Vector3 Twist(Vector3 t) => ax * (Vector3.Dot(ax, t) * ix) + ay * (Vector3.Dot(ay, t) * iy) + az * (Vector3.Dot(az, t) * iz);
            float floor = gone ? -Rules.PitDeep : 0f, lift = 0f;
            int down = 0;
            Vector3 vel = p.Vel, spin = p.Spin, aside = Vector3.zero;
            for (int c = 0; c < 8; c++)
            {
                Vector3 r = ax * ((c & 1) == 0 ? -p.Half.x : p.Half.x) + ay * ((c & 2) == 0 ? -p.Half.y : p.Half.y) + az * ((c & 4) == 0 ? -p.Half.z : p.Half.z), at = p.At + r;
                for (int wall = 0; wall < 3; wall++)
                {
                    Vector3 n;
                    float deep;
                    if (wall == 0) { n = Vector3.up; deep = floor - at.y; }
                    else if (wall == 1) { n = new Vector3(-Mathf.Sign(at.x), 0f, 0f); deep = Mathf.Abs(at.x) - Rules.Half; }
                    else { n = new Vector3(0f, 0f, -Mathf.Sign(at.z)); deep = Mathf.Abs(at.z) - Rules.Half; }
                    if (deep < 0f) continue;
                    if (wall == 0) { lift = Mathf.Max(lift, deep); down++; } else aside += n * Mathf.Min(deep, 0.02f);
                    Vector3 v = vel + Vector3.Cross(spin, r);
                    float into = -Vector3.Dot(v, n);
                    if (into <= 0f) continue;
                    Vector3 slide = v + n * into;
                    float push = into * (into > 0.7f ? 1.32f : 1f) / (1f + Vector3.Dot(Vector3.Cross(Twist(Vector3.Cross(r, n)), r), n));
                    float much = slide.magnitude;
                    Vector3 impulse = n * push;
                    if (much > 1e-4f)
                    {
                        Vector3 way = slide / much;
                        float most = much / (1f + Vector3.Dot(Vector3.Cross(Twist(Vector3.Cross(r, way)), r), way));
                        impulse -= way * Mathf.Min(most, push * (p.Kind == Wheel ? 0.25f : 0.45f));
                    }
                    vel += impulse;
                    spin += Twist(Vector3.Cross(r, impulse));
                }
            }
            p.At += aside; p.At.y += lift * 0.6f;
            p.Vel = vel; p.Spin = Vector3.ClampMagnitude(spin * (1f - 0.6f * h), 60f);
            p.At += p.Vel * h;
            Vector3 s = p.Spin * (h * 0.5f);
            Quaternion q0 = p.Turn, d = new Quaternion(s.x, s.y, s.z, 0f) * q0;
            float x = q0.x + d.x, y = q0.y + d.y, z = q0.z + d.z, w = q0.w + d.w, one = 1f / Mathf.Sqrt(x * x + y * y + z * z + w * w);
            p.Turn = new Quaternion(x * one, y * one, z * one, w * one);
            if (down > 1 && p.Vel.sqrMagnitude < 0.01f && p.Spin.sqrMagnitude < 0.25f && p.Age > 0.5f) p.Rests = true;
        }
    }
}
