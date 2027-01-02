using System.Collections.Generic;
using Standing.Sim;
using UnityEngine;

namespace Standing
{
    /// <summary>
    /// One of the two on the screen, or a clone: 15 bones and what is in their hands. Every joint is worked out from what they are doing.
    /// All of it as in the mockup, over there and turned to where they look (see StandingLook), and only turned round when it is drawn.
    /// The more they are hurt, the more they stoop and limp.
    /// </summary>
    public sealed class StandingPose
    {
        struct Hold
        {
            public Vector3 Fore, At;
            public bool Small;
            public Hold(Vector3 fore, Vector3 at, bool small = false) { Fore = fore; At = at; Small = small; }
        }

        /// <summary>By their number: rifle, submachine gun, sniper rifle, pistol, shotgun, crossbow.</summary>
        static readonly string[] models = { "ar", "smg", "sniper", "pistol", "shotgun", "crossbow" };
        static readonly int Bones = Shader.PropertyToID("_Bones");
        public static readonly string[] Gadgets = { "flash", "smoke", "frag", "hookgun", null, "shield", "medkit" };
        static readonly Hold[] holds =
        {
            new Hold(new Vector3(-0.02f, -0.035f, -0.3f), new Vector3(0.1f, -0.13f, -0.27f)), new Hold(new Vector3(-0.02f, -0.06f, -0.2f), new Vector3(0.08f, -0.12f, -0.36f)),
            new Hold(new Vector3(-0.02f, -0.05f, -0.36f), new Vector3(0.1f, -0.12f, -0.22f)), new Hold(new Vector3(-0.045f, -0.06f, 0.055f), new Vector3(0.02f, -0.07f, -0.47f), true),
            new Hold(new Vector3(-0.02f, -0.05f, -0.22f), new Vector3(0.05f, -0.14f, -0.4f)), new Hold(new Vector3(-0.02f, 0.03f, -0.16f), new Vector3(0.08f, -0.2f, -0.36f)),
        };
        static readonly Vector3[] tips = new Vector3[6];
        static bool measured;
        public static string Model(GunId gun) => models[(int)gun];

        sealed class Side
        {
            public Vector3 Shoulder, Hip, Foot, Shin;
            public float A1, A2, L1, L2;
            public readonly Matrix4x4[] Back = new Matrix4x4[4];
        }

        // What moves softly from one pose into the next
        const int Pelvis = 0, Lean = 1, Foot0 = 2, Foot1 = 3, Twist = 4, Left = 5, Right = 6, GunAt = 7, Soft = 8;

        static readonly Side[] sides = new Side[2];
        readonly Transform root;
        readonly Material clothes;
        readonly GameObject body;
        readonly Dictionary<string, Transform> things = new Dictionary<string, Transform>();
        readonly Matrix4x4[] bones = new Matrix4x4[15];
        readonly Vector4[] rows = new Vector4[45];
        readonly Vector3[] shown = new Vector3[Soft], last = new Vector3[Soft], off = new Vector3[Soft];
        readonly bool[] has = new bool[Soft], had = new bool[Soft], slides = new bool[Soft];
        Quaternion gunTurn, gunFrom, facing;
        bool gunKnown, gunSlides, fresh, visible = true;
        Vector3 place;
        int key = -1;
        float k, t0, aims, carries, clothBlood;

        /// <summary>Counts down after a shot, a hit, and a throw.</summary>
        public float Fired, Hurt, Threw;
        /// <summary>Where the barrel ends, what they look through on top of their gun, and their left hand.</summary>
        public Vector3 Muzzle, Sight, Hand;

        public readonly int Who;
        /// <summary>It can be seen now.</summary>
        public bool Seen => visible;

        public StandingPose(Transform parent, int who)
        {
            Who = who;
            Measure();
            root = new GameObject(who == 0 ? "Olive" : "Grey").transform;
            root.SetParent(parent, false);
            clothes = StandingLook.Clothes(who);
            body = StandingLook.Put(root, "Body", StandingLook.Person(who), clothes).gameObject;
        }

        public void Destroy() => Object.Destroy(clothes);

        /// <summary>They go before the street does.</summary>
        public void Remove() { Destroy(); Object.Destroy(root.gameObject); }

