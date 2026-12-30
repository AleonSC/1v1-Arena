using Den;
using Den.Sim;
using Foresight;
using Scrap.Sim;
using UnityEngine;

namespace Scrap
{
    /// <summary>
    /// Everything on screen but the writing. It only reads the Box, so it looks the same to everybody; what flies about when something
    /// breaks is each machine's own (Litter, ScrapFx).
    /// </summary>
    public sealed class ScrapView : IPicture<Box>
    {
        static readonly int at = Shader.PropertyToID("_ScrapAt"), ahead = Shader.PropertyToID("_ScrapAhead"), mark = Shader.PropertyToID("_ScrapMark");
        static readonly Color hot = new Color(1f, 0.72f, 0.36f), white = new Color(0.92f, 0.96f, 1f), pale = new Color(1f, 0.90f, 0.70f);

        struct Shown { public Vector3 At; public Quaternion Turn; public float Angle; }

        readonly Transform root;
        readonly ScrapPlace place;
        readonly ScrapFx fx;
        readonly ScrapRobot[] robots = new ScrapRobot[2];
        readonly DenKid[] kids = new DenKid[2];
        readonly Litter litter = new Litter();
        readonly MeshFilter[] pieces = new MeshFilter[90];
        readonly MeshRenderer[] piecesSeen = new MeshRenderer[90];
        readonly Mesh block, nut;
        readonly MeshRenderer[] arrows = new MeshRenderer[2];
        readonly Shown[] was = new Shown[2], now = new Shown[2];
        readonly Slip[] slip = new Slip[2];
        readonly Spin[] spin = new Spin[2];
        readonly Vector4[] shadeAt = new Vector4[2], shadeAhead = new Vector4[2];
        readonly float[] flinch = new float[2], steer = new float[2], go = new float[2], pop = new float[2], smoke = new float[2];
        readonly Camera camera;
        readonly ScrapEyes eyes;
        /// <summary>Whose machine this is: 0, 1, -1 if both play on it, -2 if nobody does.</summary>
        readonly int viewer;

        /// <summary>1 right after a blow: the picture jumps in at it.</summary>
        float punch;
        float time, lively, shake, house = 1f, litterLeft;
        Vector3 eye, look, way;
        float lens = 45f;
        bool placed;
        Phase phase;

        public Camera Camera => camera;
        public ScrapFx Fx => fx;
        /// <summary>Seen from where they stand, instead of from right behind the robot.</summary>
        public bool FromBooth;
        /// <summary>0 to 1: how loud the crowd is.</summary>
        public float Lively => lively;
        public Vector3 At(int p) => robots[p].Root.position;

        public ScrapView(Transform parent, int viewer)
        {
            this.viewer = viewer;
            root = new GameObject("Spare Parts").transform;
            root.SetParent(parent, false);
            place = new ScrapPlace(root);
            fx = new ScrapFx(root);
            DenLook.Prepare();
            for (int p = 0; p < 2; p++)
            {
                robots[p] = new ScrapRobot(root, p);
                kids[p] = new DenKid(root, "Driver " + (p + 1));
                kids[p].Dress(GameManager.Dressed(p));
            }
            var shop = new Shop();
            shop.Box(Vector3.zero, Vector3.one, new Stuff(Stuff.Armour, Color.white, 0f, 0.3f), 0f);
            block = shop.Bake("Piece");
            shop.Turned(Vector3.zero, Vector3.up, Stuff.Steel, 6, new Vector2(0.45f, -0.6f), new Vector2(1f, -0.6f), new Vector2(1f, 0.6f), new Vector2(0.45f, 0.6f), new Vector2(0.45f, -0.6f));
            nut = shop.Bake("Nut");
            for (int i = 0; i < pieces.Length; i++)
            {
                piecesSeen[i] = Shop.Hang(root, "Piece", block, robots[0].Metal);
                pieces[i] = piecesSeen[i].GetComponent<MeshFilter>();
                piecesSeen[i].enabled = false;
            }
            for (int p = 0; p < 2; p++)
            {
                // First fainter, through whatever is in the way (mostly the robot itself), then as it is.
                for (int kind = 15; kind >= 14; kind--)
                {
                    Arrow(shop, kind, 0.035f, 0f, new Color(0.02f, 0.02f, 0.03f, 0.75f));
                    Arrow(shop, kind, 0f, 0.002f, new Color(0.45f, 1f, 0.25f)); // like nothing else in the box
                }
                arrows[p] = Shop.Hang(root, "Arrow", shop.Bake("Arrow"), Shop.Air(-8), false);
                arrows[p].enabled = false;
            }
            camera = Make.Cam(root, "Spare Parts camera", new Color(0.055f, 0.060f, 0.085f));
            camera.nearClipPlane = 0.08f;
            camera.farClipPlane = 70f;
            eyes = camera.gameObject.AddComponent<ScrapEyes>();
            var post = camera.GetComponent<PostFx>();
            post.Set(0.42f, 0.90f, 0.36f, 1.08f, 0.22f);
            post.Dark = new Color(0.94f, 0.98f, 1.05f);
            post.Light = new Color(1.04f, 1.0f, 0.96f);
            post.Occlusion = 0.55f;
            post.Grain = 0.06f;
        }

