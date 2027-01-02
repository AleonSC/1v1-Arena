using Giants.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Giants
{
    /// <summary>
    /// How one of the men moves. His feet go where they have to, and his knees with them; the rest leans, swings and looks at the ball. The
    /// bones and where they are at rest come from Art/LooseBall/man.py.
    /// </summary>
    public sealed class GiantsBody
    {
        const int Bones = 13;
        enum B { Pelvis, Chest, Head, ArmL, ForeL, ArmR, ForeR, ThighL, ShinL, FootL, ThighR, ShinR, FootR }
        static readonly Vector3 hip = new Vector3(0.95f, 6.9f, 0f), knee = new Vector3(1.0f, 3.95f, 0.06f), ankle = new Vector3(1.05f, 1.05f, -0.12f), shoulder = new Vector3(2.15f, 11.9f, -0.05f), elbow = new Vector3(3.12f, 9.72f, -0.12f), wrist = new Vector3(3.82f, 7.72f, 0.22f);
        static readonly Vector3 waist = new Vector3(0f, 8.3f, 0f), neck = new Vector3(0f, 12.9f, -0.1f), seat = new Vector3(0f, 6.9f, 0f);
        static readonly float thigh = (hip - knee).magnitude, shin = (knee - ankle).magnitude;
        static readonly Matrix4x4[] rest = new Matrix4x4[Bones];
        static readonly int bonesId = Shader.PropertyToID("_Bones"), lookId = Shader.PropertyToID("_Look"), skinId = Shader.PropertyToID("_Skin");
        static readonly Color[] skins = { Hex(0xb98260), Hex(0x6d432c), Hex(0xa87350), Hex(0xc99a78), Hex(0x573422) };
        static readonly int[] hair = { 1, 4, 0, 3, 2, 2, 0, 4, 1, 3 }, numbers = { 1, 4, 8, 10, 7, 13, 5, 6, 9, 11 };
        static Color Hex(int v) => new Color((v >> 16) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);

        readonly GameObject host;
        readonly MeshRenderer[] parts = new MeshRenderer[2];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector4[] rows = new Vector4[Bones * 3];
        readonly Vector4 skin;
        readonly int id;
        float stride, there = 1f, look, nod, breath, hitT = 9f, lag, lean;
        bool ghost, shown = true;
        /// <summary>Where his right boot is.</summary>
        public Vector3 Boot { get; private set; }
        /// <summary>A foot has just come down.</summary>
        public bool Stepped { get; private set; }
        public Vector3 Top { get; private set; }

        static GiantsBody()
        {
            for (int s = 0; s < 2; s++)
            {
                rest[(int)B.ArmL + s * 2] = Along(Side(shoulder, s), Side(elbow, s), Vector3.forward).inverse; rest[(int)B.ForeL + s * 2] = Along(Side(elbow, s), Side(wrist, s), Vector3.forward).inverse;
                rest[(int)B.ThighL + s * 3] = Along(Side(hip, s), Side(knee, s), Vector3.forward).inverse; rest[(int)B.ShinL + s * 3] = Along(Side(knee, s), Side(ankle, s), Vector3.forward).inverse;
                rest[(int)B.FootL + s * 3] = Matrix4x4.TRS(-Side(ankle, s), Quaternion.identity, Vector3.one);
            }
            rest[(int)B.Pelvis] = Matrix4x4.TRS(-seat, Quaternion.identity, Vector3.one); rest[(int)B.Chest] = Matrix4x4.TRS(-waist, Quaternion.identity, Vector3.one); rest[(int)B.Head] = Matrix4x4.TRS(-neck, Quaternion.identity, Vector3.one);
        }

        static Vector3 Side(Vector3 v, int s) => new Vector3(s == 0 ? -v.x : v.x, v.y, v.z);

        /// <summary>Something that hangs from a to b, its front towards `front`.</summary>
        static Matrix4x4 Along(Vector3 a, Vector3 b, Vector3 front)
        {
            Vector3 up = (a - b).normalized, z = (front - up * Vector3.Dot(front, up)).normalized;
            return Matrix4x4.TRS(a, Quaternion.LookRotation(z, up), Vector3.one);
        }

        public GiantsBody(Transform parent, int id)
        {
            this.id = id;
            host = new GameObject("Giant " + id);
            host.transform.SetParent(parent, false);
            for (int k = 0; k < 2; k++)
            {
                var go = new GameObject(k == 0 ? "Body" : "Hair");
                go.transform.SetParent(host.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = GiantsLook.Shape(k == 0 ? "Body" : "Hair " + hair[id]);
                var r = parts[k] = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = GiantsLook.Stuff("Man");
                r.shadowCastingMode = ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            var c = skins[(id * 2 + id / 5) % 5];
            skin = new Vector4(c.r * c.r, c.g * c.g, c.b * c.b, 1f);
            stride = id * 1.7f; breath = id;
        }

        public void Jump() { hitT = 9f; there = 1f; look = nod = lag = lean = 0f; }
        /// <summary>He has got it: his leg goes up after it.</summary>
        public void Hit() => hitT = 0f;

        static float Soft(float v) { v = Mathf.Clamp01(v); return v * v * (3f - 2f * v); }
        void Set(B bone, Matrix4x4 now) => Row((int)bone, now * rest[(int)bone]);
        void Row(int k, Matrix4x4 m) { rows[k * 3] = new Vector4(m.m00, m.m01, m.m02, m.m03); rows[k * 3 + 1] = new Vector4(m.m10, m.m11, m.m12, m.m13); rows[k * 3 + 2] = new Vector4(m.m20, m.m21, m.m22, m.m23); }

        /// <summary>at, speed: on the ground. face: degrees, 0 to the right. t: how long he has been at it. fall: how far he still is from the ground. want: how much of him there should be, 0 to 1.</summary>
        public void Draw(Man m, Does does, float t, Vector2 at, Vector2 speed, float face, Vector3 ball, float fall, float want, float dt)
        {
            there = Mathf.MoveTowards(there, want, dt * 6f);
            bool on = there > 0.01f || want > 0f;
            if (on != shown) host.SetActive(shown = on);
            float fast = speed.magnitude, amp = fall > 0.01f ? 0f : Mathf.Min(1f, fast / 7f);
            hitT += dt; breath += dt;
            // He may run sideways or back: then his legs do too
            var way = Quaternion.Euler(0f, 90f - face, 0f);
            var local = Quaternion.Inverse(way) * new Vector3(speed.x, 0f, speed.y);
            float ahead = fast > 0.5f ? local.z / fast : 1f, beside = fast > 0.5f ? local.x / fast : 0f, before = stride;
            stride += fast * 0.62f * dt;
            Stepped = shown && amp > 0.5f && Mathf.Floor(stride / Mathf.PI) != Mathf.Floor(before / Mathf.PI);

            // ---- where the feet go: ahead, up, and how the toes tilt
            float high = 6.72f, bow = amp * 0.20f, crouch = 0f;
            Vector3 left = Foot(0, amp), right = Foot(1, amp);
            Vector3 Foot(int i, float a) { float p = stride + i * Mathf.PI; return new Vector3(Mathf.Sin(p) * 3f * a + (1f - a) * (i == 0 ? 0.55f : -0.45f), Mathf.Max(0f, Mathf.Cos(p)) * 2.3f * a, Mathf.Max(0f, Mathf.Cos(p - 0.5f)) * 0.8f * a); }
            float spread = 0.20f, swing = Mathf.Sin(stride) * 0.95f * amp, reach = 0f, twist = Mathf.Sin(stride) * 9f * amp, bend = Mathf.Lerp(0.45f, 1.25f, amp);
            bool striding = does == Does.Run;
            if (does == Does.Wind)
            {
                float p = Soft(t / Mathf.Max(0.1f, m.Wind) * 1.6f), shake = t > m.Wind * 0.55f ? Mathf.Sin(breath * 55f) * 0.06f : 0f;
                left = new Vector3(0.6f, 0f, 0f); right = new Vector3(-4.3f * p, 3.5f * p + shake, 1.3f * p);
                bow = 0.12f - 0.20f * p; high = 6.72f - 0.42f * p; spread = Mathf.Lerp(0.2f, 0.95f, p); reach = 0.35f * p; swing = 0.5f * p; twist = -24f * p; bend = 0.7f;
            }
            else if (does == Does.Kick)
            {
                float p = Mathf.Clamp01(t / 0.12f);
                left = new Vector3(-2.6f, 0.5f, 0.4f); right = new Vector3(-4.3f + 7.6f * p, 1.1f + 0.8f * Mathf.Abs(p * 2f - 1f), -0.45f * p);
                bow = -0.34f; high = 5.8f; spread = 1.05f; swing = 0.5f - 1.3f * p; reach = 0.5f; twist = Mathf.Lerp(-24f, 26f, p); bend = 0.55f;
            }
            else if (does == Does.Down)
            {
                float part = t / Rules.Down, k = Mathf.Min(1f, part * 5f) * Mathf.Min(1f, (1f - part) * 3f); k = Soft(k);
                left = Vector3.Lerp(left, new Vector3(2.4f, 0.4f, -0.4f), k); right = Vector3.Lerp(right, new Vector3(4.4f, 1.2f, -1.0f), k);
                high = Mathf.Lerp(6.6f, 1.75f, k); bow = Mathf.Lerp(0.1f, -0.75f, k); spread = Mathf.Lerp(0.2f, 0.75f, k); swing = Mathf.Lerp(0f, 0.5f, k); reach = 0f; twist = 0f; bend = Mathf.Lerp(0.5f, 0.12f, k);
                striding = false;
            }
            else if (hitT < 0.5f)
            {
                float p = hitT / 0.5f, k = 1f - p * p;
                left = Vector3.Lerp(left, Vector3.zero, k); right = Vector3.Lerp(right, new Vector3(4.6f, 5.0f, -0.8f), k); bow = Mathf.Lerp(bow, -0.36f, k); high = Mathf.Lerp(high, 6.5f, k); spread = Mathf.Lerp(spread, 1.15f, k); twist = Mathf.Lerp(twist, 22f, k); swing = Mathf.Lerp(swing, -0.6f, k);
            }
            if (fall > 0.01f) { left = new Vector3(0.7f, 1.3f, 0.5f); right = new Vector3(-0.9f, 1.8f, 0.6f); spread = 1.5f + 0.2f * Mathf.Sin(breath * 20f); lag = 1f; high = 6.5f; }
            else { lag = Mathf.MoveTowards(lag, 0f, dt * 2.6f); crouch = lag > 0f ? Mathf.Sin(Mathf.Clamp01(1f - lag) * Mathf.PI) * 1.7f : 0f; }
            high += Mathf.Abs(Mathf.Cos(stride)) * 0.35f * amp - crouch + (1f - amp) * 0.05f * Mathf.Sin(breath * 2.2f); bow += crouch * 0.18f;
            lean = Mathf.Lerp(lean, striding ? beside * amp * -7f : 0f, 1f - Mathf.Exp(-6f * dt));

            // ---- his middle
            var root = Matrix4x4.TRS(new Vector3(0f, fall, 0f), way, Vector3.one);
            float bowed = bow * Mathf.Rad2Deg;
            Quaternion low = Quaternion.Euler(bowed * 0.45f, -twist * 0.6f, lean), mid = Quaternion.Euler(bowed, twist, lean * 1.4f);
            var pelvis = root * Matrix4x4.TRS(new Vector3(0f, high, 0f), low, Vector3.one);
            Set(B.Pelvis, pelvis);
            var chest = pelvis * Matrix4x4.TRS(waist - seat, Quaternion.Inverse(low) * mid, Vector3.one);
            Set(B.Chest, chest);
            // He never takes his eyes off it
            var eyes = Quaternion.Inverse(way) * (ball - new Vector3(at.x, fall + high + 7f, at.y));
            float turn = Mathf.Clamp(Mathf.Atan2(eyes.x, eyes.z) * Mathf.Rad2Deg, -68f, 68f), dip = Mathf.Clamp(Mathf.Atan2(-eyes.y, new Vector2(eyes.x, eyes.z).magnitude) * Mathf.Rad2Deg * 0.8f, -10f, 42f), k2 = 1f - Mathf.Exp(-9f * dt);
            look = Mathf.Lerp(look, turn, k2); nod = Mathf.Lerp(nod, dip, k2);
            Set(B.Head, chest * Matrix4x4.TRS(neck - waist, Quaternion.Inverse(mid) * Quaternion.Euler(nod, look, lean * 0.5f), Vector3.one));
            Top = new Vector3(at.x, 0f, at.y) + (chest * Matrix4x4.TRS(neck - waist, Quaternion.identity, Vector3.one)).MultiplyPoint3x4(new Vector3(0f, 4f, 0f));

            // ---- arms: against his legs, the elbows bent
            for (int s = 0; s < 2; s++)
            {
                float sign = s == 0 ? -1f : 1f, sw = swing * (s == 0 ? 1f : -1f);
                if (does == Does.Kick || does == Does.Wind || hitT < 0.5f) sw = (s == 0 ? -1f : 1f) * (swing + reach);
                var from = Side(shoulder, s) - waist;
                var arm = Quaternion.Euler(sw * Mathf.Rad2Deg, 0f, sign * (spread * Mathf.Rad2Deg));
                Vector3 to = from + arm * new Vector3(sign * 0.35f, -2.36f, 0f), end = to + arm * Quaternion.Euler(-(bend + 0.35f * Mathf.Max(0f, -sw)) * Mathf.Rad2Deg, 0f, 0f) * new Vector3(sign * -0.25f, -2.1f, 0f);
                Set(B.ArmL + s * 2, chest * Along(from, to, arm * Vector3.forward));
                Set(B.ForeL + s * 2, chest * Along(to, end, arm * new Vector3(sign * -0.2f, 1f, 0.6f)));
            }

            // ---- legs
            for (int i = 0; i < 2; i++)
            {
                var f = i == 0 ? left : right;
                var top = pelvis.MultiplyPoint3x4(Side(hip, i) - seat);
                var flat = striding ? new Vector3(beside * f.x * 0.8f, 0f, f.x * (ahead < -0.3f ? -0.7f : Mathf.Max(0.35f, Mathf.Abs(ahead)))) : new Vector3(0f, 0f, f.x);
                var foot = root.MultiplyPoint3x4(new Vector3((i == 0 ? -1.05f : 1.05f) + flat.x, 1.05f + f.y, flat.z - 0.1f));
                var d = foot - top;
                float far = d.magnitude, most = thigh + shin - 0.02f;
                if (far > most) { d *= most / far; foot = top + d; far = most; }
                far = Mathf.Max(far, 1.2f);
                var n = d.normalized;
                float u = (thigh * thigh - shin * shin + far * far) / (2f * far), h = Mathf.Sqrt(Mathf.Max(0f, thigh * thigh - u * u));
                Vector3 front = way * new Vector3((i == 0 ? -1f : 1f) * (does == Does.Down ? 0.5f : 0.12f), does == Does.Down ? 1f : 0.15f, 1f); front = (front - n * Vector3.Dot(front, n)).normalized;
                var bent = top + n * u + front * h;
                Set(B.ThighL + i * 3, Along(top, bent, front)); Set(B.ShinL + i * 3, Along(bent, foot, front));
                Set(B.FootL + i * 3, Matrix4x4.TRS(foot, way * Quaternion.Euler(f.z * Mathf.Rad2Deg, i == 0 ? -7f : 7f, 0f), Vector3.one));
                if (i == 1) Boot = new Vector3(at.x, 0f, at.y) + foot + way * new Vector3(0f, -0.4f, 1.4f);
            }

            host.transform.localPosition = new Vector3(at.x, 0f, at.y);
            bool thin = there < 0.99f;
            if (thin != ghost) { ghost = thin; foreach (var r in parts) r.sharedMaterial = GiantsLook.Stuff(thin ? "Ghost" : "Man"); }
            block.SetVectorArray(bonesId, rows);
            block.SetVector(lookId, new Vector4(id / 5, numbers[id], Mathf.InverseLerp(0.35f, 1f, there), Mathf.Repeat(id * 0.37f, 1f)));
            block.SetVector(skinId, skin);
            foreach (var r in parts) r.SetPropertyBlock(block);
        }
    }
}
