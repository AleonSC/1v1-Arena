using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Crunch
{
    /// <summary>The bones of a god. The arms of the left side (their left) come first.</summary>
    public enum Bone { Hips, Waist, Chest, Head, UpperL, ForeL, HandL, FingersL, UpperR, ForeR, HandR, FingersR, Count }

    /// <summary>One of the soft shapes a god is made of: a cone with round ends (from A to B, R.x and R.y thick) or an egg (A is its middle, R its size).</summary>
    public struct Blob
    {
        public bool Egg, Cut;
        public Vector3 A, B, R;
        public Bone Bone;
        /// <summary>How softly it flows into the others.</summary>
        public float Soft;

        public float Far(float x, float y, float z)
        {
            x -= A.x; y -= A.y; z -= A.z;
            if (Egg)
            {
                float a = x / R.x, b = y / R.y, c = z / R.z, l = (float)Math.Sqrt(a * a + b * b + c * c), u = a / R.x, v = b / R.y, w = c / R.z, m = (float)Math.Sqrt(u * u + v * v + w * w);
                return m < 1e-5f ? -Math.Min(R.x, Math.Min(R.y, R.z)) : l * (l - 1f) / m;
            }
            float bx = B.x - A.x, by = B.y - A.y, bz = B.z - A.z, h = (x * bx + y * by + z * bz) / (bx * bx + by * by + bz * bz + 1e-9f);
            h = h < 0f ? 0f : h > 1f ? 1f : h;
            x -= bx * h; y -= by * h; z -= bz * h;
            return (float)Math.Sqrt(x * x + y * y + z * z) - (R.x + (R.y - R.x) * h);
        }
    }

    /// <summary>How somebody is built, next to the measures everything here was drawn in.</summary>
    public sealed class Build
    {
        public float Shoulder, Chest, Arm, Limb, Leg, Hand, Fat, Waist, Pec, Neck, Head, Lift;
        public static readonly Build Broad = new Build { Shoulder = 0.62f, Chest = 1.72f, Arm = 1f, Limb = 1.12f, Leg = 1f, Hand = 1.22f, Fat = 1f, Waist = 1f, Pec = 1f, Neck = 1.08f, Head = 1f, Lift = 1f };
        public static readonly Build Slim = new Build { Shoulder = 0.5f, Chest = 1.68f, Arm = 0.98f, Limb = 0.84f, Leg = 0.98f, Hand = 1.08f, Fat = 0.84f, Waist = 0.84f, Pec = 0.62f, Neck = 0.8f, Head = 0.95f, Lift = 1.04f };
    }

    /// <summary>A body on its way into a mesh. All of it can be made on other threads.</summary>
    public sealed class Body
    {
        public readonly List<Vector3> At = new List<Vector3>(), Normals = new List<Vector3>();
        public readonly List<Vector4> Own = new List<Vector4>(), Bones = new List<Vector4>(), Pulls = new List<Vector4>();
        public readonly List<Color32> Colors = new List<Color32>();
        public readonly List<int> Corners = new List<int>();

        public void Add(Body b)
        {
            int n = At.Count;
            At.AddRange(b.At); Normals.AddRange(b.Normals); Own.AddRange(b.Own); Bones.AddRange(b.Bones); Pulls.AddRange(b.Pulls); Colors.AddRange(b.Colors);
            foreach (int c in b.Corners) Corners.Add(c + n);
        }
    }

    /// <summary>
    /// The two gods, grown from blended shapes as in the mock-up (Mockups/BigCrunch/gods.js), whose numbers these are. Here z points out of
    /// their chest; only Mesh turns it round into Unity's world.
    /// </summary>
    public static class CrunchShapes
    {
        public static readonly int[] Above = { -1, 0, 1, 2, 2, 4, 5, 6, 2, 8, 9, 10 };
        static Task<Body>[] work;
        static readonly Mesh[] meshes = new Mesh[2];

        public static Build Of(int god) => god == 0 ? Build.Broad : Build.Slim;

        /// <summary>Where each bone begins.</summary>
        public static Vector3[] Joints(Build b)
        {
            var j = new Vector3[(int)Bone.Count];
            float y = b.Chest;
            j[0] = new Vector3(0f, 0.35f, 0f); j[1] = new Vector3(0f, 0.85f, 0f); j[2] = new Vector3(0f, y - 0.45f, 0f); j[3] = new Vector3(0f, y + 0.22f, 0f);
            for (int s = 0; s < 2; s++)
            {
                float m = s == 0 ? 1f : -1f; int o = s == 0 ? 4 : 8;
                j[o] = new Vector3(m * b.Shoulder, y, 0f); j[o + 1] = new Vector3(m * (b.Shoulder + 0.88f * b.Arm), y, 0f);
                j[o + 2] = new Vector3(m * (b.Shoulder + 1.72f * b.Arm), y, 0f); j[o + 3] = new Vector3(m * (b.Shoulder + 1.72f * b.Arm + 0.27f * b.Hand), y, 0f);
            }
            return j;
        }

        /// <summary>Begins with both, on other threads. They take a moment.</summary>
        public static void Prepare()
        {
            if (work != null) return;
            work = new[] { Task.Run(() => Make(0)), Task.Run(() => Make(1)) };
        }

        /// <summary>The mesh, or null as long as it isn't ready.</summary>
        public static Mesh Get(int god, bool wait = false)
        {
            if (meshes[god] != null) return meshes[god];
            Prepare();
            if (!wait && !work[god].IsCompleted) return null;
            var b = work[god].Result;
            var mesh = new Mesh { name = "God " + (god + 1), hideFlags = HideFlags.DontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            var at = new Vector3[b.At.Count]; var n = new Vector3[at.Length];
            for (int i = 0; i < at.Length; i++) { at[i] = new Vector3(b.At[i].x, b.At[i].y, -b.At[i].z); n[i] = new Vector3(b.Normals[i].x, b.Normals[i].y, -b.Normals[i].z); }
            mesh.SetVertices(at); mesh.SetNormals(n); mesh.SetColors(b.Colors); mesh.SetUVs(0, b.Own); mesh.SetUVs(1, b.Bones); mesh.SetUVs(2, b.Pulls);
            var corners = b.Corners.ToArray();
            for (int i = 0; i < corners.Length; i += 3) (corners[i + 1], corners[i + 2]) = (corners[i + 2], corners[i + 1]);
            mesh.SetTriangles(corners, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f); // its bones carry it about
            return meshes[god] = mesh;
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here but numbers

        static readonly Color32 skin = new Color32(0, 0, 0, 0);

        static Body Make(int god)
        {
            var b = Of(god);
            var j = Joints(b);
            bool fire = god == 0;
            var cloth = fire ? new Color32(0x5a, 0x12, 0x10, 140) : new Color32(0x0c, 0x1b, 0x52, 140);
            var hair = fire ? new Color32(0xff, 0xd0, 0x8a, 89) : new Color32(0xdf, 0xf2, 0xff, 89);
            var parts = new Func<Body>[]
            {
                () => Grow(Torso(b), 0.05f, skin, 0f), () => Grow(Arm(b, j, 1f), 0.036f, skin, 0f), () => Grow(Arm(b, j, -1f), 0.036f, skin, 0f),
                () => Grow(Legs(b, fire ? 1.15f : 1.1f), 0.05f, cloth, 0f), () => Grow(Feet(b), 0.034f, skin, 0f), () => Grow(Face(b), 0.021f, skin, 0f),
                () => Grow(fire ? Flame(b) : Long(b), 0.05f, hair, 0.4f), () => Finery(b, fire),
            };
            var made = new Body[parts.Length];
            Parallel.For(0, parts.Length, i => made[i] = parts[i]());
            var all = new Body();
            foreach (var m in made) all.Add(m);
            return all;
        }

        static Blob Cone(Vector3 a, Vector3 b, float ra, float rb, Bone bone, float soft = 0.12f) => new Blob { A = a, B = b, R = new Vector3(ra, rb, 0f), Bone = bone, Soft = soft };
        static Blob Egg(Vector3 c, Vector3 r, Bone bone, float soft = 0.1f, bool cut = false) => new Blob { Egg = true, A = c, R = r, Bone = bone, Soft = soft, Cut = cut };
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static List<Blob> Torso(Build b)
        {
            float w = b.Shoulder, y = b.Chest, f = b.Fat;
            var s = new List<Blob>
            {
                Egg(V(0f, 0.36f, -0.02f), V(0.44f * f + 0.06f, 0.34f, 0.36f * f + 0.02f), Bone.Hips), Egg(V(0f, 0.82f, 0f), V(0.35f * f * b.Waist, 0.42f, 0.27f * f), Bone.Waist, 0.2f),
                Cone(V(-w * 0.5f, y - 0.42f, 0f), V(w * 0.5f, y - 0.42f, 0f), 0.33f * f, 0.33f * f, Bone.Chest, 0.24f), Cone(V(-w * 0.72f, y - 0.06f, -0.03f), V(w * 0.72f, y - 0.06f, -0.03f), 0.2f * f, 0.2f * f, Bone.Chest, 0.2f),
            };
            foreach (float m in new[] { 1f, -1f })
            {
                s.Add(Egg(V(m * w * 0.42f, y - 0.27f, 0.2f * f), V(0.27f, 0.2f * b.Pec + 0.02f, 0.15f * b.Pec + 0.02f), Bone.Chest, 0.08f));
                s.Add(Cone(V(m * w * 0.75f, y - 0.05f, -0.02f), V(m * 0.1f, y + 0.24f, -0.03f), 0.1f, 0.1f, Bone.Chest, 0.16f));
                s.Add(Egg(V(m * w * 0.55f, y - 0.5f, -0.17f), V(0.22f, 0.4f, 0.14f), Bone.Chest, 0.16f));
            }
            if (b.Pec > 0.7f) for (int i = 0; i < 3; i++) foreach (float m in new[] { 1f, -1f }) s.Add(Egg(V(m * 0.1f, 0.98f - i * 0.17f, 0.235f * f - i * 0.008f), V(0.095f, 0.085f, 0.055f), Bone.Waist, 0.05f));
            s.Add(Cone(V(0f, y, -0.02f), V(0f, y + 0.3f, 0.02f), 0.155f * b.Neck, 0.145f * b.Neck, Bone.Head, 0.14f));
            return s;
        }

        static List<Blob> Arm(Build b, Vector3[] j, float m)
        {
            Bone o = m > 0f ? Bone.UpperL : Bone.UpperR, fore = o + 1, hand = o + 2, fingers = o + 3;
            float l = b.Limb, h = b.Hand;
            Vector3 a = j[(int)o], e = j[(int)fore], w = j[(int)hand];
            Vector3 Mid(Vector3 p, Vector3 q, float t, float dy, float dz) => V(p.x + (q.x - p.x) * t, p.y + dy, p.z + dz);
            var s = new List<Blob>
            {
                Egg(V(a.x - m * 0.02f, a.y + 0.01f, 0f), V(0.235f * l, 0.225f * l, 0.225f * l), o, 0.16f), Cone(a, e, 0.165f * l, 0.118f * l, o, 0.1f),
                Egg(Mid(a, e, 0.5f, 0.05f, 0.03f), V(0.27f, 0.135f * l, 0.14f * l), o, 0.08f), Egg(Mid(a, e, 0.55f, -0.05f, -0.03f), V(0.27f, 0.12f * l, 0.13f * l), o, 0.08f),
                Cone(e, w, 0.12f * l, 0.078f * l, fore, 0.09f), Egg(Mid(e, w, 0.3f, 0.02f, 0.02f), V(0.24f, 0.125f * l, 0.135f * l), fore, 0.08f),
            };
            float X(float t) => w.x + m * t * h;
            float y = w.y;
            s.Add(Egg(V(X(0.17f), y, 0.01f), V(0.17f * h, 0.062f * h, 0.135f * h), hand, 0.07f)); // the palm looks down
            var longs = new[] { 0.2f, 0.24f, 0.22f, 0.16f };
            for (int i = 0; i < 4; i++)
            {
                float z = (0.105f - i * 0.07f) * h, far = longs[i] * h, side = (1.5f - i) * 0.035f * h;
                Vector3 mid = V(X(0.28f) + m * far * 0.5f, y + 0.012f, z + side * 0.6f);
                s.Add(Cone(V(X(0.28f), y, z), mid, 0.036f * h, 0.033f * h, fingers, 0.025f));
                s.Add(Cone(mid, V(X(0.28f) + m * far, y - 0.01f, z + side), 0.033f * h, 0.024f * h, fingers, 0.012f));
            }
            s.Add(Cone(V(X(0.09f), y - 0.01f, 0.1f * h), V(X(0.2f), y - 0.02f, 0.23f * h), 0.045f * h, 0.038f * h, hand, 0.04f));
            s.Add(Cone(V(X(0.2f), y - 0.02f, 0.23f * h), V(X(0.32f), y - 0.02f, 0.27f * h), 0.037f * h, 0.026f * h, hand, 0.012f));
            return s;
        }

        /// <summary>Crossed, one shin in front of the other.</summary>
        static List<Blob> Legs(Build b, float puff)
        {
            var s = new List<Blob>();
            float l = b.Limb * puff, far = b.Leg;
            foreach (float m in new[] { 1f, -1f })
            {
                float fz = (m > 0f ? 1.02f : 0.74f) * far;
                Vector3 hip = V(m * 0.24f, 0.3f, 0.06f), knee = V(m * 1.2f * far, 0.2f, 0.62f * far), ankle = V(-m * 0.42f * far, 0.06f, fz);
                s.Add(Cone(hip, knee, 0.27f * l, 0.185f * l, Bone.Hips, 0.14f)); s.Add(Egg(knee + V(0f, 0.02f, 0f), V(0.2f * l, 0.185f * l, 0.2f * l), Bone.Hips, 0.08f));
                s.Add(Cone(knee, ankle, 0.175f * l, 0.1f * l, Bone.Hips, 0.07f)); s.Add(Egg(V(m * 0.62f * far, 0.12f, (knee.z + fz) / 2f - 0.02f), V(0.3f, 0.16f * l, 0.16f * l), Bone.Hips, 0.08f));
            }
            return s;
        }

        static List<Blob> Feet(Build b)
        {
            var s = new List<Blob>();
            float l = b.Leg, h = b.Hand;
            foreach (float m in new[] { 1f, -1f })
            {
                float fz = (m > 0f ? 1.02f : 0.74f) * l, x = -m * 0.42f * l, d = -m;
                s.Add(Egg(V(x + d * 0.02f, 0.05f, fz), V(0.12f * h, 0.1f * h, 0.11f * h), Bone.Hips, 0.05f));
                s.Add(Cone(V(x + d * 0.04f, 0.03f, fz + 0.02f), V(x + d * 0.36f * h, 0.02f, fz + 0.1f), 0.085f * h, 0.075f * h, Bone.Hips, 0.06f));
                for (int i = 0; i < 5; i++) s.Add(Egg(V(x + d * (0.46f - Math.Abs(i - 0.6f) * 0.022f) * h, 0.075f * h - i * 0.032f * h, fz + 0.13f + i * 0.006f), V(0.05f * h, (i > 0 ? 0.024f : 0.036f) * h, (i > 0 ? 0.026f : 0.038f) * h), Bone.Hips, 0.022f));
            }
            return s;
        }

        /// <summary>A place on the head, measured from its middle.</summary>
        static Vector3 On(Build b, float x, float up, float z) => V(x * b.Head, b.Chest + 0.22f + 0.5f * b.Head * b.Lift + up * b.Head, z * b.Head + 0.04f);

        static List<Blob> Face(Build b)
        {
            var s = new List<Blob>();
            float k = b.Head;
            void E(float x, float u, float z, float rx, float ry, float rz, float soft, bool cut = false) => s.Add(Egg(On(b, x, u, z), V(rx * k, ry * k, rz * k), Bone.Head, soft * k, cut));
            E(0f, 0.12f, -0.03f, 0.3f, 0.33f, 0.35f, 0.1f); E(0f, -0.1f, 0.09f, 0.225f, 0.27f, 0.22f, 0.13f); E(0f, -0.31f, 0.2f, 0.095f, 0.07f, 0.075f, 0.09f); // skull, face, chin
            foreach (float m in new[] { 1f, -1f })
            {
                E(m * 0.155f, -0.05f, 0.235f, 0.075f, 0.055f, 0.06f, 0.06f); E(m * 0.2f, -0.23f, 0.07f, 0.06f, 0.09f, 0.12f, 0.08f); E(m * 0.11f, 0.085f, 0.285f, 0.1f, 0.028f, 0.05f, 0.045f); // cheek, jaw, brow
                E(m * 0.108f, 0.02f, 0.335f, 0.066f, 0.042f, 0.05f, 0.05f, true); E(m * 0.108f, 0.018f, 0.268f, 0.056f, 0.04f, 0.05f, 0.012f); // where the eye lies, and its lids
                E(m * 0.3f, -0.02f, -0.02f, 0.035f, 0.09f, 0.06f, 0.03f);
            }
            s.Add(Cone(On(b, 0f, 0.06f, 0.31f), On(b, 0f, -0.07f, 0.375f), 0.028f * k, 0.04f * k, Bone.Head, 0.04f * k));
            E(0.032f, -0.085f, 0.345f, 0.027f, 0.023f, 0.03f, 0.02f); E(-0.032f, -0.085f, 0.345f, 0.027f, 0.023f, 0.03f, 0.02f);
            E(0f, -0.163f, 0.305f, 0.075f, 0.019f, 0.035f, 0.02f); E(0f, -0.198f, 0.3f, 0.062f, 0.022f, 0.036f, 0.02f); E(0f, -0.18f, 0.345f, 0.09f, 0.006f, 0.04f, 0.012f, true); // lips
            return s;
        }

        static List<Blob> Flame(Build b)
        {
            float k = b.Head;
            var s = new List<Blob> { Egg(On(b, 0f, 0.2f, -0.1f), V(0.335f * k, 0.32f * k, 0.35f * k), Bone.Head) };
            for (int i = 0; i < 11; i++)
            {
                float a = (i - 5) / 5f, x = a * 0.3f;
                s.Add(Cone(On(b, x * 0.8f, 0.36f - a * a * 0.2f, -0.08f), On(b, x * 2f, 0.92f - a * a * 0.62f + (i % 2) * 0.16f, -0.42f - (i % 3) * 0.12f), 0.14f * k, 0.012f, Bone.Head, 0.08f));
            }
            return s;
        }

        static List<Blob> Long(Build b)
        {
            float k = b.Head;
            var s = new List<Blob> { Egg(On(b, 0f, 0.19f, -0.09f), V(0.335f * k, 0.33f * k, 0.345f * k), Bone.Head) };
            float[] dx = { 0.06f, 0.1f, 0.06f, -0.02f }, dz = { 0.02f, 0.05f, 0.08f, 0.1f }, ra = { 0.15f, 0.16f, 0.14f, 0.1f }, rb = { 0.16f, 0.14f, 0.1f, 0.02f };
            foreach (float m in new[] { 1f, -1f })
            {
                var p = On(b, m * 0.28f, 0.1f, -0.08f);
                for (int i = 0; i < 4; i++) { var q = p + V(m * dx[i], -0.3f, -dz[i]); s.Add(Cone(p, q, ra[i], rb[i], i < 1 ? Bone.Head : Bone.Chest, 0.08f)); p = q; }
            }
            s.Add(Cone(On(b, 0f, 0.1f, -0.25f), V(0f, b.Chest - 0.55f, -0.42f), 0.25f, 0.09f, Bone.Chest));
            return s;
        }

        /// <summary>Their eyes, and what floats round their heads: a crown of splinters, or a ring of moons.</summary>
        static Body Finery(Build b, bool fire)
        {
            var o = new Body();
            var white = new Color32(255, 255, 255, 178);
            foreach (float m in new[] { 1f, -1f }) Ball(o, On(b, m * 0.108f, 0.014f, 0.283f), V(1.05f, 0.42f, 0.8f) * (0.05f * b.Head), 14, 10, new Color32(255, 255, 255, 255), 2.4f);
            if (fire)
                for (int i = 0; i < 9; i++)
                {
                    float a = (i - 4) / 4f * 1.25f, c = (float)Math.Cos(a), s = (float)Math.Sin(a), high = 0.07f * (1.9f - Math.Abs(a) * 0.5f), wide = 0.035f;
                    var mid = On(b, s * 0.78f, 0.3f + c * 0.72f, -0.25f);
                    Vector3 up = V(s, c, 0f) * high, right = V(c, -s, 0f) * wide, ahead = V(0f, 0f, wide);
                    foreach (var y in new[] { up, -up })
                        for (int k = 0; k < 4; k++)
                        {
                            Vector3 p = k == 0 ? right : k == 1 ? ahead : k == 2 ? -right : -ahead, q = k == 0 ? ahead : k == 1 ? -right : k == 2 ? -ahead : right;
                            Face3(o, mid, y, p, q, white, 0.7f);
                        }
                }
            else
            {
                for (int i = 0; i < 7; i++) { float a = i / 7f * 6.283f; Ball(o, On(b, (float)Math.Sin(a) * 0.62f, 0.28f + (float)Math.Cos(a) * 0.62f, -0.28f), Vector3.one * (i > 0 ? 0.05f : 0.09f), 14, 10, white, 0.7f); }
                var mid = On(b, 0f, 0.28f, -0.28f); // a thin ring
                const int round = 80, thick = 8;
                int first = o.At.Count;
                for (int i = 0; i <= round; i++) for (int k = 0; k <= thick; k++)
                {
                    float a = i / (float)round * 6.2831853f, e = k / (float)thick * 6.2831853f, ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
                    var n = V(ca * (float)Math.Cos(e), sa * (float)Math.Cos(e), (float)Math.Sin(e));
                    Corner(o, mid + V(ca, sa, 0f) * 0.59f + n * 0.009f, n, white, 0.7f);
                }
                for (int i = 0; i < round; i++) for (int k = 0; k < thick; k++) { int a = first + i * (thick + 1) + k, c = a + thick + 1; Both(o, a, c, c + 1); Both(o, a, c + 1, a + 1); }
            }
            return o;
        }

        static void Corner(Body o, Vector3 at, Vector3 n, Color32 c, float glow, Bone bone = Bone.Head)
        {
            o.At.Add(at); o.Normals.Add(n); o.Colors.Add(c); o.Own.Add(new Vector4(1f, glow, 0f, 0f)); o.Bones.Add(new Vector4((int)bone, 0f, 0f, 0f)); o.Pulls.Add(new Vector4(1f, 0f, 0f, 0f));
        }

        /// <summary>A triangle that looks the way its corners' normals do.</summary>
        static void Both(Body o, int a, int b, int c)
        {
            var n = Vector3.Cross(o.At[b] - o.At[a], o.At[c] - o.At[a]);
            bool right = Vector3.Dot(n, o.Normals[a] + o.Normals[b] + o.Normals[c]) > 0f;
            o.Corners.Add(a); o.Corners.Add(right ? b : c); o.Corners.Add(right ? c : b);
        }

        static void Face3(Body o, Vector3 mid, Vector3 a, Vector3 b, Vector3 c, Color32 color, float glow)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(n, a + b + c) < 0f) n = -n;
            int i = o.At.Count;
            Corner(o, mid + a, n, color, glow); Corner(o, mid + b, n, color, glow); Corner(o, mid + c, n, color, glow);
            Both(o, i, i + 1, i + 2);
        }

        static void Ball(Body o, Vector3 at, Vector3 size, int round, int high, Color32 color, float glow)
        {
            int first = o.At.Count;
            for (int k = 0; k <= high; k++) for (int i = 0; i <= round; i++)
            {
                float a = i / (float)round * 6.2831853f, e = k / (float)high * 3.1415927f;
                var n = V((float)(Math.Sin(e) * Math.Cos(a)), (float)Math.Cos(e), (float)(Math.Sin(e) * Math.Sin(a)));
                Corner(o, at + V(n.x * size.x, n.y * size.y, n.z * size.z), V(n.x / size.x, n.y / size.y, n.z / size.z).normalized, color, glow);
            }
            for (int k = 0; k < high; k++) for (int i = 0; i < round; i++) { int a = first + k * (round + 1) + i, c = a + round + 1; if (k > 0) Both(o, a, a + 1, c + 1); if (k < high - 1) Both(o, a, c + 1, c); }
        }

        /// <summary>How far a place is from the skin of all of them together. Below zero: inside.</summary>
        static float Field(Blob[] all, float x, float y, float z)
        {
            float d = 9f;
            for (int i = 0; i < all.Length; i++)
            {
                float e = all[i].Far(x, y, z), k = all[i].Soft;
                if (all[i].Cut) { float h = Math.Max(k - Math.Abs(-e - d), 0f) / k; d = Math.Max(d, -e) + h * h * k * 0.25f; }
                else { float h = Math.Max(k - Math.Abs(e - d), 0f) / k; d = Math.Min(d, e) - h * h * k * 0.25f; }
            }
            return d;
        }

        /// <summary>Lays a skin round them: a corner in every cell the skin goes through, then each is moved right onto it.</summary>
        static Body Grow(List<Blob> blobs, float cell, Color32 color, float glow)
        {
            var ps = blobs.ToArray();
            Vector3 lo = Vector3.one * 9f, hi = Vector3.one * -9f;
            foreach (var p in ps)
            {
                if (p.Cut) continue;
                Vector3 ra = p.Egg ? p.R : Vector3.one * p.R.x, rb = Vector3.one * p.R.y, more = Vector3.one * 0.12f;
                lo = Vector3.Min(lo, p.A - ra - more); hi = Vector3.Max(hi, p.A + ra + more);
                if (!p.Egg) { lo = Vector3.Min(lo, p.B - rb - more); hi = Vector3.Max(hi, p.B + rb + more); }
            }
            const int B = 4; // blocks of that many cells, most of which the skin is nowhere near
            int Cells(float from, float to) => (int)Math.Ceiling((to - from) / cell / B) * B + 1;
            int nx = Cells(lo.x, hi.x), ny = Cells(lo.y, hi.y), nz = Cells(lo.z, hi.z);
            var f = new float[nx * ny * nz];
            for (int i = 0; i < f.Length; i++) f[i] = 1f;
            int At(int i, int j, int k) => i + nx * (j + ny * k);
            float half = cell * B / 2f, far = half * 1.9f + 0.1f;
            for (int k = 0; k < nz - 1; k += B) for (int j = 0; j < ny - 1; j += B) for (int i = 0; i < nx - 1; i += B)
            {
                float d = Field(ps, lo.x + i * cell + half, lo.y + j * cell + half, lo.z + k * cell + half);
                bool away = Math.Abs(d) > far;
                for (int c = 0; c <= B; c++) for (int b = 0; b <= B; b++) for (int a = 0; a <= B; a++)
                {
                    int q = At(i + a, j + b, k + c);
                    if (away) { if (f[q] == 1f) f[q] = d; } else f[q] = Field(ps, lo.x + (i + a) * cell, lo.y + (j + b) * cell, lo.z + (k + c) * cell);
                }
            }

            var o = new Body();
            var id = new int[f.Length];
            var v = new float[8];
            for (int k = 0; k < nz - 1; k++) for (int j = 0; j < ny - 1; j++) for (int i = 0; i < nx - 1; i++)
            {
                int m = 0, count = 0; float sx = 0f, sy = 0f, sz = 0f;
                for (int q = 0; q < 8; q++) { v[q] = f[At(i + (q & 1), j + (q >> 1 & 1), k + (q >> 2))]; if (v[q] < 0f) m |= 1 << q; }
                if (m == 0 || m == 255) continue;
                for (int q = 0; q < 8; q++) for (int b = 1; b < 8; b <<= 1)
                {
                    if ((q & b) != 0 || v[q] < 0f == v[q | b] < 0f) continue;
                    float t = v[q] / (v[q] - v[q | b]);
                    sx += (q & 1) + (b == 1 ? t : 0f); sy += (q >> 1 & 1) + (b == 2 ? t : 0f); sz += (q >> 2) + (b == 4 ? t : 0f); count++;
                }
                id[At(i, j, k)] = o.At.Count;
                o.At.Add(V(lo.x + (i + sx / count) * cell, lo.y + (j + sy / count) * cell, lo.z + (k + sz / count) * cell));
            }
            int[] step = { 1, nx, nx * ny };
            for (int k = 1; k < nz - 1; k++) for (int j = 1; j < ny - 1; j++) for (int i = 1; i < nx - 1; i++)
            {
                int q = At(i, j, k); bool inside = f[q] < 0f;
                for (int a = 0; a < 3; a++)
                {
                    if (inside == f[q + step[a]] < 0f) continue;
                    int u = step[(a + 1) % 3], w = step[(a + 2) % 3], A = id[q], b = id[q - u], c = id[q - u - w], d = id[q - w];
                    if (inside) o.Corners.AddRange(new[] { A, b, c, A, c, d }); else o.Corners.AddRange(new[] { A, c, b, A, d, c });
                }
            }

            var bones = new List<Bone>();
            foreach (var p in ps) if (!p.Cut && !bones.Contains(p.Bone)) bones.Add(p.Bone);
            var near = new (Bone bone, float far)[bones.Count];
            for (int i = 0; i < o.At.Count; i++)
            {
                const float e = 0.004f;
                var p = o.At[i]; Vector3 n = default;
                for (int twice = 0; twice < 2; twice++)
                {
                    float d = Field(ps, p.x, p.y, p.z);
                    n = V(Field(ps, p.x + e, p.y, p.z) - Field(ps, p.x - e, p.y, p.z), Field(ps, p.x, p.y + e, p.z) - Field(ps, p.x, p.y - e, p.z), Field(ps, p.x, p.y, p.z + e) - Field(ps, p.x, p.y, p.z - e));
                    n /= (float)Math.Sqrt(n.x * n.x + n.y * n.y + n.z * n.z) + 1e-9f;
                    if (twice == 0) p -= n * Math.Max(-cell, Math.Min(cell, d));
                }
                o.At[i] = p; o.Normals.Add(n); o.Colors.Add(color);
                float open = Field(ps, p.x + n.x * 0.22f, p.y + n.y * 0.22f, p.z + n.z * 0.22f) / 0.22f;
                o.Own.Add(new Vector4(Math.Max(0f, Math.Min(1f, open)), glow, 0f, 0f));
                for (int k = 0; k < near.Length; k++) { float d = 9f; foreach (var q in ps) if (q.Bone == bones[k] && !q.Cut) d = Math.Min(d, q.Far(p.x, p.y, p.z)); near[k] = (bones[k], d); }
                Array.Sort(near, (x, y) => x.far.CompareTo(y.far));
                Vector4 which = default, pull = default; float sum = 0f;
                for (int k = 0; k < Math.Min(4, near.Length); k++) { which[k] = (int)near[k].bone; pull[k] = (float)Math.Exp(-(near[k].far - near[0].far) * 16f); sum += pull[k]; }
                for (int k = 0; k < 4; k++) pull[k] /= sum;
                o.Bones.Add(which); o.Pulls.Add(pull);
            }
            return o;
        }
    }
}