        public void Destroy()
        {
            place.Destroy(); fx.Destroy();
            foreach (var r in robots) r.Destroy();
            foreach (var a in arrows) { Object.Destroy(a.GetComponent<MeshFilter>().sharedMesh); Object.Destroy(a.sharedMaterial); }
            Object.Destroy(block); Object.Destroy(nut);
            if (root != null) Object.Destroy(root.gameObject);
        }

        // ---------------------------------------------------------------- where the robots are

        static Shown Of(Box box, int p) { var r = box.Robots[p]; return new Shown { At = r.At, Turn = r.Turn, Angle = r.Angle }; }

        /// <summary>From one step to the next: what was the newest is now the one before.</summary>
        public void Tick(Box box) { for (int p = 0; p < 2; p++) { was[p] = now[p]; now[p] = Of(box, p); } }
        /// <summary>Straight there: nothing in between.</summary>
        public void Jump(Box box) { for (int p = 0; p < 2; p++) { was[p] = now[p] = Of(box, p); slip[p] = default; spin[p] = default; } placed = false; }
        public void Follow(Box before, Box box) { for (int p = 0; p < 2; p++) { was[p] = Of(before, p); now[p] = Of(box, p); } }

        static Vector3 Mid(Box a, Box b, int p, float k) => Vector3.Lerp(a.Robots[p].At, b.Robots[p].At, k);
        static Quaternion Way(Box a, Box b, int p, float k) => Quaternion.Slerp(a.Robots[p].Turn, b.Robots[p].Turn, k);
        void IPicture<Box>.Mark(Box before, Box box, float blend) { for (int p = 0; p < 2; p++) { slip[p].Mark(Mid(before, box, p, blend)); spin[p].Mark(Way(before, box, p, blend)); } }
        void IPicture<Box>.Settle(Box before, Box box, float blend) { for (int p = 0; p < 2; p++) { slip[p].Settle(Mid(before, box, p, blend), 2f); spin[p].Settle(Way(before, box, p, blend)); } }
        void IPicture<Box>.Fade(float left) { for (int p = 0; p < 2; p++) { slip[p].Fade(left); spin[p].Fade(left); } }

        // ---------------------------------------------------------------- every frame

        public void Draw(Box box, float blend, float dt)
        {
            time += dt;
            bool building = box.Phase == Phase.Build;
            if (phase != box.Phase) { if (box.Phase == Phase.Build || phase == Phase.Build) { placed = false; litter.Clear(); } phase = box.Phase; }
            lively = Mathf.MoveTowards(lively, box.Phase == Phase.Over ? 0.9f : box.Phase == Phase.Set ? 0.6f : 0.15f, dt * 0.35f);
            house = Mathf.MoveTowards(house, box.Phase == Phase.Set && box.Age < 2.4f ? 0.35f : 1f, dt * 1.8f);
            fx.Update(dt);
            place.Show(box, building, fx.Now, house, lively, dt);

            for (int p = 0; p < 2; p++)
            {
                var r = box.Robots[p];
                Vector3 pos;
                Quaternion turn;
                float angle = now[p].Angle;
                if (building)
                {
                    var s = r.Spec;
                    pop[p] = Mathf.Max(0f, pop[p] - dt * 3.2f);
                    turn = Quaternion.Euler(0f, place.Table(p) + (p == 0 ? 205f : 155f), 0f);
                    float hop = Mathf.Sin(Mathf.Clamp01(1f - pop[p]) * Mathf.PI) * 0.07f * (pop[p] > 0f ? 1f : 0f);
                    pos = new Vector3(p == 0 ? -ScrapPlace.TableAt : ScrapPlace.TableAt, ScrapPlace.TableUp + s.Half(1) + Spec.Clearance + hop, 0f) - turn * s.Middle;
                    // It shows what it can do.
                    angle = s.Weapon.Spins ? time * 7f % (2f * Mathf.PI) : Mathf.Max(0f, Mathf.Sin(time * 1.3f)) * (r.Build.Weapon == Weapon.Hammer ? 1.6f : 0.7f);
                }
                else
                {
                    pos = Vector3.Lerp(was[p].At, now[p].At, blend) + slip[p].By;
                    turn = spin[p].By * Quaternion.Slerp(was[p].Turn, now[p].Turn, blend);
                    if (r.Spec.Weapon.Spins) { float d = Mathf.Repeat(now[p].Angle - was[p].Angle + Mathf.PI, 2f * Mathf.PI) - Mathf.PI; angle = Mathf.Abs(r.Rate) > 60f ? now[p].Angle + time * 40f : was[p].Angle + d * blend; }
                    else angle = Mathf.Lerp(was[p].Angle, now[p].Angle, blend);
                }
                robots[p].Show(r, pos, turn, angle, dt);
                var spec = robots[p].Spec;
                Vector3 mid = pos + turn * spec.Middle, f = turn * Vector3.forward;
                f.y = 0f; f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward;
                shadeAt[p] = new Vector4(mid.x, mid.y, mid.z, spec.Half(0) + 0.03f);
                shadeAhead[p] = new Vector4(f.x, f.z, spec.Half(2), Mathf.Max(0f, mid.y - spec.Half(1)));
                Point(box, p, mid, f, (turn * Vector3.forward).y);
                if (!building && dt > 0f) Trouble(box, p, dt);
            }
            Shader.SetGlobalVectorArray(at, shadeAt); Shader.SetGlobalVectorArray(ahead, shadeAhead);
            if (!building) Loose(box, dt);
            Drivers(box, building, dt);
            Look(box, building, dt);
        }

