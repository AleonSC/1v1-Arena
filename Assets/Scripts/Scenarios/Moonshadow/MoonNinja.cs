using Moon.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Moon
{
    /// <summary>
    /// A ninja on screen: its bent mesh, what it carries, its scarf, the trail of its blade, and the rods the lamps' light is
    /// kept off by. A straw double is one of these too, standing still.
    /// </summary>
    public sealed class MoonNinja
    {
        static readonly int bones = Shader.PropertyToID("_Bones"), state = Shader.PropertyToID("_State"), tint = Shader.PropertyToID("_Tint"), color = Shader.PropertyToID("_Color");
        static Mesh mesh;
        /// <summary>How the mesh lies in its file.</summary>
        public static Matrix4x4 Lies { get; private set; } = Matrix4x4.identity;
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        public readonly MoonBody Body = new MoonBody();
        public readonly MoonPose Pose = new MoonPose();
        public readonly GameObject Root;
        public readonly int Who;
        readonly MeshRenderer skin;
        readonly MoonModel katana, saya, bo, saiR, saiL, kunai, pipe, cracker, bomb, spike, hook;
        readonly Scarf scarf;
        readonly Trail right, left;
        readonly LineRenderer rope;
        readonly Vector4[] from = new Vector4[MoonLight.Rods], to = new Vector4[MoonLight.Rods];

        float flash, dark, stow, thrown;
        Vector3 last, hookTo;
        /// <summary>Seconds since the hook was let fly.</summary>
        float hookFor = 9f;

        public Vector3 Head => Body.At[MoonBody.Head] + Body.Turn[MoonBody.Head] * new Vector3(0f, 0.12f, 0.02f);
        public Vector3 ChestAt => Body.At[MoonBody.Chest];
        public Vector3 Fist => Body.GripR;
        public Vector3 Foot(bool leftOne) => Body.At[leftOne ? MoonBody.FootL : MoonBody.FootR] + Vector3.down * 0.07f;
        /// <summary>The middle of its blade.</summary>
        public Vector3 Blade => Body.GripR + Body.HoldR * Vector3.forward * 0.5f;

        public MoonNinja(Transform parent, int who)
        {
            Who = who;
            Root = new GameObject("Ninja " + (who + 1));
            Root.transform.SetParent(parent, false);
            var t = Root.transform;
            skin = Skin(t, MoonLook.Get("Ninja"), true);
            katana = MoonLook.Put("Katana", t); saya = MoonLook.Put("Saya", t); bo = MoonLook.Put("Bo", t); saiR = MoonLook.Put("Sai", t); saiL = MoonLook.Put("Sai", t);
            kunai = MoonLook.Put("Kunai", t); pipe = MoonLook.Put("Pipe", t); cracker = MoonLook.Put("Cracker", t); bomb = MoonLook.Put("Bomb", t); spike = MoonLook.Put("Spike", t); hook = MoonLook.Put("Hook", t);
            scarf = new Scarf(t, Color.Lerp(Make.PlayerColors[who], Color.black, 0.12f));
            right = new Trail(t); left = new Trail(t);
            rope = Rope(t);
        }

        static LineRenderer Rope(Transform parent)
        {
            var go = new GameObject("Rope");
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = Make.Unlit(new Color(0.2f, 0.19f, 0.2f));
            line.startWidth = line.endWidth = 0.018f;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.positionCount = 9;
            line.enabled = false;
            return line;
        }

        /// <summary>The mesh, bent by whatever bones it's given. It stays at the origin itself.</summary>
        public static MeshRenderer Skin(Transform parent, Material material, bool shadows)
        {
            if (mesh == null)
            {
                var source = Resources.Load<GameObject>("Moonshadow/Ninja");
                var filter = source != null ? source.GetComponentInChildren<MeshFilter>(true) : null;
                if (filter == null) Debug.LogError("Missing model: Resources/Moonshadow/Ninja");
                else { mesh = filter.sharedMesh; Lies = filter.transform.localToWorldMatrix; }
            }
            return MoonLook.Surface("Body", parent, mesh, material, shadows);
        }

        public bool Shown { get => Root.activeSelf; set { if (Root.activeSelf != value) Root.SetActive(value); } }

        /// <summary>It got a blow. way: from where; hard: 0 to 1.</summary>
        public void Hit(Figure f, Vector3 way, float hard, float light)
        {
            flash = Mathf.Max(flash, light);
            Pose.Knock(Quaternion.Euler(0f, -f.Face, 0f) * way, hard);
        }

        public void ThrowHook(Vector3 at) { hookTo = at; hookFor = 0f; }

        public void Update(Figure f, World world, float dt, bool still = false)
        {
            if ((f.Pos - last).sqrMagnitude > 2.3f) { scarf.Move(f.Pos - last); right.Clear(); left.Clear(); }
            last = f.Pos;
            hookFor += dt;
            flash = Mathf.MoveTowards(flash, 0f, dt * 6f);
            dark = Mathf.MoveTowards(dark, f.IsShadow ? 1f : 0f, dt * 7f);
            Pose.Update(f, world, dt);

            Vector3 up = Vector3.up;
            if (dark > 0f) world.Top(f.Pos.x, f.Pos.z, f.Pos.y + 0.6f, out up, out _);
            Body.Solve(Pose.Now, f.Pos, f.Face, Lies, 1f - Mathf.SmoothStep(0f, 1f, dark), up);
            Wear(skin, Body, f.Pos, new Vector4(flash, dark, f.Poison > 0f ? 0.6f + 0.4f * Mathf.Sin(Time.time * 6f) : 0f, Who));

            Carry(f, dt);
            scarf.Shown = dark < 0.5f;
            if (dt > 0f) scarf.Update(Body, f.Vel, f.Pos.y, dt);
            bool swings = f.Attacking && f.ActFor > f.Blow.Wind * 0.7f && f.ActFor < f.Blow.Wind + f.Blow.Live + 0.05f || f.Act == Act.Kill && f.ActFor > 0.28f && f.ActFor < 0.5f;
            Trails(f, swings, dt);
        }

        int layer;
        /// <summary>Puts all of it on a layer: one only its rival's camera draws, or back on everybody's (0).</summary>
        public void HideFrom(int on)
        {
            if (layer == on) return;
            layer = on;
            foreach (var t in Root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = on;
        }

        /// <summary>Hands the bones to the shader.</summary>
        public static void Wear(MeshRenderer skin, MoonBody body, Vector3 pos, Vector4 how)
        {
            skin.localBounds = new Bounds(pos + Vector3.up, Vector3.one * 4f);
            skin.GetPropertyBlock(block);
            block.SetMatrixArray(bones, body.Bones);
            block.SetVector(state, how);
            skin.SetPropertyBlock(block);
        }

        public void Tint(Color c)
        {
            skin.GetPropertyBlock(block);
            block.SetVector(tint, c);
            skin.SetPropertyBlock(block);
        }

        // ---------------------------------------------------------------- what it carries

        static void Place(MoonModel m, Vector3 at, Quaternion turn) => m.Root.SetPositionAndRotation(at, turn);

        void Carry(Figure f, float dt)
        {
            bool here = dark < 0.5f;
            var w = f.Kit.Weapon;
            katana.Shown = saya.Shown = here && w == Weapon.Katana;
            bo.Shown = here && w == Weapon.Bo;
            saiR.Shown = saiL.Shown = here && w == Weapon.Sai;
            stow = Mathf.MoveTowards(stow, Pose.Now.Stow > 0.5f ? 1f : 0f, dt * 8f);
            float s = Mathf.SmoothStep(0f, 1f, stow);
            Vector3 hips = Body.At[MoonBody.Hips], chest = Body.At[MoonBody.Chest];
            Quaternion low = Body.Turn[MoonBody.Hips], high = Body.Turn[MoonBody.Chest];
            if (!here) { }
            else if (w == Weapon.Katana)
            {
                Quaternion rests = low * Quaternion.LookRotation(new Vector3(-0.16f, -0.34f, -0.92f), Vector3.up);
                Vector3 mouth = hips + low * new Vector3(-0.17f, 0.1f, 0.13f);
                Place(saya, mouth, rests);
                Place(katana, Vector3.Lerp(Body.GripR, mouth - rests * Vector3.forward * 0.15f, s), Quaternion.Slerp(Body.HoldR, rests, s));
            }
            else if (w == Weapon.Bo)
            {
                Quaternion rests = high * Quaternion.LookRotation(new Vector3(0.62f, 0.78f, 0.05f), Vector3.back);
                Place(bo, Vector3.Lerp(Body.GripR, chest + high * new Vector3(0f, 0f, -0.17f), s), Quaternion.Slerp(Body.HoldR, rests, s));
            }
            else
            {
                Place(saiR, Vector3.Lerp(Body.GripR, hips + low * new Vector3(0.15f, 0.13f, -0.09f), s), Quaternion.Slerp(Body.HoldR, low * Quaternion.LookRotation(new Vector3(0.1f, -1f, -0.18f), Vector3.back), s));
                Place(saiL, Vector3.Lerp(Body.GripL, hips + low * new Vector3(-0.15f, 0.13f, -0.09f), s), Quaternion.Slerp(Body.HoldL, low * Quaternion.LookRotation(new Vector3(-0.1f, -1f, -0.18f), Vector3.back), s));
            }

            // What the left hand is about to throw. The sai goes into the belt for that long.
            bool throws = here && f.Act == Act.Throw, before = throws && f.ActFor < Rules.ThrowAt;
            thrown = Mathf.MoveTowards(thrown, throws || f.Act == Act.Cast || f.Aiming ? 1f : 0f, dt * 12f);
            if (w == Weapon.Sai && thrown > 0f && here) Place(saiL, Vector3.Lerp(saiL.Root.position, hips + low * new Vector3(-0.15f, 0.13f, -0.09f), thrown), Quaternion.Slerp(saiL.Root.rotation, low * Quaternion.LookRotation(new Vector3(-0.1f, -1f, -0.18f), Vector3.back), thrown));
            kunai.Shown = before && f.Throws == Tool.Kunai;
            spike.Shown = before && f.Throws == Tool.Caltrops;
            cracker.Shown = before && f.Throws == Tool.Firecrackers;
            bomb.Shown = before && f.Throws == Tool.Double || here && f.Act == Act.Cast && f.ActFor < 0.14f;
            pipe.Shown = throws && f.Throws == Tool.Blowpipe;
            foreach (var m in new[] { kunai, spike, cracker, bomb, pipe }) if (m.Shown) Place(m, Body.GripL, Body.HoldL);

            bool flies = here && hookFor < 0.35f && f.Mode != Mode.Hook, pulls = here && f.Mode == Mode.Hook;
            bool mine = throws && f.Throws == Tool.Hook && before;
            hook.Shown = flies || pulls || mine;
            rope.enabled = flies || pulls;
            if (mine) Place(hook, Body.GripL, Body.HoldL);
            if (!flies && !pulls) return;
            Vector3 a = Body.GripL, b = pulls ? f.Grip : Vector3.Lerp(a, hookTo, Mathf.Min(1f, hookFor / 0.13f) * (hookFor > 0.2f ? 1f - (hookFor - 0.2f) / 0.15f : 1f));
            Vector3 along = b - a;
            Place(hook, b, along.sqrMagnitude > 0.001f ? Quaternion.LookRotation(along) : Quaternion.identity);
            float slack = pulls ? 0.02f : 0.25f * (1f - Mathf.Clamp01(hookFor / 0.13f));
            for (int i = 0; i < rope.positionCount; i++)
            {
                float u = i / (rope.positionCount - 1f);
                rope.SetPosition(i, Vector3.Lerp(a, b, u) + Vector3.down * (slack * 4f * u * (1f - u)) + Body.HoldL * Vector3.right * (slack * 0.4f * Mathf.Sin(u * 14f + hookFor * 60f)));
            }
        }

        void Trails(Figure f, bool on, float dt)
        {
            var w = f.Kit.Weapon;
            on &= dark < 0.5f;
            Color c = f.Act == Act.Heavy ? new Color(1f, 0.86f, 0.62f, 0.5f) : f.Act == Act.Kill ? new Color(1f, 0.25f, 0.2f, 0.6f) : new Color(0.62f, 0.76f, 1f, 0.34f);
            Vector3 R(float z) => Body.GripR + Body.HoldR * new Vector3(0f, 0f, z);
            Vector3 L(float z) => Body.GripL + Body.HoldL * new Vector3(0f, 0f, z);
            Vector3 about = ChestAt;
            if (w == Weapon.Katana) { right.Update(on, about, R(0.3f), R(0.85f), c, dt); left.Update(false, about, about, about, c, dt); }
            else if (w == Weapon.Bo) { right.Update(on, about, R(0.35f), R(0.92f), c, dt); left.Update(on && f.Act == Act.Heavy, about, R(-0.35f), R(-0.9f), c, dt); }
            else
            {
                bool both = f.Act == Act.Heavy || f.Step == 3, one = f.Act == Act.Light && f.Step == 1;
                right.Update(on && !one, about, R(0.1f), R(0.46f), c, dt); left.Update(on && (both || one), about, L(0.1f), L(0.46f), c, dt);
            }
        }

        // ---------------------------------------------------------------- its shadow in the lamps' light

        /// <summary>What it keeps the light off with.</summary>
        public void Shade(MoonLight light, int body, Figure f)
        {
            if (!Shown || dark > 0.6f) { light.Body(body, Vector3.zero, 0f, from, to); return; }
            Vector3 At(int bone, float x, float y, float z) => Body.At[bone] + Body.Turn[bone] * new Vector3(x, y, z);
            int n = 0;
            void Rod(Vector3 a, Vector3 b, float r) { from[n] = new Vector4(a.x, a.y, a.z, r); to[n++] = b; }
            Rod(At(MoonBody.Head, 0f, 0.09f, 0.005f), At(MoonBody.Head, 0f, 0.15f, 0.01f), 0.108f);
            Rod(At(MoonBody.Chest, -0.1f, 0.13f, 0f), At(MoonBody.Chest, 0.1f, 0.13f, 0f), 0.095f);
            Rod(At(MoonBody.Chest, 0f, 0.05f, 0f), At(MoonBody.Hips, 0f, 0f, 0f), 0.14f);
            foreach (int arm in new[] { MoonBody.UpperL, MoonBody.UpperR })
            {
                Rod(Body.At[arm], Body.At[arm + 1], 0.056f);
                Rod(Body.At[arm + 1], At(arm + 2, 0f, 0f, 0.09f), 0.046f);
            }
            foreach (int leg in new[] { MoonBody.ThighL, MoonBody.ThighR })
            {
                Rod(Body.At[leg], Body.At[leg + 1], 0.085f);
                Rod(Body.At[leg + 1], At(leg + 2, 0f, -0.04f, 0.06f), 0.058f);
            }
            var w = f.Kit.Weapon;
            Transform one = w == Weapon.Katana ? katana.Root : w == Weapon.Bo ? bo.Root : saiR.Root;
            Rod(one.position + one.forward * (w == Weapon.Bo ? -0.92f : -0.1f), one.position + one.forward * (w == Weapon.Katana ? 0.85f : w == Weapon.Bo ? 0.92f : 0.46f), w == Weapon.Bo ? 0.017f : 0.014f);
            if (w == Weapon.Sai) Rod(saiL.Root.position - saiL.Root.forward * 0.08f, saiL.Root.position + saiL.Root.forward * 0.46f, 0.014f);
            else if (w == Weapon.Katana) Rod(saya.Root.position, saya.Root.position + saya.Root.forward * 0.72f, 0.018f);
            else Rod(from[0], to[0], 0.05f);
            Rod(scarf.At(1), scarf.At(4), 0.035f);
            Vector3 middle = At(MoonBody.Hips, 0f, 0.12f, 0f);
            float far = 0f;
            for (int i = 0; i < n; i++) far = Mathf.Max(far, Vector3.Distance(from[i], middle) + from[i].w, Vector3.Distance(to[i], middle) + from[i].w);
            light.Body(body, middle, far, from, to);
        }

        // ---------------------------------------------------------------- cloth and light

        /// <summary>The two loose ends of its scarf: points on a string, held at the neck.</summary>
        sealed class Scarf
        {
            const int Points = 10, Ends = 2;
            const float Apart = 0.085f;
            readonly Vector3[,] at = new Vector3[Ends, Points], was = new Vector3[Ends, Points];
            readonly Vector3[] corners = new Vector3[Ends * Points * 2], normals = new Vector3[Ends * Points * 2];
            readonly Mesh mesh = new Mesh { name = "Scarf" };
            readonly MeshRenderer renderer;
            Vector3 aside = Vector3.right;
            bool set;
            float time;

            public bool Shown { set { if (renderer.enabled != value) renderer.enabled = value; } }
            public Vector3 At(int i) => at[0, i];

            public Scarf(Transform parent, Color color)
            {
                mesh.MarkDynamic();
                var uv = new Vector2[corners.Length];
                var paint = new Color[corners.Length];
                var sides = new int[Ends * (Points - 1) * 6];
                int n = 0;
                for (int e = 0; e < Ends; e++)
                    for (int i = 0; i < Points; i++)
                    {
                        int k = (e * Points + i) * 2;
                        uv[k] = new Vector2(0f, i * Apart * 4f); uv[k + 1] = new Vector2(0.45f, i * Apart * 4f);
                        paint[k] = paint[k + 1] = Color.Lerp(color, Color.black, i == Points - 1 ? 0.5f : 0.25f * e);
                        if (i == Points - 1) continue;
                        foreach (int c in new[] { 0, 2, 1, 1, 2, 3 }) sides[n++] = k + c;
                    }
                mesh.vertices = corners; mesh.normals = normals; mesh.uv = uv; mesh.colors = paint; mesh.triangles = sides;
                renderer = MoonLook.Surface("Scarf", parent, mesh, MoonLook.Get("Cloth", true), true);
            }

            public void Move(Vector3 by)
            {
                for (int e = 0; e < Ends; e++) for (int i = 0; i < Points; i++) { at[e, i] += by; was[e, i] += by; }
            }

            public void Update(MoonBody body, Vector3 vel, float ground, float dt)
            {
                dt = Mathf.Min(dt, 0.04f);
                time += dt;
                Quaternion turn = body.Turn[MoonBody.Chest];
                Vector3 neck = body.At[MoonBody.Head], back = turn * Vector3.back, right = turn * Vector3.right;
                Vector3 chest = body.At[MoonBody.Chest], hips = body.At[MoonBody.Hips];
                for (int e = 0; e < Ends; e++)
                {
                    float side = e == 0 ? -1f : 1f, apart = e == 0 ? Apart : Apart * 0.78f;
                    Vector3 root = neck + turn * new Vector3(0.035f * side, -0.045f, -0.085f), first = root + back * 0.045f + right * (0.02f * side) - Vector3.up * 0.02f;
                    if (!set) for (int i = 0; i < Points; i++) at[e, i] = was[e, i] = root + back * (0.05f + 0.01f * i) + Vector3.down * (apart * i);
                    for (int i = 2; i < Points; i++)
                    {
                        // The air it's in, which gusts and flaps
                        float loose = i / (Points - 1f), t = time * 5.2f + e * 1.9f;
                        Vector3 air = new Vector3(0.9f, 0f, 0.35f) * (0.6f + 0.5f * Mathf.PerlinNoise(time * 0.5f, e)) + right * (Mathf.Sin(t - i * 0.9f) * (0.5f + 0.16f * vel.magnitude)) + Vector3.up * (Mathf.Sin(t * 1.37f - i * 0.7f) * 0.12f * vel.magnitude);
                        Vector3 v = (at[e, i] - was[e, i]) / dt, push = (air - v) * (3.2f + 2.2f * loose) + Vector3.down * 7.5f;
                        was[e, i] = at[e, i];
                        at[e, i] += Vector3.ClampMagnitude(v + push * dt, 14f) * dt;
                    }
                    at[e, 0] = root; at[e, 1] = first;
                    for (int go = 0; go < 4; go++)
                        for (int i = 2; i < Points; i++)
                        {
                            Vector3 d = at[e, i] - at[e, i - 1];
                            float far = d.magnitude;
                            if (far < 1e-5f) continue;
                            Vector3 fix = d * ((far - apart) / far);
                            if (i == 2) at[e, i] -= fix; else { at[e, i] -= fix * 0.55f; at[e, i - 1] += fix * 0.45f; }
                            Keep(ref at[e, i], chest, hips, 0.155f);
                            if (at[e, i].y < ground + 0.02f && ground > neck.y - 2.2f) at[e, i].y = ground + 0.02f;
                        }
                }
                set = true;
                aside = Vector3.Slerp(aside, right, 1f - Mathf.Exp(-12f * dt));
                var box = new Bounds(neck, Vector3.zero);
                for (int e = 0; e < Ends; e++)
                    for (int i = 0; i < Points; i++)
                    {
                        Vector3 along = at[e, Mathf.Min(i + 1, Points - 1)] - at[e, Mathf.Max(i - 1, 0)];
                        Vector3 across = Vector3.Cross(Vector3.Cross(along, aside), along);
                        across = across.sqrMagnitude < 1e-8f ? aside : across.normalized;
                        // It twists a little on its way down.
                        across = Quaternion.AngleAxis(18f * Mathf.Sin(time * 2.1f + i * 0.6f + e), along) * across;
                        float wide = Mathf.Lerp(0.035f, 0.062f, Mathf.Min(1f, i / 3f)) * (e == 0 ? 1f : 0.85f);
                        int k = (e * Points + i) * 2;
                        corners[k] = at[e, i] - across * wide; corners[k + 1] = at[e, i] + across * wide;
                        normals[k] = normals[k + 1] = Vector3.Cross(along, across).normalized;
                        box.Encapsulate(at[e, i]);
                    }
                box.Expand(0.3f);
                mesh.vertices = corners;
                mesh.normals = normals;
                mesh.bounds = box;
            }

            /// <summary>Out of its back.</summary>
            static void Keep(ref Vector3 p, Vector3 a, Vector3 b, float r)
            {
                Vector3 way = b - a, on = a + way * Mathf.Clamp01(Vector3.Dot(p - a, way) / Mathf.Max(way.sqrMagnitude, 1e-5f)), off = p - on;
                if (off.sqrMagnitude < r * r && off.sqrMagnitude > 1e-8f) p = on + off.normalized * r;
            }
        }

        /// <summary>Where a blade has just been.</summary>
        sealed class Trail
        {
            const int Most = 34, Between = 4;
            const float For = 0.13f;
            readonly Vector3[] near = new Vector3[Most], tip = new Vector3[Most];
            readonly float[] age = new float[Most];
            int count;
            readonly Vector3[] corners = new Vector3[Most * 2];
            readonly Vector2[] uv = new Vector2[Most * 2];
            readonly Color[] paint = new Color[Most * 2];
            readonly Mesh mesh = new Mesh { name = "Trail" };
            readonly MeshRenderer renderer;
            Vector3 lastNear, lastTip, lastAbout;
            bool had;

            public Trail(Transform parent)
            {
                mesh.MarkDynamic();
                var sides = new int[(Most - 1) * 6];
                for (int i = 0, n = 0; i < Most - 1; i++) foreach (int c in new[] { 0, 2, 1, 1, 2, 3 }) sides[n++] = i * 2 + c;
                mesh.vertices = corners; mesh.uv = uv; mesh.colors = paint; mesh.triangles = sides;
                mesh.bounds = MoonLook.Everywhere;
                var m = MoonLook.New("Trail", "MoonGlow");
                m.SetFloat("_Shape", 1f);
                m.SetVector("_Color", Color.white);
                renderer = MoonLook.Surface("Trail", parent, mesh, m);
                renderer.enabled = false;
            }

            public void Clear() { count = 0; had = false; renderer.enabled = false; }

            public void Update(bool on, Vector3 about, Vector3 a, Vector3 b, Color c, float dt)
            {
                for (int i = 0; i < count; i++) age[i] += dt;
                while (count > 0 && age[count - 1] > For) count--;
                if (on && dt > 0f)
                {
                    // It goes round, so the places in between lie on a bow and not on a line.
                    for (int k = had ? 1 : Between; k <= Between; k++)
                    {
                        float t = k / (float)Between;
                        Vector3 mid = had ? Vector3.Lerp(lastAbout, about, t) : about;
                        if (count == Most) count--;
                        for (int i = count; i > 0; i--) { near[i] = near[i - 1]; tip[i] = tip[i - 1]; age[i] = age[i - 1]; }
                        near[0] = had ? mid + Vector3.Slerp(lastNear - lastAbout, a - about, t) : a;
                        tip[0] = had ? mid + Vector3.Slerp(lastTip - lastAbout, b - about, t) : b;
                        age[0] = dt * (1f - t);
                        count++;
                    }
                    lastNear = a; lastTip = b; lastAbout = about;
                }
                had = on && dt > 0f || had && on;
                renderer.enabled = count > 1;
                if (count < 2) return;
                for (int i = 0; i < Most; i++)
                {
                    int k = Mathf.Min(i, count - 1);
                    corners[i * 2] = near[k]; corners[i * 2 + 1] = tip[k];
                    float u = Mathf.Clamp01(1f - age[k] / For);
                    uv[i * 2] = new Vector2(u, 0f); uv[i * 2 + 1] = new Vector2(u, 1f);
                    paint[i * 2] = paint[i * 2 + 1] = c;
                }
                mesh.vertices = corners; mesh.uv = uv; mesh.colors = paint;
                block.Clear();
                block.SetVector(color, new Color(c.r, c.g, c.b, 1f));
                renderer.SetPropertyBlock(block);
            }
        }
    }
}