        /// <summary>After a cut in the intro: they are in the middle of it already.</summary>
        public void Cut(bool aim, bool fast) { Reset(); aims = aim ? 1f : 0f; carries = fast && !aim ? 1f : 0f; }

        /// <summary>The next pose doesn't come out of the last one.</summary>
        public void Reset()
        {
            key = -1; k = 0f; gunKnown = gunSlides = false; Fired = Hurt = Threw = 0f; aims = carries = 0f;
            for (int i = 0; i < Soft; i++) has[i] = had[i] = slides[i] = false;
        }

        public void Show(bool on)
        {
            if (on == visible) return;
            visible = on;
            root.gameObject.SetActive(on);
        }

        // ---------------------------------------------------------------- sums

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Quaternion About(Vector3 axis, float turn) { float s = Mathf.Sin(turn / 2f); return new Quaternion(axis.x * s, axis.y * s, axis.z * s, Mathf.Cos(turn / 2f)); }
        static Quaternion Nod(float turn) => About(Vector3.right, turn);
        /// <summary>Radians: about z, then x, then y.</summary>
        public static Quaternion Euler(float x, float y, float z) => About(Vector3.up, y) * About(Vector3.right, x) * About(Vector3.forward, z);
        static Quaternion Towards(Vector3 from, Vector3 to)
        {
            to = to.normalized;
            float r = Vector3.Dot(from, to) + 1f;
            var c = r < 1e-5f ? (Mathf.Abs(from.x) > Mathf.Abs(from.z) ? V(-from.y, from.x, 0f) : V(0f, -from.z, from.y)) : Vector3.Cross(from, to);
            if (r < 1e-5f) r = 0f;
            float l = Mathf.Sqrt(c.sqrMagnitude + r * r);
            return new Quaternion(c.x / l, c.y / l, c.z / l, r / l);
        }
        static Quaternion Up(Vector3 v) => Towards(Vector3.up, v);
        static Quaternion Mix(Quaternion a, Quaternion b, float t) => Quaternion.Slerp(a, b, t);
        static float Mix(float a, float b, float t) => a + (b - a) * t;
        static float Ease(float t) => t * t * (3f - 2f * t);

        static Matrix4x4 Limb(Vector3 a, Vector3 b, Vector3 hinge)
        {
            Vector3 y = (b - a).normalized, z = Vector3.Cross(hinge, y).normalized, x = Vector3.Cross(y, z);
            var m = Matrix4x4.identity;
            m.m00 = x.x; m.m10 = x.y; m.m20 = x.z; m.m01 = y.x; m.m11 = y.y; m.m21 = y.z; m.m02 = z.x; m.m12 = z.y; m.m22 = z.z; m.m03 = a.x; m.m13 = a.y; m.m23 = a.z;
            return m;
        }

        static Matrix4x4 Back(Matrix4x4 m)
        {
            var o = Matrix4x4.identity;
            o.m00 = m.m00; o.m01 = m.m10; o.m02 = m.m20; o.m10 = m.m01; o.m11 = m.m11; o.m12 = m.m21; o.m20 = m.m02; o.m21 = m.m12; o.m22 = m.m22;
            var t = V(m.m03, m.m13, m.m23);
            o.m03 = -(o.m00 * t.x + o.m01 * t.y + o.m02 * t.z); o.m13 = -(o.m10 * t.x + o.m11 * t.y + o.m12 * t.z); o.m23 = -(o.m20 * t.x + o.m21 * t.y + o.m22 * t.z);
            return o;
        }