        /// <summary>An arrow flat on the floor that points ahead, with its tail at the origin; bigger all round by an edge.</summary>
        static void Arrow(Shop shop, int kind, float edge, float up, Color c)
        {
            int A(float x, float z) => shop.Air(new Vector3(x, up, z), Vector3.up, c, 0f, 0f, kind);
            float neck = 0.20f - edge, wide = 0.21f + edge * 1.9f, tip = 0.46f + edge * 1.5f, stem = 0.075f + edge;
            shop.Four(A(-stem, -edge), A(stem, -edge), A(stem, neck), A(-stem, neck));
            shop.Three(A(-wide, neck), A(wide, neck), A(0f, tip));
        }

        /// <summary>The arrow in front of whoever plays here: which way "forward" drives.</summary>
        void Point(Box box, int p, Vector3 mid, Vector3 ahead, float steep)
        {
            var r = box.Robots[p];
            bool mine = viewer == p || viewer == -1, driving = box.Phase == Phase.Fight || box.Phase == Phase.Set && box.Age >= 2.3f;
            // On its nose or tail there is no ahead, and in the pit no floor.
            float seen = mine && driving && !r.Dead && mid.y > -0.05f ? Mathf.Clamp01((0.92f - Mathf.Abs(steep)) * 5f) : 0f;
            if (arrows[p].enabled != seen > 0f) arrows[p].enabled = seen > 0f;
            if (seen <= 0f) return;
            var s = r.Spec;
            // Clear of a weapon that sticks out in front. The hammer swings overhead, and a flame is no part of the robot.
            float front = s.Half(2);
            if (r.Build.Weapon != Weapon.Hammer && r.Build.Weapon != Weapon.Flame) front = Mathf.Max(front, s.Hub.z - s.Middle.z + s.Radius);
            var t = arrows[p].transform;
            t.localPosition = new Vector3(mid.x, 0.012f, mid.z) + ahead * (front + 0.08f);
            t.localRotation = Quaternion.LookRotation(ahead, Vector3.up);
            arrows[p].sharedMaterial.SetFloat(mark, seen);
        }

        /// <summary>What keeps coming out of a robot: smoke, fire, and what its weapon does to the floor.</summary>
        void Trouble(Box box, int p, float dt)
        {
            var r = box.Robots[p];
            Vector3 mid = At(p) + robots[p].Root.rotation * r.Spec.Middle;
            float ill = r.Dead ? 0.8f : 0f;
            for (int i = 0; i < 5; i++) if (r.Parts[i] <= 0f) ill += 0.25f;
            ill = Mathf.Clamp01(ill + Mathf.Clamp01(r.Heat - 0.5f) + (r.Fire > 0f ? 0.8f : 0f));
            smoke[p] += dt * ill * 16f;
            while (smoke[p] >= 1f)
            {
                smoke[p] -= 1f;
                Vector3 from = mid + robots[p].Root.rotation * new Vector3(Random.Range(-0.2f, 0.2f), 0.08f, Random.Range(-0.25f, 0.2f));
                float dark = r.Fire > 0f ? 0.05f : 0.16f;
                fx.Puff(from, new Vector3(0f, 0.8f, 0f), new Color(dark, dark, dark * 1.1f, 0.35f + 0.25f * ill), 0.16f, 1.7f);
                if (r.Fire > 0f) for (int k = 0; k < 2; k++) fx.Add(ScrapFx.Fire, from + Random.insideUnitSphere * 0.12f, new Vector3(0f, 1.0f, 0f) + r.Vel * 0.5f, Color.white, Random.Range(0.10f, 0.20f), Random.Range(0.3f, 0.6f), -0.6f, 1f);
                if (r.Fire <= 0f && Random.value < 0.25f * ill) fx.Sparks(from, Vector3.up, 4, 2.4f, pale, 0.003f);
            }
            if (r.Fire > 0f) fx.Light(mid + Vector3.up * 0.25f, new Color(1f, 0.42f, 0.10f), 0.5f + 0.15f * Mathf.Sin(time * 31f), 0.12f);
            if (r.Build.Weapon == Weapon.Flame && r.Rate > 0.05f)
            {
                Vector3 nose = At(p) + robots[p].Root.rotation * (r.Spec.Hub + Vector3.forward * 0.07f), f = robots[p].Root.forward;
                for (int k = 0; k < 4; k++)
                    fx.Add(ScrapFx.Fire, nose + f * Random.value * 0.10f, f * Random.Range(4.2f, 6f) * r.Rate + Random.insideUnitSphere * 0.5f + r.Vel, Color.white, Random.Range(0.07f, 0.17f), Random.Range(0.22f, 0.42f), -0.9f, 2.4f);
                if (Random.value < 0.3f) fx.Puff(nose + f * 1.2f, f * 1.5f + Vector3.up * 0.6f, new Color(0.06f, 0.05f, 0.05f, 0.3f), 0.2f, 1f);
                fx.Light(nose + f * 0.5f, new Color(1f, 0.45f, 0.12f), 0.9f, 0.1f);
            }
        }

