using System;
using UnityEngine;

namespace Crunch
{
    /// <summary>What a god does at a moment, as they see it themselves: x to their left, z ahead.</summary>
    public struct Gesture
    {
        /// <summary>Which way they push their galaxy, and where they aim.</summary>
        public Vector2 Push, Aim;
        /// <summary>0 to 1: how far they have wound up to throw, that they have just thrown, that they have just used a power, how far gone they are.</summary>
        public float Wind, Threw, Cast, Gone;
    }

    /// <summary>
    /// A god who sits cross-legged above a galaxy and moves it by hand: which way the hands push, how they wind up and throw, both arms up
    /// for a power, and the sash that floats round them. It thinks in the measures of the mock-up (gods.js), in which z points at whoever
    /// looks; what goes to the shader is turned round.
    /// </summary>
    public sealed class CrunchGod
    {
        public const float Size = 2.95f;
        const int Hips = 0, Waist = 1, Chest = 2, Head = 3, UL = 4, UR = 8, N = (int)Bone.Count;

        readonly Build b;
        readonly Vector3[] joints, rest = new Vector3[N], at = new Vector3[N];
        readonly Quaternion[] turn = new Quaternion[N], own = new Quaternion[N];
        readonly Vector4[] rows = new Vector4[N * 3];
        readonly MeshFilter shape;
        readonly GameObject body, veil;
        readonly Material skin, silk;
        readonly Mesh sash;
        readonly int god;
        Vector3 lean, left = new Vector3(1f, 1f, 1f), right = new Vector3(-1f, 1f, 1f), drag, place;
        Quaternion faces = Quaternion.identity;
        float open = 1f, clock;

        const int Long = 160;
        readonly Vector3[] silkAt = new Vector3[Long * 2], silkNormal = new Vector3[Long * 2];