        static void Measure()
        {
            if (measured) return;
            measured = true;
            StandingLook.Model("you");
            var j = StandingLook.Joints;
            for (int n = 0; n < 2; n++)
            {
                float s = n == 0 ? 1f : -1f; // left, right
                Vector3 J(int i) => V(j[i].x * s, j[i].y, j[i].z);
                Vector3 Hinge(Vector3 a, Vector3 b, Vector3 c) => Vector3.Cross(b - (a + (c - a) * 0.5f), c - a);
                Vector3 a0 = J(0), a1 = J(1), a2 = J(2), l0 = J(3), l1 = J(4), l2 = J(5), ha = Hinge(a0, a1, a2), hl = Hinge(l0, l1, l2);
                var o = sides[n] = new Side { Shoulder = a0, Hip = l0, Foot = l2, Shin = (l1 - l2).normalized, A1 = (a1 - a0).magnitude, A2 = (a2 - a1).magnitude, L1 = (l1 - l0).magnitude, L2 = (l2 - l1).magnitude };
                o.Back[0] = Back(Limb(a0, a1, ha)); o.Back[1] = Back(Limb(a1, a2, ha)); o.Back[2] = Back(Limb(l0, l1, hl)); o.Back[3] = Back(Limb(l1, l2, hl));
            }
            for (int i = 0; i < models.Length; i++)
            {
                var r = StandingLook.Model(models[i]);
                tips[i] = V(0f, i == (int)GunId.Rifle || i == (int)GunId.Crossbow ? 0.1f : 0.02f, r.Low.z - 0.02f);
                if (holds[i].Small) continue;
                float low = 9f;
                foreach (var v in r.At) if (Mathf.Abs(v.z - holds[i].Fore.z) < 0.045f && Mathf.Abs(v.x) < 0.05f) low = Mathf.Min(low, v.y);
                if (low < 9f) holds[i].Fore.y = low - 0.012f;
            }
        }