        void Loose(Box box, float dt)
        {
            litterLeft = Mathf.Min(litterLeft + dt, 0.05f);
            while (litterLeft >= Rules.Frame) { litterLeft -= Rules.Frame; litter.Step(box, Rules.Frame); }
            for (int i = 0; i < pieces.Length; i++)
            {
                ref var q = ref litter.All[i];
                if (piecesSeen[i].enabled != q.On) piecesSeen[i].enabled = q.On;
                if (!q.On) continue;
                var t = piecesSeen[i].transform;
                t.localPosition = q.At + q.Vel * (q.Rests ? 0f : litterLeft);
                t.localRotation = q.Turn;
            }
        }

        void Shed(int kind, int who, int what, Vector3 where, Quaternion turn, Vector3 half, float mass, Vector3 vel, Vector3 spun)
        {
            int i = litter.Shed(kind, who, what, where, turn, half, mass, vel, spun);
            if (i < 0) return;
            bool whole = kind == Litter.Wheel || kind == Litter.Weapon;
            pieces[i].sharedMesh = kind == Litter.Wheel ? robots[who].WheelMesh : kind == Litter.Weapon ? robots[who].WeaponMesh : kind == Litter.Nut ? nut : block;
            piecesSeen[i].sharedMaterial = robots[who].Metal;
            piecesSeen[i].transform.localScale = whole ? Vector3.one : half;
        }

        void Drivers(Box box, bool building, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                float s = p == 0 ? -1f : 1f;
                var pad = box.Drove(p);
                bool alone = building && viewer >= 0 && viewer != p;
                kids[p].Shown = !alone;
                flinch[p] = Mathf.MoveTowards(flinch[p], 0f, dt * 1.6f);
                steer[p] = Mathf.Lerp(steer[p], building ? 0f : Mathf.Clamp(pad.Turn + pad.Side, -1f, 1f), 1f - Mathf.Exp(-dt * 9f));
                go[p] = Mathf.Lerp(go[p], building ? 0f : pad.Go, 1f - Mathf.Exp(-dt * 7f));
                Vector3 pos = building ? new Vector3(s * ScrapPlace.TableAt + (viewer < 0 ? s : 1f) * 1.32f, 0f, 0.35f) : new Vector3(s * ScrapPlace.DriverAt, ScrapPlace.DriverUp + 0.01f, 0f);
                Quaternion turn = Quaternion.Euler(0f, building ? (viewer < 0 ? -s : -1f) * 118f : -90f * s, 0f);
                Vector3 eye_ = building ? new Vector3(s * ScrapPlace.TableAt, 0.4f, 0f) : Vector3.Lerp(At(p), At(1 - p), 0.35f);
                if (box.Phase == Phase.Over && box.Age > 1.6f) eye_ = camera.transform.position; // they turn to whoever looks
                float end = box.Phase == Phase.Over ? Q.Ease(0.5f, 1.2f, box.Age) : 0f;
                kids[p].Root.localPosition = pos;
                kids[p].Root.localRotation = turn;
                kids[p].Show(new Driver
                {
                    T = time + p * 3.3f, Steer = steer[p], Go = go[p], Fire = pad.Fire ? 1f : 0f, Flinch = building ? 0f : flinch[p],
                    Cheer = box.Winner == p ? end : building && pop[p] > 0.05f ? 0.0f : 0f, Sulk = box.Winner != p ? end : 0f, Eyes = Quaternion.Inverse(turn) * (eye_ - pos),
                });
            }
        }

        // ---------------------------------------------------------------- the camera

        static float Soft(float per, float dt) => 1f - Mathf.Exp(-per * dt);