        public CrunchGod(Transform parent, int god)
        {
            this.god = god;
            b = CrunchShapes.Of(god);
            joints = CrunchShapes.Joints(b);
            for (int i = 0; i < N; i++) { int up = CrunchShapes.Above[i]; rest[i] = up < 0 ? joints[i] : joints[i] - joints[up]; own[i] = turn[i] = Quaternion.identity; }
            skin = CrunchLook.Get("CrunchGod"); silk = CrunchLook.Get("CrunchGlow");
            skin.SetVector("_Team", CrunchLook.Team[god]); silk.SetVector("_Team", CrunchLook.Team[god]);
            silk.SetFloat("_Kind", (float)Glow.Sash); silk.renderQueue = 3010;
            body = CrunchLook.Thing(parent, "God", null, skin); shape = body.GetComponent<MeshFilter>();
            sash = new Mesh { name = "Sash", hideFlags = HideFlags.DontSave };
            sash.MarkDynamic();
            veil = CrunchLook.Thing(parent, "Sash", sash, silk);
            var corners = new int[(Long - 1) * 6];
            for (int i = 0; i < Long - 1; i++) { int a = i * 2, c = i * 6; corners[c] = a; corners[c + 1] = a + 1; corners[c + 2] = a + 2; corners[c + 3] = a + 1; corners[c + 4] = a + 3; corners[c + 5] = a + 2; }
            sash.SetVertices(silkAt); sash.SetNormals(silkNormal); sash.SetTriangles(corners, 0);
            sash.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Quaternion Round(float x, float y, float z) => Quaternion.AngleAxis(x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(z * Mathf.Rad2Deg, Vector3.forward);

        /// <param name="where">In the world, what they sit on.</param>
        /// <param name="yaw">Which way they look, in radians: 0 is at the camera.</param>
        /// <param name="gone">How much of them is left: 0 all, 1 nothing.</param>
        public void Draw(Vector3 where, float yaw, Gesture g, float gone, float dt)
        {
            bool there = gone < 1f && (shape.sharedMesh != null || (shape.sharedMesh = CrunchShapes.Get(god)) != null);
            if (body.activeSelf != there) { body.SetActive(there); veil.SetActive(there); }
            if (!there) return;
            clock += dt;
            place = V(where.x, where.y, -where.z); faces = Quaternion.AngleAxis(yaw * Mathf.Rad2Deg, Vector3.up);
            Pose(g, dt);
            for (int i = 0; i < N; i++)
            {
                // From where it was drawn to where the bone is now, and into Unity's world, in which z points the other way
                var q = faces * turn[i];
                Vector3 x = q * Vector3.right * Size, y = q * Vector3.up * Size, z = q * Vector3.forward * -Size, o = place + faces * at[i] * Size - (x * joints[i].x + y * joints[i].y - z * joints[i].z);
                rows[i * 3] = new Vector4(x.x, y.x, z.x, o.x); rows[i * 3 + 1] = new Vector4(x.y, y.y, z.y, o.y); rows[i * 3 + 2] = new Vector4(-x.z, -y.z, -z.z, -o.z);
            }
            skin.SetVectorArray("_Bones", rows);
            skin.SetFloat("_Fade", gone * 1.1f); silk.SetVector("_Power", new Vector4(0f, gone > 0f ? gone * 1.05f : -1f, 0f, 0f));
            Silk(g, dt);
        }

        void Pose(Gesture s, float dt)
        {
            float e = 1f - Mathf.Exp(-dt * 9f), e2 = 1f - Mathf.Exp(-dt * 5f), arm = 1.7f * b.Arm, y = b.Chest, breath = Mathf.Sin(clock * 1.7f + god * 4f);
            float much = Mathf.Min(1f, s.Push.magnitude), px = s.Push.x, pz = s.Push.y, ax = s.Aim.x, az = s.Aim.y;
            lean = Vector3.Lerp(lean, V(px * 0.3f - ax * 0.18f * s.Wind + ax * s.Threw * 0.4f, 0f, pz * 0.34f - az * 0.16f * s.Wind + az * s.Threw * 0.4f), e2);
            // At rest their palms float above their knees, as if they lay on the galaxy
            Vector3 l = V(b.Shoulder + 0.42f * arm, y - 0.62f * b.Arm + breath * 0.05f, 0.5f * arm), r = V(-b.Shoulder - 0.42f * arm, y - 0.62f * b.Arm - breath * 0.05f, 0.5f * arm);
            float opened = 1f, bend = 0.15f;
            if (much > 0.05f) // both hands shove the galaxy that way
            {
                float c = Mathf.Sin(clock * 5f) * 0.06f, w = (0.3f + 0.25f * (1f - Mathf.Abs(px))) * b.Arm;
                var to = V(px, 0f, pz) * (arm * 0.86f);
                l = Vector3.Lerp(l, V(to.x + w, y - 0.3f + c + (px > 0f ? 0f : 0.12f), to.z + 0.42f), much); r = Vector3.Lerp(r, V(to.x - w, y - 0.3f - c + (px < 0f ? 0f : 0.12f), to.z + 0.42f), much);
                bend = 0.15f + 0.95f * much;
            }
            bool byRight = ax <= 0f; // the hand on that side throws
            if (s.Wind > 0f)
            {
                float w = Mathf.Min(1f, s.Wind * 2.5f);
                Vector3 back = V(-ax * 0.75f * arm, y + 0.75f * b.Arm + Mathf.Sin(clock * 14f) * 0.03f * s.Wind, -az * 0.6f * arm - 0.1f), ahead = V(ax * arm * 0.85f, y - 0.1f, az * arm * 0.8f + 0.2f);
                if (byRight) { r = Vector3.Lerp(r, back, w); l = Vector3.Lerp(l, ahead, w * 0.8f); } else { l = Vector3.Lerp(l, back, w); r = Vector3.Lerp(r, ahead, w * 0.8f); }
                opened = 1f - w * 0.85f;
            }
            if (s.Threw > 0f) { var to = V(ax * arm * 1.05f, y + 0.06f, az * arm * 1.05f); float w = Mathf.Min(1f, s.Threw * 1.6f); if (byRight) r = Vector3.Lerp(r, to, w); else l = Vector3.Lerp(l, to, w); }
            if (s.Cast > 0f) { float w = Mathf.Min(1f, s.Cast * 1.8f); l = Vector3.Lerp(l, V(b.Shoulder + 0.5f * arm, y + 0.98f * b.Arm, 0.15f), w); r = Vector3.Lerp(r, V(-b.Shoulder - 0.5f * arm, y + 0.98f * b.Arm, 0.15f), w); }
            if (s.Gone > 0f) { l = Vector3.Lerp(l, V(b.Shoulder + 0.7f * arm, y + 0.2f, -0.3f), s.Gone); r = Vector3.Lerp(r, V(-b.Shoulder - 0.7f * arm, y + 0.2f, -0.3f), s.Gone); }
            float fast = s.Threw > 0.5f ? 1f - Mathf.Exp(-dt * 26f) : e;
            left = Vector3.Lerp(left, l, fast); right = Vector3.Lerp(right, r, fast);
            open += (opened - open) * (opened > open ? 1f - Mathf.Exp(-dt * 24f) : e);

            own[Hips] = Round(lean.z * 0.4f, 0f, -lean.x * 0.4f); own[Waist] = Round(lean.z * 0.6f, lean.x * 0.25f, -lean.x * 0.6f); own[Chest] = Round(lean.z * 0.5f + breath * 0.015f, lean.x * 0.3f, -lean.x * 0.5f);
            own[Head] = Round(-lean.z * 0.9f + (s.Cast > 0f ? -0.35f * Mathf.Min(1f, s.Cast * 2f) : 0.08f) - s.Gone * 0.4f, 0f, lean.x * 0.8f);
            Hang(0, UL);
            Reach(UL, 1f, left, bend); Reach(UR, -1f, right, bend);
            float shut = (1f - open) * 1.9f;
            own[UL + 3] = Round(0f, 0f, 0.05f - shut); own[UR + 3] = Round(0f, 0f, shut - 0.05f);
            Hang(UL, N);
        }

        /// <summary>Every bone hangs on the one above it.</summary>
        void Hang(int from, int to)
        {
            for (int i = from; i < to; i++) { int up = CrunchShapes.Above[i]; if (up < 0) { at[i] = rest[i]; turn[i] = own[i]; } else { at[i] = at[up] + turn[up] * rest[i]; turn[i] = turn[up] * own[i]; } }
        }

        /// <summary>Puts the wrist of one side there, with the elbow hanging down.</summary>
        void Reach(int o, float m, Vector3 to, float bend)
        {
            float l1 = 0.88f * b.Arm, l2 = 0.84f * b.Arm;
            var t = Quaternion.Inverse(turn[Chest]) * (to - at[Chest]) - rest[o];
            float d = Mathf.Clamp(t.magnitude, 0.35f, (l1 + l2) * 0.985f);
            var dir = t.normalized; t = dir * d;
            var side = V(m * 0.55f, -1f, -0.45f).normalized; side = (side - dir * Vector3.Dot(side, dir)).normalized;
            float cos = (l1 * l1 + d * d - l2 * l2) / (2f * l1 * d);
            var elbow = dir * (cos * l1) + side * (Mathf.Sqrt(Mathf.Max(0f, 1f - cos * cos)) * l1);
            Quaternion q1 = Along(m, elbow.normalized, side), q2 = Along(m, (t - elbow).normalized, side);
            own[o] = q1; own[o + 1] = Quaternion.Inverse(q1) * q2; own[o + 2] = Round(0f, 0f, bend * m);
        }

        /// <summary>Turns an arm, which was drawn straight out to its side, along x, with what was below it towards down.</summary>
        static Quaternion Along(float m, Vector3 x, Vector3 down)
        {
            x *= m;
            var y = -down; y = (y - x * Vector3.Dot(y, x)).normalized;
            return Quaternion.LookRotation(Vector3.Cross(x, y), y);
        }

        // ---- The sash hangs over both forearms, goes up behind the head in an arch, and its ends drift

        readonly Vector3[] knots = new Vector3[12];

        void Silk(Gesture s, float dt)
        {
            drag = Vector3.Lerp(drag, V(-s.Push.x, 0f, -s.Push.y), 1f - Mathf.Exp(-dt * 3f));
            var d = drag;
            float k = b.Arm, w = b.Shoulder, top = b.Chest + 1.75f;
            float W(float a, float f) => Mathf.Sin(clock * f + a) * 0.16f * k;
            Vector3 l = at[UL + 1], r = at[UR + 1];
            knots[0] = V(l.x + 0.9f * k + d.x * 1.6f + W(1f, 1.1f), 0.1f + W(2f, 1.4f), l.z - 1.3f * k + d.z * 1.3f); knots[1] = V(l.x + 0.75f * k + d.x * 0.9f, l.y - 0.9f * k + W(3f, 1.7f), l.z - 0.5f * k + d.z * 0.8f);
            knots[2] = V(l.x + 0.2f * k, l.y - 0.35f * k, l.z + 0.1f); knots[3] = V(l.x + 0.16f * k, l.y + 0.16f * k, l.z - 0.05f);
            knots[4] = V(w + 1.15f * k + d.x * 0.4f + W(4f, 1.3f), (l.y + top) / 2f + 0.1f, -0.55f + d.z * 0.3f); knots[5] = V(0.75f * k + d.x * 0.7f, top + W(5f, 0.9f), -0.85f + d.z * 0.6f);
            knots[6] = V(-0.75f * k + d.x * 0.7f, top + W(6f, 1f), -0.85f + d.z * 0.6f); knots[7] = V(-w - 1.15f * k + d.x * 0.4f + W(7f, 1.2f), (r.y + top) / 2f + 0.1f, -0.55f + d.z * 0.3f);
            knots[8] = V(r.x - 0.16f * k, r.y + 0.16f * k, r.z - 0.05f); knots[9] = V(r.x - 0.2f * k, r.y - 0.35f * k, r.z + 0.1f);
            knots[10] = V(r.x - 0.75f * k + d.x * 0.9f, r.y - 0.9f * k + W(8f, 1.6f), r.z - 0.5f * k + d.z * 0.8f); knots[11] = V(r.x - 0.9f * k + d.x * 1.6f + W(9f, 1.2f), 0.1f + W(10f, 1.3f), r.z - 1.3f * k + d.z * 1.3f);
            for (int i = 0; i < Long; i++)
            {
                float u = i / (Long - 1f);
                Vector3 p = Curve(u), along = (Curve(Mathf.Min(1f, u + 0.002f)) - Curve(Mathf.Max(0f, u - 0.002f))).normalized;
                var across = Vector3.Cross(Vector3.Cross(V(Mathf.Sin(u * 9f + clock) * 0.5f, Mathf.Cos(u * 11f - clock * 1.2f) * 0.5f, 1f), along), along).normalized;
                float half = 0.15f * k * Mathf.Min(1f, Mathf.Min(u, 1f - u) * 9f + 0.06f);
                var n = faces * Vector3.Cross(along, across); n.z = -n.z;
                for (int e = 0; e < 2; e++) { var q = place + faces * (p + across * (e == 0 ? -half : half)) * Size; q.z = -q.z; silkAt[i * 2 + e] = q; silkNormal[i * 2 + e] = n; }
            }
            sash.SetVertices(silkAt); sash.SetNormals(silkNormal);
        }

        /// <summary>A smooth way through all knots that never makes a loop, however close two of them are.</summary>
        Vector3 Curve(float u)
        {
            float f = u * (knots.Length - 1); int i = Mathf.Min(knots.Length - 2, (int)f); f -= i;
            Vector3 p1 = knots[i], p2 = knots[i + 1], p0 = i > 0 ? knots[i - 1] : p1 * 2f - p2, p3 = i < knots.Length - 2 ? knots[i + 2] : p2 * 2f - p1;
            float a = Mathf.Max(1e-3f, Mathf.Sqrt((p1 - p0).magnitude)), c = Mathf.Max(1e-3f, Mathf.Sqrt((p2 - p1).magnitude)), e = Mathf.Max(1e-3f, Mathf.Sqrt((p3 - p2).magnitude));
            Vector3 t1 = ((p1 - p0) / a - (p2 - p0) / (a + c) + (p2 - p1) / c) * c, t2 = ((p2 - p1) / c - (p3 - p1) / (c + e) + (p3 - p2) / e) * c;
            return p1 + t1 * f + (p1 * -3f + p2 * 3f - t1 * 2f - t2) * (f * f) + (p1 * 2f - p2 * 2f + t1 + t2) * (f * f * f);
        }

        public void Destroy() { UnityEngine.Object.Destroy(sash); UnityEngine.Object.Destroy(skin); UnityEngine.Object.Destroy(silk); }
    }
}