        static void Reach(Vector3 a, Vector3 goal, float l1, float l2, Vector3 pole, out Vector3 mid, out Vector3 end, out Vector3 hinge)
        {
            var d = goal - a;
            float l = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + 0.02f, l1 + l2 - 0.004f);
            d = d.sqrMagnitude < 1e-8f ? Vector3.down : d.normalized;
            var p = pole - d * Vector3.Dot(pole, d);
            if (p.sqrMagnitude < 1e-5f) p = V(d.y, -d.x, 0.01f);
            p = p.normalized;
            float x = (l1 * l1 - l2 * l2 + l * l) / (2f * l), h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x));
            mid = a + d * x + p * h; end = a + d * l; hinge = Vector3.Cross(p, d);
        }

        Vector3 Settle(int n, Vector3 v)
        {
            if (fresh) { slides[n] = had[n]; off[n] = last[n] - v; }
            if (slides[n] && k > 0.002f) v += off[n] * k;
            shown[n] = v; has[n] = true;
            return v;
        }

        // ---------------------------------------------------------------- the pose

        Transform Thing(string name)
        {
            if (!things.TryGetValue(name, out var t)) things[name] = t = StandingLook.Thing(name, root);
            return t;
        }

        Transform Put(string name, Vector3 at, Quaternion turn)
        {
            var t = Thing(name);
            t.gameObject.SetActive(true);
            t.position = StandingLook.Flip(place + facing * at);
            t.rotation = StandingLook.Flip(facing * turn);
            return t;
        }

        void Bone(int i, Quaternion q, Vector3 at, Vector3 bind) => bones[i] = Matrix4x4.TRS(at - q * bind, q, Vector3.one);

        /// <param name="where">Where their feet are, between two steps.</param>
        /// <param name="yaw">Degrees, and which way they look.</param>
        public void Draw(Soldier p, Vector3 where, float yaw, float pitch, float dt, float clock)
        {
            place = StandingLook.Flip(where);
            float turn = -yaw * Mathf.Deg2Rad, cy = Mathf.Cos(turn), sy = Mathf.Sin(turn), look = pitch * Mathf.Deg2Rad;
            facing = About(Vector3.up, turn);
            Vector2 Local(float x, float z) => new Vector2(x * cy - z * sy, x * sy + z * cy);

            bool dead = p.Dead, busy = p.Act != Act.None, bandage = p.Healing > 0 && !dead, ready = p.Holding > 0 && !dead, load = p.Load > 0f;
            var act = p.Act;
            var id = p.GunId;
            bool gun = id != GunId.Fists, punchy = !gun || p.Punch > 0, on = !dead && !busy && p.Ground, air = !dead && !busy && !p.Ground;
            int now = (dead ? 15 : busy ? (int)act : p.Ground ? 0 : 14) | (p.Punch > 0 ? 16 : 0) | (p.Shield ? 32 : 0) | (load ? 64 : 0) | (ready ? 128 : 0) | (p.Busy > 0f ? 256 : 0) | (int)id << 9 | (bandage ? 4096 : 0);
            if (now != key)
            {
                key = now;
                for (int i = 0; i < Soft; i++) { last[i] = shown[i]; had[i] = has[i]; has[i] = slides[i] = false; }
                k = 1f; t0 = 0f; fresh = true;
            }
            k *= Mathf.Exp(-dt * (dead ? 7f : 15f)); t0 += dt;

            float sp = p.Flat.magnitude, tall = p.Tall, worn = 1f - Mathf.Clamp01(p.Hp / Rules.Hp);
            var l = Local(p.Speed.x, -p.Speed.z);
            float dx = sp > 0.1f ? l.x / sp : 0f, dz = sp > 0.1f ? l.y / sp : -1f, m = Mathf.Min(1f, sp / 2.6f), ph = p.Walked * Mathf.PI, cr = Mathf.Clamp01((Rules.Tall - tall) / 0.6f);
            var way = busy || dead ? Local(p.Way.x, -p.Way.y) : new Vector2(0f, -1f);
            float ax = way.x, az = way.y, breathe = Mathf.Sin(clock * (1.9f + worn * 1.6f) + p.Who) * 0.5f + 0.5f;
            Fired = Mathf.Max(0f, Fired - dt);
            bool want = p.Aim || Fired > 0f || ready, fast = p.Fast && !want && !load;
            aims += ((want || p.Slot == 1 ? 1f : 0f) - aims) * Mathf.Min(1f, dt * 14f); carries += ((fast ? 1f : 0f) - carries) * Mathf.Min(1f, dt * 11f);
            Vector3 pel = V(0f, 0.955f, 0f), up = V(0f, 1f, -0.09f), f0, f1;
            float wF = 0.3f, twist = -0.42f;

            // ---- legs and trunk. A hurt leg takes shorter steps, and they sink over it
            float limp = Mathf.Clamp01((worn - 0.25f) / 0.6f), stride = 0.15f + sp * 0.047f;
            Vector3 Step(float s)
            {
                float f = ph + (s > 0f ? Mathf.PI : 0f), lame = s > 0f ? 1f - 0.45f * limp : 1f, c = Mathf.Cos(f) * stride * lame, high = Mathf.Max(0f, -Mathf.Sin(f)) * lame;
                return V(Mix(s * 0.15f, s * 0.085f + dx * c, m), 0.1f + high * (0.07f + sp * 0.03f) * m, Mix(s < 0f ? -0.15f : 0.16f, dz * c, m));
            }
            f0 = Step(-1f); f1 = Step(1f);
            pel.y += -0.32f * cr - 0.035f * m + Mathf.Abs(Mathf.Sin(ph)) * 0.045f * m - 0.01f * breathe * (1f - m) - (p.Aim ? 0.03f : 0f) - limp * (0.03f + 0.06f * m * Mathf.Max(0f, Mathf.Sin(ph)));
            pel.z = 0.03f * cr;
            float ln = 0.03f + sp * (p.Fast ? 0.03f : 0.016f);
            up.x += dx * ln + limp * 0.09f * m * Mathf.Sin(ph); up.z += dz * ln - 0.16f * cr - (p.Aim ? 0.06f : 0f) - limp * 0.16f;

            if (air)
            {
                float v = Mathf.Clamp(p.Speed.y / 7f, -1f, 1f);
                f0 = V(-0.12f + dx * 0.1f, 0.38f + v * 0.08f, dz * 0.24f - 0.05f); f1 = V(0.12f - dx * 0.08f, 0.24f - v * 0.08f, 0.26f - dz * 0.05f);
                pel.y = 0.98f; up.x = dx * 0.12f; up.z = -0.16f; wF = 0.7f;
            }
            else if (dead)
            {
                float n = Mathf.Sqrt(ax * ax + az * az);
                if (n < 0.01f) { az = 1f; n = 1f; }
                ax /= n; az /= n;
                float u = Mathf.Min(1f, p.DeadFor / 0.5f), e = u * u;
                pel = V(ax * 0.25f * e, Mix(0.8f, 0.17f, e), az * 0.25f * e); up = V(ax * e * 1.4f, Mathf.Max(0.02f, 1f - e), az * e * 1.4f);
                f0 = V(-0.17f - ax * 0.55f * e, 0.1f + 0.03f * e, -az * 0.55f * e); f1 = V(0.17f - ax * 0.35f * e, 0.1f + 0.03f * e, -az * 0.35f * e);
                wF = 0.8f; twist = 0.2f;
            }
            else if (act == Act.Slide)
            {
                pel = V(-ax * 0.08f, 0.27f, -az * 0.08f); up = V(-ax * 0.62f, 0.8f, -az * 0.62f);
                f0 = V(ax * 0.8f - 0.13f * Mathf.Abs(az), 0.16f, az * 0.8f - 0.13f * Mathf.Abs(ax)); f1 = V(ax * 0.38f + 0.13f * Mathf.Abs(az), 0.12f, az * 0.38f + 0.13f * Mathf.Abs(ax));
                wF = 0.9f; twist = -0.2f;
            }
            else if (act == Act.Dive || act == Act.Prone)
            {
                bool g = act == Act.Prone;
                float y = g ? 0.21f : 0.42f;
                pel = V(-ax * 0.1f, y, -az * 0.1f); up = V(ax, g ? 0.16f : 0.24f + p.Speed.y * 0.03f, az);
                f0 = V(-ax * 0.88f - 0.12f * Mathf.Abs(az), y - 0.03f - (g ? 0f : 0.1f), -az * 0.88f - 0.12f * Mathf.Abs(ax)); f1 = V(-ax * 0.88f + 0.12f * Mathf.Abs(az), y - 0.03f + (g ? 0f : 0.1f), -az * 0.88f + 0.12f * Mathf.Abs(ax));
                if (g && p.ActFor > 0.3f) { float u = Ease(Mathf.Clamp01((p.ActFor - 0.3f) / 0.12f)); pel.y = Mix(y, 0.55f, u); up = Vector3.Lerp(up, V(0f, 1f, -0.3f), u * 0.7f); f1 = Vector3.Lerp(f1, V(0.14f, 0.1f, 0.1f), u); }
                wF = 1f; twist = 0f;
            }
            else if (act == Act.Vault)
            {
                float w = Mathf.Sin(Done(p) * Mathf.PI);
                pel = V(0.1f * w, 0.86f - 0.1f * w, 0f); up = V(ax * 0.35f - 0.35f * w, 1f, az * 0.45f); f0 = V(-0.2f, 0.42f * w + 0.2f, az * 0.34f); f1 = V(0.34f, 0.5f * w + 0.14f, az * 0.1f + 0.08f);
                wF = 0.4f; twist = 0f;
            }
            else if (act == Act.Mantle)
            {
                float u = Done(p);
                pel = V(0f, 0.8f, -az * 0.1f); up = V(ax * 0.35f * u, 1f, az * (0.1f + 0.5f * u)); f0 = V(-0.12f, 0.2f + 0.35f * u, az * 0.22f); f1 = V(0.12f, 0.12f + 0.1f * u, -az * 0.1f);
                wF = 0.4f; twist = 0f;
            }
            else if (act == Act.Climb)
            {
                float c = p.ActFor * 9f;
                pel = V(ax * 0.02f, 0.93f, az * 0.02f); up = V(ax * 0.1f, 1f, az * 0.1f);
                f0 = V(-0.13f + ax * 0.24f, 0.12f + (0.5f + 0.5f * Mathf.Sin(c)) * 0.42f, az * 0.24f); f1 = V(0.13f + ax * 0.24f, 0.12f + (0.5f - 0.5f * Mathf.Sin(c)) * 0.42f, az * 0.24f);
                wF = 0.2f; twist = 0f;
            }
            else if (act == Act.Hook)
            {
                pel = V(0f, 0.95f, 0f); up = V(ax * 0.45f, 1f, az * 0.55f); f0 = V(-0.1f - ax * 0.3f, 0.16f, -az * 0.34f); f1 = V(0.12f - ax * 0.15f, 0.3f, -az * 0.12f);
                wF = 0.8f; twist = 0.15f;
            }
            if (p.Punch > 0 && on) { up.z -= 0.12f; float w = Mathf.Sin(Mathf.Min(1f, p.PunchFor / 0.2f) * Mathf.PI); twist = p.Punch == 2 ? 0.5f * w : -0.7f * w; }
            else if (punchy && on) twist = -0.25f;
            if (p.Shield) twist = 0.25f;
            if (bandage) { twist = 0.05f; up.z -= 0.2f; }
            Hurt = Mathf.Max(0f, Hurt - dt * 4f);
            up.z += Hurt * 0.18f;

            pel = Settle(Pelvis, pel); up = Settle(Lean, up.normalized); f0 = Settle(Foot0, f0); f1 = Settle(Foot1, f1); twist = Settle(Twist, V(twist, 0f, 0f)).x;
            var q = Up(up) * About(Vector3.up, twist);
            if (!dead) q *= Nod(Mathf.Clamp(look, -0.9f, 0.9f) * 0.42f);
            var hips = Mix(Quaternion.identity, Up(up), 0.55f);
            var chest = pel + hips * V(0f, 0.105f, 0f);
            Vector3 On(float x, float y, float z) => q * V(x, y - 1.1f, z) + chest;
            Bone(0, hips, pel, V(0f, 0.96f, 0f)); Bone(1, q, chest, V(0f, 1.1f, 0f));
            var gaze = Nod(dead ? 0f : look);
            var face = dead ? Up(up) : Mix(Mix(Quaternion.identity, gaze, 0.85f), Up(up), act == Act.Dive || act == Act.Slide ? 0.25f : 0.15f);
            if (bandage) face *= Nod(-0.35f);
            Bone(2, face, On(0f, 1.515f, 0.005f), V(0f, 1.56f, 0f));

            // ---- hands, and what is in them
            Vector3 mid = On(0f, 1.45f, 0f), shL = On(sides[0].Shoulder.x, sides[0].Shoulder.y, sides[0].Shoulder.z), shR = On(sides[1].Shoulder.x, sides[1].Shoulder.y, sides[1].Shoulder.z);
            Vector3 gp = default, R = On(0.3f, 1f, -0.1f), L = On(-0.3f, 1f, -0.1f), poleR = V(0.5f, -1f, 0.25f), poleL = V(-0.5f, -1f, 0.2f);
            var gq = Quaternion.identity;
            bool held = false;
            float roll = 0f, kick = p.Kick;
            if (gun)
            {
                var h = holds[(int)id];
                Vector3 aim = gaze * h.At + mid + V(0f, p.Aim ? 0.05f : 0f, 0f), low = V(0.13f, -0.27f, -0.27f) + mid, port = V(0.05f, -0.3f, -0.25f) + mid;
                float w = aims, c = carries, big = id == GunId.Sniper || id == GunId.Shotgun ? 1.8f : 1f;
                gp = Vector3.Lerp(Vector3.Lerp(low, aim, w), port, c * (h.Small ? 0.6f : 1f));
                gq = Mix(Euler(Mix(look * 0.5f - 0.16f, look, w), Mix(0.12f, 0f, w), 0f), Euler(0.45f, 1f, 0.15f), c * (h.Small ? 0.35f : 1f));
                gp += gaze * V(0f, 0.01f * kick, 0.055f * kick * big); gq *= Nod(0.06f * kick * big);
                if (load) gq *= Euler(0.28f, 0f, -0.45f * Mathf.Sin(Mathf.Min(1f, t0 * 4f) * Mathf.PI / 2f));
                if (p.Swap > 0f) gp.y -= p.Swap * 1.1f;
                R = gq * V(0.028f, -0.05f, 0.082f) + gp; L = gq * (h.Fore + V(-0.015f, h.Small ? -0.03f : -0.012f, 0.085f)) + gp;
                if (load) L = Vector3.Lerp(L, On(-0.1f, 1.12f, -0.26f), (Mathf.Sin(t0 * 7f) + 1f) / 2f * 0.85f);
                roll = h.Small ? -0.5f : -1.35f;
                held = true;
            }
            if (punchy)
            {
                Vector3 Guard(float s) => gaze * V(s * 0.15f, 0.06f - (p.Fast ? 0.22f : 0f), -0.3f) + mid;
                float sw = p.Fast ? Mathf.Sin(ph) * 0.18f : 0f;
                L = Guard(-1f); R = Guard(1f); L.z += sw; R.z -= sw;
                if (p.Slot == 2 && p.Aim) { L += V(0.07f, 0.14f, 0.04f); R += V(-0.07f, 0.14f, 0.04f); }
                if (p.Punch > 0)
                {
                    float u = p.PunchFor, e = u < 0.11f ? Ease(u / 0.11f) : Mathf.Max(0f, 1f - (u - 0.11f) / 0.2f);
                    var t = gaze * V(0f, p.Punch == 3 ? 0.18f : 0.08f, -0.66f) + mid;
                    if (p.Punch == 2) L = Vector3.Lerp(L, t, e); else R = Vector3.Lerp(R, t, e);
                }
                held = false;
            }
            if (p.Shield && !dead)
            {
                L = Mix(Quaternion.identity, gaze, 0.6f) * V(-0.1f, -0.1f, -0.36f) + mid;
                if (gun) { gp = gaze * V(0.2f, -0.05f, -0.42f) + mid; gq = gaze; R = gq * V(0.005f, -0.045f, 0.07f) + gp; }
            }
            if (ready || Threw > 0f && !dead && !p.Shield)
            {
                float u = ready ? 0f : 1f - Mathf.Clamp01(p.Busy / 0.34f);
                L = gaze * V(-0.24f, Mix(0.24f, 0.02f, u), Mix(0.12f, -0.5f, Mathf.Min(1f, u * 2.2f))) + mid;
                poleL = V(-1f, -0.1f, 0.4f);
            }
            Threw = Mathf.Max(0f, Threw - dt);
            float round = clock * 9f;
            if (bandage) // the kit in the left hand, and the right one goes round and round it
            {
                L = On(-0.11f, 1.1f, -0.3f);
                R = On(0.03f + 0.07f * Mathf.Cos(round), 1.2f + 0.07f * Mathf.Sin(round), -0.33f + 0.05f * Mathf.Sin(round));
                held = false;
            }
            if (!dead)
            {
                if (act == Act.Climb)
                {
                    float c = p.ActFor * 9f;
                    L = V(-0.17f + ax * 0.36f, 1.42f + (0.5f - 0.5f * Mathf.Sin(c)) * 0.42f, az * 0.36f); R = V(0.17f + ax * 0.36f, 1.42f + (0.5f + 0.5f * Mathf.Sin(c)) * 0.42f, az * 0.36f); held = false;
                }
                else if (act == Act.Mantle) { float y = Mix(1.75f, 0.75f, Ease(Mathf.Min(1f, Done(p) * 1.4f))); L = V(-0.2f + ax * 0.36f, y, az * 0.38f); R = V(0.2f + ax * 0.36f, y, az * 0.38f); held = false; }
                else if (act == Act.Vault) { L = V(-0.36f + ax * 0.12f, 0.66f, az * 0.18f); poleL = V(-1f, 0f, 0.4f); }
                else if (act == Act.Hook) L = shL + Rope(p, where, cy, sy) * 0.52f;
                else if (act == Act.Dive && !gun) R += V(0f, 0f, -0.2f);
            }
            else { L = On(-0.52f, 1.3f, -0.05f); R = On(0.5f, 1.62f, -0.08f); L.y = Mathf.Max(0.06f, L.y); R.y = Mathf.Max(0.06f, R.y); held = false; }
            if (punchy || p.Shield || ready || Threw > 0f || bandage || dead || act == Act.Climb || act == Act.Mantle || act == Act.Vault || act == Act.Hook) roll = 0f;
            L = Settle(Left, L); R = Settle(Right, R);

            foreach (var t in things.Values) t.gameObject.SetActive(false);
            Muzzle = where + Vector3.up * 1.3f;
            if (held && !dead)
            {
                gp = Settle(GunAt, gp);
                if (fresh) { gunSlides = gunKnown; gunFrom = gunTurn; }
                if (gunSlides) gq = Mix(gq, gunFrom, k);
                gunTurn = gq; gunKnown = true;
                Put(models[(int)id], gp, gq);
                Muzzle = StandingLook.Flip(place + facing * (gq * tips[(int)id] + gp));
                Sight = StandingLook.Flip(place + facing * (gq * V(0f, 0.05f, -0.17f) + gp));
            }
            var main = models[(int)p.InSlot(0)];
            if ((p.Slot != 0 || !held) && (!dead || p.Slot != 0)) Put(main, On(0.1f, 1.2f, 0.235f), q * About(Vector3.forward, -0.55f) * Euler(1.4f, Mathf.PI, 0f)); // on their back
            if (dead && gun) { float u = Mathf.Min(1f, p.DeadFor / 0.4f); Put(models[(int)id], V(0.45f, Mix(1f, 0.05f, u * u), -0.35f), Euler(0f, 0.8f, 1.5f * u)); }

            // ---- joints to bones
            var end = Arm(0, shL, L, poleL, roll); Arm(1, shR, R, poleR, 0f);
            var front = hips * V(0f, 0f, -1f);
            for (int n = 0; n < 2; n++)
            {
                var o = sides[n];
                float s = n == 0 ? -1f : 1f;
                int i = n == 0 ? 9 : 12;
                Reach(hips * (o.Hip - V(0f, 0.96f, 0f)) + pel, n == 0 ? f0 : f1, o.L1, o.L2, front + V(s * 0.18f, act == Act.Slide && !dead ? 1.4f : 0f, 0f), out var knee, out var foot, out var hinge);
                bones[i] = Limb(hips * (o.Hip - V(0f, 0.96f, 0f)) + pel, knee, hinge) * o.Back[2]; bones[i + 1] = Limb(knee, foot, hinge) * o.Back[3];
                Bone(i + 2, Mix(Quaternion.identity, Towards(o.Shin, knee - foot), wF), foot, o.Foot);
            }
            Hand = StandingLook.Flip(place + facing * end);

            if (p.Shield && !dead) Put("shield", end + gaze * V(0.04f, 0.02f, -0.16f), Mix(Quaternion.identity, gaze, 0.7f));
            if (act == Act.Hook && !dead) Put("hookgun", end, Towards(V(0f, 0f, -1f), Rope(p, where, cy, sy)));
            if (ready && Gadgets[p.Pouch[p.Holding - 1].Kind] is string thrown) Put(thrown, end + V(0f, 0.06f, -0.05f), Quaternion.identity);
            if (bandage) Put("medkit", end + V(0.08f, 0.06f, -0.07f), q * Euler(-0.5f, 0.15f, 0.05f));
            fresh = false;

            Pour();
            clothBlood = Mathf.MoveTowards(clothBlood, worn, dt * 1.5f);
            clothes.SetVector("_Hurt", new Vector4(clothBlood, Hurt * 0.05f, 0f, 0f));
        }

        static float Done(Soldier p) => p.ActLong > 0f ? Mathf.Min(1f, p.ActFor / p.ActLong) : 1f;

        /// <summary>Which way their line goes, turned to where they look.</summary>
        static Vector3 Rope(Soldier p, Vector3 where, float cy, float sy)
        {
            var t = p.To - where;
            return V(t.x * cy + t.z * sy, t.y - 1.4f, t.x * sy - t.z * cy).normalized;
        }

        Vector3 Arm(int n, Vector3 shoulder, Vector3 goal, Vector3 pole, float roll)
        {
            var o = sides[n];
            int i = n == 0 ? 3 : 6;
            Reach(shoulder, goal, o.A1, o.A2, pole, out var elbow, out var hand, out var hinge);
            bones[i] = Limb(shoulder, elbow, hinge) * o.Back[0]; bones[i + 1] = Limb(elbow, hand, hinge) * o.Back[1];
            bones[i + 2] = roll != 0f ? Limb(elbow, hand, About((hand - elbow).normalized, roll) * hinge) * o.Back[1] : bones[i + 1];
            return hand;
        }

        /// <summary>The bones to the shader: placed on the street, and turned round.</summary>
        void Pour()
        {
            var world = Matrix4x4.TRS(place, facing, Vector3.one);
            for (int i = 0; i < bones.Length; i++)
            {
                var b = world * bones[i];
                rows[i * 3] = new Vector4(b.m00, b.m01, -b.m02, b.m03); rows[i * 3 + 1] = new Vector4(b.m10, b.m11, -b.m12, b.m13); rows[i * 3 + 2] = new Vector4(-b.m20, -b.m21, b.m22, -b.m23);
            }
            clothes.SetVectorArray(Bones, rows);
        }
    }
}