        void Look(Box box, bool building, float dt)
        {
            Vector3 wantEye, wantLook;
            float wantLens = 45f, quick = 5f;
            if (building)
            {
                if (viewer >= 0)
                {
                    // The panel is on the left, so the robot is to the right of the middle.
                    float x = viewer == 0 ? -ScrapPlace.TableAt : ScrapPlace.TableAt, wide = Mathf.Min(1f, camera.aspect / 1.78f);
                    wantLook = new Vector3(x - 0.62f * wide, 0.46f, 0f);
                    wantEye = new Vector3(x - 0.62f * wide + 0.25f, 1.28f, -3.3f / Mathf.Lerp(0.75f, 1f, wide));
                }
                else { wantLook = new Vector3(0f, 0.62f, 0f); wantEye = new Vector3(0f, 1.95f, -7.3f / Mathf.Clamp(camera.aspect / 1.78f, 0.7f, 1.1f)); wantLens = 49f; }
                wantEye += new Vector3(Mathf.Sin(time * 0.31f) * 0.06f, Mathf.Sin(time * 0.23f) * 0.03f, 0f);
            }
            else if (box.Phase == Phase.Set && box.Age < 2.3f)
            {
                // Past the one, then past the other, with whoever drives it behind.
                int p = viewer == 1 ? (box.Age < 1.15f ? 0 : 1) : box.Age < 1.15f ? 1 : 0;
                float s = p == 0 ? -1f : 1f, k = box.Age < 1.15f ? box.Age / 1.15f : (box.Age - 1.15f) / 1.15f;
                wantEye = new Vector3(s * (2.35f - 0.15f * k), 0.34f + 0.05f * k, (0.9f - 0.5f * k) * s);
                wantLook = new Vector3(s * 5.4f, 0.62f, -0.12f * s);
                wantLens = 42f;
                quick = 400f;
            }
            else if (box.Phase == Phase.Over && box.Age > 1.9f && box.Winner >= 0)
            {
                float s = box.Winner == 0 ? -1f : 1f, k = Q.Ease(1.9f, 5f, box.Age);
                wantLook = new Vector3(s * ScrapPlace.DriverAt, ScrapPlace.DriverUp + 1.06f, 0f);
                wantEye = new Vector3(s * (ScrapPlace.DriverAt - 1.52f + 0.2f * k), ScrapPlace.DriverUp + 0.95f, 0.7f - 0.5f * k);
                wantLens = 58f;
                quick = 400f;
            }
            else if (box.Phase == Phase.Over)
            {
                int down = box.Winner >= 0 ? 1 - box.Winner : 0;
                Vector3 mid = At(down); mid.y = Mathf.Max(0.1f, mid.y);
                float a = box.Age * 0.35f + 0.8f;
                wantLook = mid;
                wantEye = mid + new Vector3(Mathf.Sin(a) * (mid.x > 0f ? -1f : 1f), 0.5f, Mathf.Cos(a) * (mid.z > 0f ? -1f : 1f)) * 2.5f;
                quick = 6f;
            }
            else if (viewer >= 0)
            {
                int foe = 1 - viewer;
                Vector3 me = At(viewer), them = At(foe), to = them - me;
                me.y = Mathf.Max(0f, me.y); them.y = Mathf.Clamp(them.y, 0f, 1.5f);
                to.y = 0f;
                float far = to.magnitude;
                if (!placed) way = viewer == 0 ? Vector3.right : Vector3.left;
                if (far > 0.75f) way = Vector3.Slerp(way, to / far, Soft(3.4f * Mathf.Clamp01((far - 0.5f) * 0.8f), dt)).normalized;
                if (FromBooth)
                {
                    float s = viewer == 0 ? -1f : 1f;
                    wantEye = new Vector3(s * (ScrapPlace.DriverAt + 1.15f), ScrapPlace.DriverUp + 1.75f, 0.75f);
                    wantLook = Vector3.Lerp(me, them, 0.4f) * 0.8f;
                    wantLens = 50f;
                }
                else
                {
                    wantEye = me - way * 2.75f + Vector3.up * 1.72f;
                    // Not through whoever stands out there: rather a little steeper.
                    Vector3 free = new Vector3(Mathf.Clamp(wantEye.x, -5.75f, 5.75f), wantEye.y, Mathf.Clamp(wantEye.z, -5.75f, 5.75f));
                    free.y += (free - wantEye).magnitude * 0.40f;
                    wantEye = free;
                    wantLook = Vector3.Lerp(me, them, Mathf.Clamp(1.3f / Mathf.Max(1.3f, far), 0.28f, 0.55f)) + Vector3.up * 0.16f;
                    wantLens = 56f;
                }
            }
            else
            {
                // Both at once, from the side.
                Vector3 mid = (At(0) + At(1)) * 0.5f, apart = At(0) - At(1);
                float wide = Mathf.Max(Mathf.Abs(apart.x) / Mathf.Max(1f, camera.aspect), Mathf.Abs(apart.z) * 0.8f);
                mid.y = 0.1f;
                wantEye = new Vector3(mid.x * 0.55f, 4.9f + wide * 0.10f, Mathf.Max(-5.8f, Mathf.Clamp(mid.z, -3f, 3f) * 0.5f - 5.2f)); // inside, so that no rail is in the way
                wantLook = new Vector3(mid.x * 0.8f, 0f, mid.z * 0.75f - 0.2f);
                wantLens = Mathf.Clamp(36f + wide * 5.2f, 42f, 72f);
                quick = 3.5f;
            }
            if (!placed) { eye = wantEye; look = wantLook; lens = wantLens; placed = true; }
            float soft = Soft(quick, dt);
            eye = Vector3.Lerp(eye, wantEye, soft); look = Vector3.Lerp(look, wantLook, Soft(quick * 1.6f, dt)); lens = Mathf.Lerp(lens, wantLens, soft);
            shake = Mathf.MoveTowards(shake, 0f, dt * 2.4f);
            float much = shake * shake * 0.075f, t = time * 41f;
            Vector3 off = new Vector3(Mathf.Sin(t) + Mathf.Sin(t * 1.7f), Mathf.Sin(t * 1.3f) + Mathf.Sin(t * 2.1f), 0f) * much;
            punch = Mathf.MoveTowards(punch, 0f, dt * 4f);
            camera.fieldOfView = lens * (1f - 0.17f * punch * punch);
            camera.transform.localPosition = eye + off;
            camera.transform.localRotation = Quaternion.LookRotation(look + off * 0.4f - eye, Vector3.up);
        }

