using UnityEngine;
using static Robed.DressLook;
using P = Robed.DressPoses;

namespace Robed
{
    /// <summary>
    /// Turns a pose into bones: hands and feet go where they are asked to be, and elbows, knees, shoulders and hips follow. "L" is their
    /// leading side, which is on their right. A hand's or foot's number: 0 leading, 1 rear.
    /// </summary>
    public sealed class DressSkeleton
    {
        /// <summary>Down: how much it carries, 0 to 1.</summary>
        public struct Foot { public Vector3 At; public Quaternion Turn; public float Down; }

        const float Upper = 0.285f, Fore = 0.265f, Thigh = 0.42f, Shin = 0.42f;

        /// <summary>From the pose the shapes are made in to where it all is now, for the shaders: three rows a bone.</summary>
        public readonly Vector4[] Rows = new Vector4[Bones * 3];
        /// <summary>Where the bones themselves are.</summary>
        public readonly Vector3[] At = new Vector3[Bones];
        public readonly Quaternion[] Turn = new Quaternion[Bones];

        public Vector3 Head;
        public readonly Vector3[] Hands = new Vector3[2], Elbows = new Vector3[2], Toes = new Vector3[2], Hips = new Vector3[2], Knees = new Vector3[2], Ankles = new Vector3[2];

        // The hanging part of a wide sleeve swings on its own, and so do the ends of wide trousers: 0 and 1, 2 and 3
        readonly Vector3[] hang = { Vector3.down, Vector3.down, Vector3.down, Vector3.down }, swing = new Vector3[4], was = new Vector3[4];
        bool moved;
        float size;

        static Vector3 V(float[] p, int i) => new Vector3(p[i], p[i + 1], p[i + 2]);
        static Quaternion Angles(float[] p, int i) => Quaternion.Euler(p[i], p[i + 1], p[i + 2]);

        public void Fresh() { moved = false; for (int i = 0; i < 4; i++) { hang[i] = Vector3.down; swing[i] = Vector3.zero; } }

        void Set(int bone, Vector3 at, Quaternion turn)
        {
            At[bone] = at; Turn[bone] = turn;
            Vector3 x = turn * Vector3.right * size, y = turn * Vector3.up * size, z = turn * Vector3.forward * size;
            Vector4 a = Inverse[bone * 3], b = Inverse[bone * 3 + 1], c = Inverse[bone * 3 + 2];
            Rows[bone * 3] = a * x.x + b * y.x + c * z.x + new Vector4(0f, 0f, 0f, at.x);
            Rows[bone * 3 + 1] = a * x.y + b * y.y + c * z.y + new Vector4(0f, 0f, 0f, at.y);
            Rows[bone * 3 + 2] = a * x.z + b * y.z + c * z.z + new Vector4(0f, 0f, 0f, at.z);
        }

        /// <summary>Something that hangs down that way, with its front there.</summary>
        static Quaternion Frame(Vector3 way, Vector3 front)
        {
            var z = front - way * Vector3.Dot(front, way);
            if (z.sqrMagnitude < 0.000001f) z = Vector3.forward - way * way.z;
            return Quaternion.LookRotation(z.normalized, -way);
        }

        /// <summary>Half of the shortest turn from a to b, both of length 1.</summary>
        static Quaternion Halfway(Vector3 a, Vector3 b)
        {
            var h = a + b;
            if (h.sqrMagnitude < 0.0001f) return Quaternion.identity;
            h = (h.normalized + a).normalized;
            var c = Vector3.Cross(a, h);
            return new Quaternion(c.x, c.y, c.z, Vector3.Dot(a, h));
        }

        void Swing(int i, Vector3 at, float dt)
        {
            if (moved && dt > 0f)
            {
                var v = Vector3.ClampMagnitude((at - was[i]) / dt, 9f);
                swing[i] = (swing[i] + (Vector3.down - hang[i]) * (dt * 95f) - v * (dt * 5.5f)) * Mathf.Exp(-7f * dt);
                hang[i] = (hang[i] + swing[i] * dt).normalized;
            }
            was[i] = at;
        }