        void Shake(Vector3 where, float much) => shake = Mathf.Max(shake, Mathf.Clamp01(much * Mathf.Clamp(4.5f / Mathf.Max(1f, (where - eye).magnitude), 0.2f, 1.2f)));

        // ---------------------------------------------------------------- what happens

        static Color SparksOf(Sim.Metal m) => m == Sim.Metal.Titanium ? white : m == Sim.Metal.Steel ? hot : pale;
        static bool Burns(Sim.Metal m) => m != Sim.Metal.Plastic && m != Sim.Metal.Carbon;

        public void Happen(Box box, in Moment e)
        {
            Vector3 p = e.At, w = e.Way.sqrMagnitude > 0.01f ? e.Way : Vector3.up;
            int who = Mathf.Clamp(e.Who, 0, 1);
            var made = box.Robots[1 - who].Build.Metal;
            switch (e.Kind)
            {
                case Happening.Choice: case Happening.Row: if (e.Kind == Happening.Choice) { pop[who] = 1f; } break;
                case Happening.Strike:
                {
                    float hard = Mathf.Clamp01(Mathf.Sqrt(e.Power / 9000f));
                    bool metal = e.What != 0 || Burns(made);
                    if (metal) fx.Sparks(p, w + Vector3.up * 0.35f, (int)(8 + 70 * hard), 3f + 8f * hard, e.What == 0 ? SparksOf(made) : hot);
                    else for (int i = 0; i < 6 + 22 * hard; i++) fx.Add(ScrapFx.Chip, p, (w + Random.insideUnitSphere + Vector3.up * 0.4f) * (1.5f + 4f * hard), made == Sim.Metal.Carbon ? new Color(0.05f, 0.05f, 0.06f) : new Color(0.8f, 0.8f, 0.76f), Random.Range(0.006f, 0.016f), Random.Range(0.5f, 1.1f), 9f, 0.8f);
                    fx.Add(ScrapFx.Flash, p + w * 0.03f, Vector3.zero, metal ? pale : white, 0.10f + 0.38f * hard, 0.07f + 0.05f * hard);
                    fx.Light(p + w * 0.12f, new Color(1f, 0.78f, 0.5f), 0.15f + 1.3f * hard, 0.10f + 0.14f * hard);
                    if (hard > 0.45f)
                    {
                        fx.Add(ScrapFx.Ring, p, Vector3.zero, new Color(pale.r, pale.g, pale.b, 0.5f), 0.25f + 0.35f * hard, 0.18f, 0f, 0f, w.normalized);
                        fx.Puff(p, w * 1.2f, new Color(0.30f, 0.30f, 0.32f, 0.30f), 0.16f, 0.9f, 3);
                        for (int i = 0; i < 1 + 4 * hard; i++)
                        {
                            float s = Random.Range(0.006f, 0.022f);
                            bool shard = Random.value < 0.5f && e.What != 3;
                            Shed(shard ? Litter.Shard : Litter.Nut, e.What == 3 ? who : 1 - who, 0, p + w * 0.05f, Random.rotation, shard ? new Vector3(s, 0.002f, s * 1.7f) : new Vector3(0.009f, 0.006f, 0.009f), 0.05f, (w + Random.insideUnitSphere * 0.8f + Vector3.up * 0.6f) * (2f + 5f * hard), Random.insideUnitSphere * 40f);
                        }
                    }
                    Shake(p, hard * (e.What == 3 ? 0.4f : 1f));
                    if (e.What != 3) { lively = Mathf.Min(1f, lively + hard * 0.45f); flinch[1 - who] = Mathf.Max(flinch[1 - who], hard * 1.1f); }
                    break;
                }
                case Happening.Bump:
                {
                    float hard = Mathf.Clamp01(Mathf.Sqrt(e.Power / 700f));
                    if (hard < 0.15f) break;
                    if (e.What < 2) fx.Sparks(p, w + Vector3.up * 0.3f, (int)(14 * hard), 2.4f * hard + 0.6f, pale, 0.003f);
                    else fx.Puff(p, Vector3.up * 0.3f, new Color(0.35f, 0.34f, 0.32f, 0.22f * hard), 0.2f, 0.8f, 2);
                    Shake(p, hard * 0.45f);
                    break;
                }
                case Happening.Toll:
                {
                    if (e.What != 1) break;
                    float hard = Mathf.Clamp01(0.35f + e.Power * 4f);
                    var own = SparksOf(box.Robots[who].Build.Metal);
                    fx.Sparks(p, w + Vector3.up * 0.5f, (int)(20 + 50 * hard), 5f + 5f * hard, own);
                    fx.Add(ScrapFx.Flash, p, Vector3.zero, pale, 0.16f + 0.20f * hard, 0.06f); // small and short: what comes off has to be seen
                    fx.Light(p + Vector3.up * 0.2f, new Color(1f, 0.8f, 0.55f), 0.4f + 0.5f * hard, 0.12f);
                    punch = Mathf.Max(punch, hard);
                    Shake(p, 0.5f + 0.5f * hard);
                    flinch[who] = 1f;
                    lively = Mathf.Min(1f, lively + 0.5f);
                    break;
                }
                case Happening.Cut:
                    if (e.What == 0)
                    {
                        if (Burns(made)) fx.Sparks(p, w, 13, 6f, SparksOf(made)); else fx.Puff(p, w * 1.5f, made == Sim.Metal.Carbon ? new Color(0.03f, 0.03f, 0.03f, 0.5f) : new Color(0.75f, 0.75f, 0.72f, 0.4f), 0.09f, 0.6f, 2);
                        fx.Light(p, new Color(1f, 0.7f, 0.4f), 0.22f, 0.10f);
                    }
                    else if (e.What == 1) { for (int i = 0; i < 3; i++) fx.Add(ScrapFx.Fire, p + Random.insideUnitSphere * 0.12f, Vector3.up * 1.2f + w, Color.white, Random.Range(0.10f, 0.2f), 0.4f, -1f, 1.4f); }
                    else { fx.Sparks(p, w, 6, 2.5f, SparksOf(made), 0.003f); Shake(p, 0.12f); }
                    break;
                case Happening.Hole: case Happening.Plate:
                {
                    var r = box.Robots[who];
                    var spec = r.Spec;
                    bool whole = e.Kind == Happening.Plate;
                    int face = whole ? e.What : Spec.FaceOf(e.What);
                    Rules.Grid(face, out int across, out int along);
                    float wide = spec.Across[face].magnitude * 0.5f / (whole ? 1f : across), high = spec.Along[face].magnitude * 0.5f / (whole ? 1f : along);
                    Vector3 n = robots[who].Root.rotation * spec.Normals[face], up = robots[who].Root.rotation * spec.Along[face].normalized;
                    float fast = 1.5f + Mathf.Min(5f, Mathf.Sqrt(e.Power) * 0.03f), thick = 0.002f + 0.0011f * r.Build.Plate(face);
                    Shed(whole ? Litter.Plate : Litter.Square, who, face, p + n * 0.05f, Quaternion.LookRotation(up, n), new Vector3(wide * 0.96f, thick, high * 0.96f), whole ? 5f : 0.8f, r.Vel * 0.6f + n * fast + Vector3.up * fast * 0.45f, Random.insideUnitSphere * (whole ? 9f : 22f));
                    fx.Sparks(p, n, 18, 4f, SparksOf(r.Build.Metal));
                    if (whole) { fx.Puff(p, n, new Color(0.2f, 0.2f, 0.2f, 0.35f), 0.25f, 1f, 4); lively = Mathf.Min(1f, lively + 0.3f); }
                    break;
                }
                case Happening.Wheel:
                {
                    var r = box.Robots[who];
                    var d = r.Spec.Drive;
                    float R = d.Radius;
                    Vector3 half = r.Build.Drive == Drive.Tracks ? new Vector3(0.06f, R, r.Spec.Half(2) * 0.8f) : r.Build.Drive == Drive.Legs ? new Vector3(0.10f, 0.08f, 0.03f) : r.Build.Drive == Drive.Hover ? new Vector3(0.10f, 0.05f, 0.18f) : new Vector3(0.036f, R, R);
                    if (r.Build.Drive != Drive.Tracks || r.Feet[e.What % 2] + r.Feet[e.What % 2 + 2] + r.Feet[e.What % 2 + 4] <= 0f)
                        Shed(Litter.Wheel, who, e.What, p + w * 0.06f, robots[who].Root.rotation, half, 2f, r.Vel + w * Random.Range(2f, 4.5f) + Vector3.up * 2f, robots[who].Root.right * Random.Range(-20f, 20f) + Random.insideUnitSphere * 8f);
                    fx.Sparks(p, w, 26, 5f, hot);
                    lively = Mathf.Min(1f, lively + 0.35f);
                    break;
                }
                case Happening.Disarmed:
                {
                    var r = box.Robots[who];
                    float R = Mathf.Min(r.Spec.Radius, 0.6f);
                    bool flat_ = r.Build.Weapon == Weapon.Bar || r.Build.Weapon == Weapon.Shell;
                    Shed(Litter.Weapon, who, 0, p + w * 0.1f, robots[who].Root.rotation, flat_ ? new Vector3(r.Build.Weapon == Weapon.Shell ? R : 0.06f, 0.05f, R) : new Vector3(Mathf.Max(0.04f, r.Spec.HalfWidth), R * 0.6f, R * 0.7f), 9f, r.Vel + (w + Random.insideUnitSphere * 0.6f) * 3.5f, robots[who].Root.rotation * r.Spec.Axis * Mathf.Min(30f, e.Power * 0.2f) + Random.insideUnitSphere * 5f);
                    fx.Sparks(p, Vector3.up, 60, 7f, hot);
                    fx.Light(p, new Color(1f, 0.7f, 0.4f), 1.2f, 0.25f);
                    Shake(p, 0.8f);
                    lively = 1f;
                    break;
                }
                case Happening.Part:
                    fx.Sparks(p, Vector3.up, 34, 4.5f, e.What == (int)Part.Battery ? new Color(0.7f, 0.85f, 1f) : hot);
                    fx.Puff(p, Vector3.up * 1.2f, new Color(0.08f, 0.08f, 0.09f, 0.55f), 0.24f, 1.6f, 6);
                    fx.Light(p + Vector3.up * 0.2f, new Color(0.7f, 0.8f, 1f), 0.9f, 0.2f);
                    break;
                case Happening.Flip:
                    fx.Puff(p + robots[who].Root.forward * 0.25f, Vector3.up * 1.4f + robots[who].Root.forward, new Color(0.85f, 0.88f, 0.92f, 0.45f), 0.2f, 0.8f, 7);
                    break;
                case Happening.Righted: robots[who].Kick(); fx.Puff(new Vector3(p.x, 0.05f, p.z), Vector3.up * 0.4f, new Color(0.6f, 0.62f, 0.65f, 0.35f), 0.22f, 0.8f, 5); break;
                case Happening.Bite: fx.Sparks(p, Vector3.up, 16, 3f, SparksOf(made)); Shake(p, 0.4f); lively = Mathf.Min(1f, lively + 0.4f); break;
                case Happening.Fire: fx.Light(p, new Color(1f, 0.45f, 0.12f), 1.4f, 0.4f); for (int i = 0; i < 16; i++) fx.Add(ScrapFx.Fire, p + Random.insideUnitSphere * 0.2f, Vector3.up * Random.Range(1f, 2.6f), Color.white, Random.Range(0.14f, 0.3f), 0.6f, -0.5f, 1.2f); lively = Mathf.Min(1f, lively + 0.4f); break;
                case Happening.Doused: fx.Puff(p, Vector3.up * 0.8f, new Color(0.9f, 0.92f, 0.95f, 0.6f), 0.3f, 1.8f, 14); break;
                case Happening.FloorSaw: fx.Sparks(p, w, 40, 7f, hot); fx.Light(p, new Color(1f, 0.7f, 0.4f), 0.8f, 0.2f); flinch[who] = Mathf.Max(flinch[who], 0.7f); Shake(p, 0.45f); break;
                case Happening.Pit: lively = 1f; break;
                case Happening.Apart: fx.Add(ScrapFx.Ring, new Vector3(p.x, 0.05f, p.z), Vector3.zero, white, 1.6f, 0.5f, 0f, 0f, Vector3.up); break;
                case Happening.Out:
                    if (e.What == (int)Ending.CountedOut || e.What == (int)Ending.Pit) { Shake(p, 0.5f); lively = 1f; break; }
                    fx.Add(ScrapFx.Flash, p, Vector3.zero, new Color(1f, 0.7f, 0.4f), 1.3f, 0.16f);
                    fx.Light(p + Vector3.up * 0.3f, new Color(1f, 0.6f, 0.3f), 4f, 0.5f);
                    fx.Sparks(p, Vector3.up, 160, 9f, hot, 0.005f);
                    for (int i = 0; i < 26; i++) fx.Add(ScrapFx.Fire, p + Random.insideUnitSphere * 0.25f, Random.onUnitSphere * 1.6f + Vector3.up * 1.6f, Color.white, Random.Range(0.18f, 0.42f), Random.Range(0.4f, 0.9f), -0.8f, 1.6f);
                    fx.Puff(p, Vector3.up * 1.3f, new Color(0.05f, 0.05f, 0.055f, 0.65f), 0.42f, 2.4f, 14);
                    for (int i = 0; i < 7; i++) Shed(Litter.Shard, who, 0, p + Vector3.up * 0.15f, Random.rotation, new Vector3(Random.Range(0.015f, 0.05f), 0.003f, Random.Range(0.02f, 0.07f)), 0.2f, Random.onUnitSphere * 4f + Vector3.up * 3f, Random.insideUnitSphere * 40f);
                    flinch[who] = 1f; lively = 1f;
                    Shake(p, 1f);
                    break;
            }
        }
    }

    /// <summary>
    /// On the camera. The drivers are lit as in the face-off (Resources/Den/DenStage.cginc), but only while this camera draws: the
    /// living room's own light has to be as it was afterwards.
    /// </summary>
    public sealed class ScrapEyes : MonoBehaviour
    {
        static readonly int stage = Shader.PropertyToID("_DenStage"), key = Shader.PropertyToID("_DenKey"), left = Shader.PropertyToID("_DenLeft"), right = Shader.PropertyToID("_DenRight"), fire = Shader.PropertyToID("_DenFire");
        static readonly Vector4[] none = new Vector4[2];

        static Vector4 Light(float r, float g, float b, float strength) => new Vector4(r * strength, g * strength, b * strength, 0f);

        void OnPreRender()
        {
            Shader.SetGlobalVector(stage, new Vector4(1f, 0f, 0f, 1f));
            Shader.SetGlobalVector(key, Light(1f, 0.95f, 0.88f, 0.85f));
            Shader.SetGlobalVector(left, Light(1f, 0.40f, 0.32f, 0.55f));
            Shader.SetGlobalVector(right, Light(0.32f, 0.58f, 1f, 0.60f));
            Shader.SetGlobalVectorArray(fire, none);
        }

        void OnPostRender() => Off();
        void OnDisable() => Off();
        static void Off() => Shader.SetGlobalVector(stage, Vector4.zero);
    }
}