        /// <summary>From a to t by way of a joint that points to the pole.</summary>
        static (Vector3 Joint, Vector3 End, Vector3 Pole) Reach(Vector3 a, Vector3 t, float l1, float l2, Vector3 pole)
        {
            var d = t - a;
            float far = Mathf.Max(0.00001f, d.magnitude);
            d /= far;
            float most = l1 + l2, soft = far / most - 0.965f; // the last bit slowly: a joint that locks all at once is seen
            if (soft > 0f) far = most * (0.9985f - 0.0335f * Mathf.Exp(-soft / 0.0335f));
            far = Mathf.Max(far, Mathf.Abs(l1 - l2) + 0.06f);
            float c = (l1 * l1 + far * far - l2 * l2) / (2f * far), h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - c * c));
            var p = pole - d * Vector3.Dot(pole, d);
            if (p.sqrMagnitude < 0.000001f) p = Vector3.forward - d * d.z;
            p.Normalize();
            return (a + d * c + p * h, a + d * far, p);
        }

        public void Solve(float[] pose, Vector3 at, float face, float s, Foot[] feet, Vector3[] push, float dt)
        {
            size = s;
            var q = Quaternion.AngleAxis(face * Mathf.Rad2Deg, Vector3.up);
            Vector3 World(int i) => q * (V(pose, i) * s) + at;
            Quaternion hips = q * Angles(pose, P.HipTurn), chest = q * Angles(pose, P.Chest), spine = Quaternion.Slerp(hips, chest, 0.5f), head = q * Angles(pose, P.Head);
            float twist = Quaternion.Angle(head, chest) * Mathf.Deg2Rad;
            if (twist > 1.25f) head = Quaternion.Slerp(chest, head, 1.25f / twist);

            var pel = World(P.Hips);
            Vector3 Hip(int i) => pel + hips * (new Vector3(i == 0 ? 0.095f : -0.095f, -0.02f, 0f) * s);
            for (int n = 0; n < 3; n++)
                for (int i = 0; i < 2; i++)
                {
                    var foot = feet[i];
                    if (foot.Down <= 0f) continue;
                    var d = foot.At - Hip(i);
                    float l = d.magnitude, most = (Thigh + Shin) * s * 0.985f;
                    if (l > most) pel += d * ((l - most) / l * 0.8f * foot.Down);
                }

            Vector3 spi = pel + hips * new Vector3(0f, 0.1f * s, 0f), che = spi + spine * new Vector3(0f, 0.17f * s, 0f), nec = che + chest * (new Vector3(0f, 0.28f, -0.01f) * s);
            var neck = Quaternion.Slerp(chest, head, 0.5f);
            var hea = nec + neck * (new Vector3(0f, 0.07f, 0.005f) * s);
            Set(Pel, pel, hips); Set(Spi, spi, spine); Set(Che, che, chest); Set(Nec, nec, neck); Set(Hea, hea, head);
            Head = hea + head * (new Vector3(0f, 0.12f, 0.02f) * s);

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1f : -1f;
                int arm = i == 0 ? UaL : UaR, leg = i == 0 ? ThL : ThR;
                var hand = World(i == 0 ? P.HandL : P.HandR) + push[i];
                var shoulder = che + chest * (new Vector3(side * 0.185f, 0.2f, 0f) * s);
                var reach = hand - shoulder;
                float far = Mathf.Max(0.001f, reach.magnitude / s);
                shoulder += reach * (Mathf.Clamp01((far - 0.42f) / 0.16f) * 0.055f / far);
                var a = Reach(shoulder, hand, Upper * s, Fore * s, q * V(pose, i == 0 ? P.ElbowL : P.ElbowR));
                Vector3 up = (a.Joint - shoulder).normalized, fore = (a.End - a.Joint).normalized, front = -a.Pole;
                Quaternion q1 = Frame(up, front), q2 = Frame(fore, front);
                Set(arm, shoulder, q1); Set(arm + 1, a.Joint, q2);
                Set(ElL + i, a.Joint, Quaternion.Slerp(q1, q2, 0.5f));
                Set(SdL + i, shoulder, chest * Halfway(new Vector3(side * 0.70711f, -0.70711f, 0f), Quaternion.Inverse(chest) * up));
                int wrist = i == 0 ? P.WristL : P.WristR;
                var turn = q2 * Quaternion.AngleAxis(pose[wrist + 1], Vector3.up) * Quaternion.AngleAxis(pose[wrist], Vector3.right);
                Set(arm + 2, a.End, turn);
                Elbows[i] = a.Joint;
                Hands[i] = a.End + turn * new Vector3(0f, -0.075f * s, 0f);

                Swing(i, Vector3.Lerp(a.Joint, a.End, 0.75f), dt);
                var down = hang[i] - fore * Vector3.Dot(hang[i], fore);
                if (down.sqrMagnitude < 0.02f) down -= front * 0.2f;
                Set(i == 0 ? SwL : SwR, a.Joint, Frame(fore, -down.normalized));

                var f = feet[i];
                var hip = Hip(i);
                var g = Reach(hip, f.At, Thigh * s, Shin * s, q * V(pose, i == 0 ? P.KneeL : P.KneeR));
                Vector3 thigh = (g.Joint - hip).normalized, shin = (g.End - g.Joint).normalized;
                Quaternion q3 = Frame(thigh, g.Pole), q4 = Frame(shin, g.Pole);
                Set(leg, hip, q3); Set(leg + 1, g.Joint, q4); Set(leg + 2, g.End, f.Turn);
                Set(KnL + i, g.Joint, Quaternion.Slerp(q3, q4, 0.5f));
                Set(HpL + i, hip, hips * Halfway(Vector3.down, Quaternion.Inverse(hips) * thigh));
                Swing(2 + i, Vector3.Lerp(g.Joint, g.End, 0.8f), dt);
                var sags = hang[2 + i] - shin * Vector3.Dot(hang[2 + i], shin);
                Set(HmL + i, g.Joint, Frame((shin + sags * 0.25f).normalized, g.Pole)); // no further than there is room in it
                Hips[i] = hip; Knees[i] = g.Joint; Ankles[i] = g.End;
                Toes[i] = g.End + f.Turn * (new Vector3(0f, -0.03f, 0.09f) * s);
            }
            moved = true;
        }
    }
}
