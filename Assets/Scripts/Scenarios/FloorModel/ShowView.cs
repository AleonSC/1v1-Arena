using System.Collections.Generic;
using Foresight;
using Showroom.Sim;
using UnityEngine;

namespace Showroom
{
    /// <summary>Everything there is to see of the store. The guard sees it through their own eyes, whoever is furniture sees themselves from behind.</summary>
    public sealed class ShowView : IPicture<Match>
    {
        /// <summary>What the guard holds is on this layer: the flashlight makes no shadow of it.</summary>
        public const int Held = 1;
        const float High = 4.3f, Way = 2.36f, Leaf = 0.94f; // the ceiling, and the doors

        public readonly Camera Camera;
        public readonly ShowFilm Film;
        /// <summary>Through the guard's eyes.</summary>
        public bool Guards { get; private set; }
        /// <summary>Where the two of them are shown.</summary>
        public Vector3 HiderAt { get; private set; }
        public Vector3 GuardAt { get; private set; }
        /// <summary>The way whoever plays here looks, in degrees.</summary>
        public float Yaw { get; private set; }
        /// <summary>How many of the lamps are on.</summary>
        public float Lamps { get; private set; } = 1f;

        readonly Transform world;
        readonly Material wood;
        readonly Texture2D grain; // kept here, or Unity takes it for unused and unloads it
        readonly ShowShade shade;
        readonly List<Mesh> made = new List<Mesh>(); // of this store
        readonly List<GameObject> things = new List<GameObject>();
        readonly Dictionary<Model, Mesh> meshes = new Dictionary<Model, Mesh>();
        Texture2D woods;

        Match game;
        Store store;
        readonly Transform[] leaves = new Transform[4], pillows = new Transform[Rules.Cushions];
        Transform[] tags = new Transform[0];
        ShowBody hider;
        ShowGuard guard;
        Transform arm, held;
        Slip hiderSlip, guardSlip;
        Vector2 wasHider, wasGuard;
        float wasYaw, wasLook, wasPitch, wasUp, clock, over, near = 3.3f, bob, sway;
        bool own, cut = true;
        Quaternion hand = Quaternion.identity;

        static readonly int torchAt = Shader.PropertyToID("_TorchAt"), torchWay = Shader.PropertyToID("_TorchWay"), torchRight = Shader.PropertyToID("_TorchRight"), torchUp = Shader.PropertyToID("_TorchUp"), torchMore = Shader.PropertyToID("_TorchMore"), room = Shader.PropertyToID("_Room"), see = Shader.PropertyToID("_See");

        public ShowView(Transform world)
        {
            this.world = world;
            Camera = Make.Cam(world, "Camera", Color.black);
            Camera.nearClipPlane = 0.06f; Camera.farClipPlane = 60f;
            Camera.allowHDR = Camera.allowMSAA = false; // the picture's alpha says which piece is where: it has to be there, and not be blended
            Camera.GetComponent<PostFx>().enabled = false; // the wood is polished already
            Film = Camera.gameObject.AddComponent<ShowFilm>();
            wood = ShowLook.Paint("ShowInlay");
            woods = ShowWoods.Table();
            wood.SetTexture("_Woods", woods);
            grain = Resources.Load<Texture2D>("FloorModel/Grain");
            if (grain == null) Debug.LogError("Missing picture: Resources/FloorModel/Grain");
            wood.SetTexture("_Grain", grain);
            shade = new ShowShade(world);
        }

        public void Destroy()
        {
            Clear();
            foreach (var m in meshes.Values) Object.Destroy(m);
            Object.Destroy(wood); Object.Destroy(woods);
            shade.Destroy();
        }

        void Clear()
        {
            foreach (var t in things) Object.Destroy(t);
            foreach (var m in made) Object.Destroy(m);
            things.Clear(); made.Clear();
        }

        // ---------------------------------------------------------------- the store

        /// <summary>A thing with a mesh, in the wood of this game.</summary>
        public Transform Put(string name, Mesh mesh, Transform on = null, int layer = 0)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(on ?? world, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = wood;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            if (on == null) things.Add(go);
            return go.transform;
        }

        /// <summary>A model by itself, just as it is.</summary>
        public Mesh Of(Model m)
        {
            if (!meshes.TryGetValue(m, out var mesh) || mesh == null) meshes[m] = mesh = new ShowForm().Add(m, Vector3.zero, 0f, 200 + (int)m).Mesh(m.ToString());
            return mesh;
        }

        Mesh Keep(Mesh m) { made.Add(m); return m; }
        static Vector3 On(Vector2 at, float up = 0f) => new Vector3(at.x, up, at.y);
        static float Turn(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
        static Model Looks(Kind k)
        {
            switch (k) { case Kind.Armchair: return Model.Armchair; case Kind.Diner: return Model.Diner; case Kind.Lamp: return Model.Lamp; case Kind.Plant: return Model.Plant; case Kind.Clock: return Model.Clock; case Kind.Sofa: return Model.Sofa; case Kind.Bed: return Model.Bed; case Kind.Wardrobe: return Model.Wardrobe; case Kind.Bookcase: return Model.Bookcase; case Kind.Coffee: return Model.Coffee; case Kind.Dining: return Model.Dining; default: return Model.Nightstand; }
        }

        void Build(Store s)
        {
            Clear();
            store = s;
            const float w = Rules.HalfWide, d = Rules.HalfDeep, gap = 1.02f;

            // The house: floor, ceiling, and walls with two ways out
            var shell = new ShowForm();
            shell.Box(new Vector3(0f, -0.05f, 0f), new Vector3(w + 0.2f, 0.05f, d + 0.2f), ShowWoods.Floor, 0, 0);
            shell.Box(new Vector3(0f, High + 0.05f, 0f), new Vector3(w + 0.2f, 0.05f, d + 0.2f), ShowWoods.Wall, 0, 1);
            for (int k = -1; k < 2; k += 2)
            {
                shell.Box(new Vector3(k * (w + 0.1f), High / 2f, 0f), new Vector3(0.1f, High / 2f, d + 0.2f), ShowWoods.Wall, 0, 2 + k);
                shell.Box(new Vector3(k * (w - 0.02f), 0.08f, 0f), new Vector3(0.02f, 0.08f, d), ShowWoods.Skirting, 1, 5 + k);
            }
            var fixtures = new ShowForm();
            for (int i = 0; i < 2; i++)
            {
                var door = s.Doors[i];
                float z = door.At.y, x = door.At.x, o = -door.In.y;
                float left = (x - gap + w) / 2f, right = (w - x - gap) / 2f;
                shell.Box(new Vector3(-w + left, High / 2f, z + o * 0.1f), new Vector3(left, High / 2f, 0.1f), ShowWoods.Wall, 0, 8 + i);
                shell.Box(new Vector3(w - right, High / 2f, z + o * 0.1f), new Vector3(right, High / 2f, 0.1f), ShowWoods.Wall, 0, 8 + i);
                shell.Box(new Vector3(x, (High + Way) / 2f, z + o * 0.1f), new Vector3(gap, (High - Way) / 2f, 0.1f), ShowWoods.Wall, 0, 8 + i);
                shell.Box(new Vector3(-w + left, 0.08f, z - o * 0.02f), new Vector3(left, 0.08f, 0.02f), ShowWoods.Skirting, 1, 10 + i);
                shell.Box(new Vector3(w - right, 0.08f, z - o * 0.02f), new Vector3(right, 0.08f, 0.02f), ShowWoods.Skirting, 2, 10 + i);
                shell.Box(new Vector3(x, 1.4f, z + o * 1.5f), new Vector3(1.8f, 1.45f, 1.28f), ShowWoods.Night, 3, 12 + i, true); // the street lamp outside
                float yaw = Turn(door.In);
                fixtures.Add(Model.Frame, On(door.At), yaw, 20 + i).Add(Model.Sign, On(door.At + door.In * 0.12f, 2.72f), yaw, 22 + i);
                for (int k = 0; k < 4; k++) fixtures.Add(Model.Arrow, new Vector3(x, 0.002f, z - o * (1.6f + k * 2.5f)), Turn(-door.In), 24 + i * 4 + k);
                for (int k = 0; k < 2; k++) { leaves[i * 2 + k] = Put("Door", Of(k == 0 ? Model.DoorA : Model.DoorB)); }
            }
            foreach (var c in Store.Chargers) fixtures.Add(Model.Charger, On(c), Turn(-c), 40 + (c.x > 0f ? 1 : 0));

            // Where they stood until just now
            var size = Store.Size(s.Is);
            for (int i = 0; i < 4; i++)
            {
                bool one = s.Is > Kind.Diner; // a foot, not four legs
                var turn = Quaternion.Euler(0f, s.StartYaw, 0f);
                var off = one ? Vector3.zero : turn * new Vector3((i & 1) * 2 - 1, 0f, (i >> 1) * 2 - 1) * 0.72f;
                off = new Vector3(off.x * size.x, 0f, off.z * size.z);
                fixtures.Ring(On(s.Start, 0.03f) + off, one ? size.x * 0.75f : 0f, one ? size.x * 0.95f : 0.045f, ShowWoods.Dent, i, 45, 24);
                if (one) break;
            }
            Put("House", Keep(shell.Mesh("House")));
            Put("Fixtures", Keep(fixtures.Mesh("Fixtures")));

            // The nine rooms, a mesh each
            var rooms = new ShowForm[9];
            for (int i = 0; i < 9; i++) rooms[i] = new ShowForm();
            ShowForm Room(Vector2 at) => rooms[Mathf.Clamp(Mathf.RoundToInt(at.x / 7.6f) + 1, 0, 2) + 3 * Mathf.Clamp(Mathf.RoundToInt(at.y / 6.4f) + 1, 0, 2)];
            for (int i = 0; i < s.Pieces.Count; i++)
            {
                var p = s.Pieces[i];
                var model = Looks(p.Kind);
                var form = Room(p.At).Add(model, On(p.At, 0.02f), p.Yaw, 60 + i);
                if (p.Kind < Kind.Lamp) form.Add(model + 1, On(p.At, 0.02f), p.Yaw, 60 + i);
            }
            for (int i = 0; i < s.Rugs.Count; i++)
            {
                var r = s.Rugs[i];
                var form = Room(r.At);
                if (r.Kind == 0) form.Ring(On(r.At, 0.018f), 0f, r.Half.x * 0.42f, ShowWoods.RugC, 1, 150 + i).Ring(On(r.At, 0.018f), r.Half.x * 0.42f, r.Half.x * 0.76f, ShowWoods.Rug, 2, 150 + i).Ring(On(r.At, 0.018f), r.Half.x * 0.76f, r.Half.x * 0.85f, ShowWoods.RugC, 3, 150 + i).Ring(On(r.At, 0.018f), r.Half.x * 0.85f, r.Half.x, ShowWoods.Rug, 4, 150 + i);
                else if (r.Kind == 1)
                {
                    form.Box(On(r.At, 0.009f), new Vector3(r.Half.x, 0.009f, r.Half.y), ShowWoods.RugB, 1, 150 + i);
                    form.Box(On(r.At, 0.0095f), new Vector3(r.Half.x - 0.22f, 0.0095f, r.Half.y - 0.22f), ShowWoods.RugC, 2, 150 + i).Box(On(r.At, 0.010f), new Vector3(r.Half.x - 0.29f, 0.010f, r.Half.y - 0.29f), ShowWoods.RugB, 3, 150 + i);
                }
                else
                {
                    const int planks = 8;
                    for (int k = 0; k < planks; k++) form.Box(On(r.At + new Vector2(0f, ((k + 0.5f) / planks * 2f - 1f) * r.Half.y), 0.01f), new Vector3(r.Half.x, 0.01f, r.Half.y / planks), ShowWoods.Plinth, k, 150 + i);
                }
            }
            for (int i = 0; i < s.Partitions.Count; i++)
            {
                var p = s.Partitions[i];
                var form = Room(p.At + p.Face);
                form.Box(On(p.At, Store.WallHigh / 2f), new Vector3(p.Half.x, Store.WallHigh / 2f, p.Half.y), ShowWoods.Paper, 0, 170 + i);
                form.Box(On(p.At, 0.07f), new Vector3(p.Half.x + 0.01f, 0.07f, p.Half.y + 0.02f), ShowWoods.Skirting, 1, 170 + i).Box(On(p.At, Store.WallHigh + 0.03f), new Vector3(p.Half.x + 0.03f, 0.035f, p.Half.y + 0.03f), ShowWoods.Skirting, 2, 170 + i);
                float yaw = Turn(p.Face);
                form.Add(Model.PictureA, On(p.At + p.Face * 0.1f + new Vector2(-0.6f, 0f), 1.72f), yaw, 180 + i).Add(Model.PictureB, On(p.At + p.Face * 0.1f + new Vector2(0.5f, 0f), 1.72f), yaw, 190 + i);
            }
            for (int i = 0; i < 9; i++)
            {
                var mid = new Vector2((i % 3 - 1) * 7.6f, (i / 3 - 1) * 6.4f);
                rooms[i].Add(i % 2 == 0 ? Model.PendantA : Model.PendantB, On(mid + new Vector2(-1.3f, 0.3f), 2.62f + 0.12f * (i % 3)), 0f, 210 + i).Add(i % 2 == 0 ? Model.PendantB : Model.PendantA, On(mid + new Vector2(1.2f, -0.4f), 2.75f), 0f, 220 + i);
                Put("Room", Keep(rooms[i].Mesh("Room")));
            }

            for (int i = 0; i < pillows.Length; i++) pillows[i] = Put("Cushion", Of(Model.Pillow));
            tags = new Transform[Rules.Mistakes];
            for (int i = 0; i < tags.Length; i++) tags[i] = Put("Ticket", Of(Model.Tag));
        }

        // ---------------------------------------------------------------- flow

        /// <summary>Another night. mine: whoever plays here, or -1.</summary>
        public void Reset(Match g, int mine)
        {
            Guards = mine >= 0 && mine == g.Guards;
            game = g;
            Build(g.Store);
            own = !Guards;
            hider = new ShowBody(this, g.Store.Is, own, m => Keep(m));
            guard = new ShowGuard(this);
            arm = Put("Sleeve", Of(Model.GuardForearm), null, Held); held = Put("Torch", Of(Model.GuardTorch), null, Held);
            hiderSlip = guardSlip = default;
            Lamps = 1f; over = 0f; cut = true; bob = sway = 0f;
            Before(g);
        }

        /// <summary>The next step is about to be taken: this is where they come from.</summary>
        public void Before(Match g) { wasHider = g.At; wasGuard = g.Guard; wasYaw = g.Yaw; wasLook = g.Look; wasPitch = g.Pitch; wasUp = g.Up; }

        void IPicture<Match>.Mark(Match a, Match b, float t) { hiderSlip.Mark(On(Vector2.Lerp(a.At, b.At, t))); guardSlip.Mark(On(Vector2.Lerp(a.Guard, b.Guard, t))); }
        void IPicture<Match>.Settle(Match a, Match b, float t) { hiderSlip.Settle(On(Vector2.Lerp(a.At, b.At, t)), 3f); guardSlip.Settle(On(Vector2.Lerp(a.Guard, b.Guard, t)), 3f); }
        void IPicture<Match>.Fade(float left) { hiderSlip.Fade(left); guardSlip.Fade(left); }

        /// <param name="hands">Whoever plays here, or null: they see themselves turn at once.</param>
        /// <param name="blend">How far it is from the step before to the latest, 0 to 1.</param>
        public void Draw(Match g, Hands hands, float blend, float dt)
        {
            if (g != game && g.Store != store) return;
            clock += dt;
            over = g.Over ? over + dt : 0f;
            bool bright = g.Lights || over > 0.5f && (g.End == End.Morning || g.End == End.Fired);
            Lamps = Mathf.MoveTowards(Lamps, bright ? 1f : 0f, dt * 1.1f);

            HiderAt = On(Vector2.Lerp(wasHider, g.At, blend)) + hiderSlip.By;
            GuardAt = On(Vector2.Lerp(wasGuard, g.Guard, blend)) + guardSlip.By;
            float look = Mathf.LerpAngle(wasLook, g.Look, blend), pitch = Mathf.Lerp(wasPitch, g.Pitch, blend);
            if (Guards && hands != null && !g.Over) { look = hands.Yaw; pitch = hands.Pitch; }

            bool behind = !Guards || g.Over; // the guard is only seen from outside
            hider.Draw(g, HiderAt, Mathf.LerpAngle(wasYaw, g.Yaw, blend), Mathf.Lerp(wasUp, g.Up, blend), over, dt);
            guard.Draw(g, GuardAt, look, pitch, behind, over, dt);
            Doors(g, dt);
            Small(g, blend);
            Look(g, hands, look, pitch, dt);
            Light(g, look, pitch);
        }

        void Doors(Match g, float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                var door = store.Doors[i];
                float open = Mathf.Clamp01(g.Open[i] / Rules.Push), yaw = Turn(door.In), wide = g.Over && g.End == End.Out && g.AtDoor() == i ? 100f : 62f * open + (g.Pushes && g.AtDoor() == i ? Mathf.Sin(clock * 21f) * 0.7f : 0f);
                for (int k = 0; k < 2; k++)
                {
                    // Hinges at the sides, and outwards they go
                    float side = k == 0 ? 1f : -1f;
                    var t = leaves[i * 2 + k];
                    var turn = Quaternion.Euler(0f, yaw, 0f);
                    t.localPosition = On(door.At) + turn * new Vector3(side * Leaf, 0f, -0.06f);
                    var to = turn * Quaternion.Euler(0f, -side * wide, 0f);
                    t.localRotation = cut ? to : Quaternion.Slerp(t.localRotation, to, 1f - Mathf.Exp(-12f * dt));
                }
            }
        }

        void Small(Match g, float blend)
        {
            int thrown = Rules.Cushions - g.Cushions;
            for (int i = 0; i < pillows.Length; i++)
            {
                bool flies = g.Flies > 0f && i == thrown - 1;
                pillows[i].gameObject.SetActive(i < thrown);
                if (flies)
                {
                    float t = 1f - Mathf.Clamp01((g.Flies - blend * Rules.Frame) / Rules.Flight);
                    pillows[i].localPosition = Vector3.Lerp(On(g.From, 1.1f), On(g.To, 0.14f), t) + Vector3.up * (4.4f * t * (1f - t));
                    pillows[i].localRotation = Quaternion.Euler(clock * 500f, clock * 210f, 0f);
                }
                else { pillows[i].localPosition = On(g.Lie[i], 0.13f); pillows[i].localRotation = Quaternion.Euler(84f, i * 77f, 0f); }
            }
            int n = 0;
            for (int i = 0; i < g.Checked.Length && n < tags.Length; i++)
            {
                if (!g.Checked[i]) continue;
                var p = store.Pieces[i];
                tags[n].gameObject.SetActive(true);
                tags[n].localPosition = On(p.At, p.Box.High + 0.42f + 0.02f * Mathf.Sin(clock * 2f));
                tags[n].localRotation = Quaternion.Euler(0f, Camera.transform.localRotation.eulerAngles.y + 180f, 8f);
                tags[n++].localScale = Vector3.one * 2.2f;
            }
            for (; n < tags.Length; n++) tags[n].gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- the camera

        void Look(Match g, Hands hands, float look, float pitch, float dt)
        {
            var t = Camera.transform;
            bool mine = Guards && !g.Over;
            arm.gameObject.SetActive(mine); held.gameObject.SetActive(mine);
            if (mine)
            {
                Yaw = look;
                bob += g.Pace * dt * 4.4f; sway = Mathf.Lerp(sway, Mathf.Clamp01(g.Pace / 2.4f), 1f - Mathf.Exp(-8f * dt));
                var turn = Quaternion.Euler(-pitch, look, 0f);
                var at = GuardAt + new Vector3(0f, Rules.Eye + Mathf.Abs(Mathf.Sin(bob)) * 0.035f * sway - 0.02f * sway, 0f);
                t.localPosition = at; t.localRotation = turn;
                Camera.fieldOfView = 68f;
                // The hand comes along a little later
                hand = cut ? turn : Quaternion.Slerp(hand, turn, 1f - Mathf.Exp(-20f * dt));
                float drop = Mathf.Clamp01(g.Out / 0.5f) * 0.22f + (g.Lights ? 0.05f : 0f) + (g.Plugged ? 0.1f : 0f);
                var grip = at + hand * new Vector3(0.235f + Mathf.Sin(bob) * 0.012f * sway, -0.235f - Mathf.Abs(Mathf.Cos(bob)) * 0.014f * sway - drop, 0.50f);
                var elbow = at + hand * new Vector3(0.36f, -0.50f - drop, 0.26f);
                held.localPosition = grip + hand * new Vector3(0f, 0.012f, 0.02f); held.localRotation = hand * Quaternion.Euler(-4f, -7f, 0f);
                arm.localRotation = Hang(grip - elbow, hand * Vector3.right);
                arm.localPosition = grip - (grip - elbow).normalized * 0.335f;
                cut = false;
                Shader.SetGlobalVector(see, Vector4.zero);
                return;
            }

            float yaw = hands != null ? hands.Yaw : Mathf.LerpAngle(wasYaw, g.Yaw, 1f), up = hands != null ? hands.Pitch : -12f, far = 3.1f;
            var on = HiderAt;
            if (g.Over)
            {
                yaw = Yaw + 7f * dt; up = -13f; far = g.End == End.Out ? 5f : 4.2f;
                if (g.End == End.Out) on = On(store.Doors[Mathf.Max(0, g.AtDoor())].At + store.Doors[Mathf.Max(0, g.AtDoor())].In * 0.6f);
                if (!ends)
                {
                    // From where there is the most room, and the guard isn't in the way
                    ends = true; cut = true;
                    float best = -99f, from = g.End == End.Out ? Turn(-store.Doors[Mathf.Max(0, g.AtDoor())].In) : Yaw;
                    for (int i = 0; i < 24; i++)
                    {
                        float a = from + i * 15f;
                        var way = Quaternion.Euler(13f, a, 0f) * Vector3.back;
                        var side = new Vector2(way.x, way.z).normalized;
                        var other = new Vector2(GuardAt.x - on.x, GuardAt.z - on.z);
                        float near = Vector2.Dot(other, side), beside = Mathf.Abs(other.x * side.y - other.y * side.x);
                        float room = Free(on + Vector3.up * 1.1f, way, far);
                        var to = new Vector2(on.x, on.z) + side * room;
                        float good = room + Mathf.Min(3f, Mathf.Min(Rules.HalfWide - Mathf.Abs(to.x), Rules.HalfDeep - Mathf.Abs(to.y))) * 0.8f - 0.012f * Mathf.Abs(Mathf.DeltaAngle(from, a)) - (near > 0f && near < far + 1f && beside < 1.1f ? 2.5f : 0f);
                        if (good > best) { best = good; yaw = a; }
                    }
                }
            }
            else
            {
                ends = false;
                if (hands == null) yaw = cut ? yaw : Mathf.LerpAngle(Yaw, yaw, 1f - Mathf.Exp(-3f * dt));
            }
            Yaw = yaw;
            float tall = Store.Size(store.Is).y;
            var pivot = on + new Vector3(0f, Mathf.Lerp(1.25f, tall, 0.4f) + 0.15f * g.Up, 0f);
            var q = Quaternion.Euler(-up, yaw, 0f);
            pivot += q * new Vector3(0.28f, 0f, 0f);
            var back = q * Vector3.back;
            float free = Free(pivot, back, far);
            near = cut || free < near ? free : Mathf.Lerp(near, free, 1f - Mathf.Exp(-4f * dt));
            cut = false;
            t.localPosition = pivot + back * near;
            t.localRotation = q;
            Camera.fieldOfView = 58f;
            Shader.SetGlobalVector(see, new Vector4(on.x, 0.62f * tall + 0.3f * g.Up, on.z, Mathf.Max(0.62f, tall * 0.5f)));
        }
        bool ends;

        /// <summary>How far back the camera can go: not through walls, nor through what is as high as it is.</summary>
        float Free(Vector3 pivot, Vector3 back, float far)
        {
            float free = far;
            store.First(pivot, pivot + back * (far + 0.3f), out float part);
            if (part <= 1f) free = Mathf.Min(free, part * (far + 0.3f) - 0.3f);
            float Side(float p, float d, float most) => Mathf.Abs(d) < 1e-4f ? 99f : ((d > 0f ? most : -most) - p) / d;
            free = Mathf.Min(free, Mathf.Min(Side(pivot.x, back.x, Rules.HalfWide - 0.2f), Side(pivot.z, back.z, Rules.HalfDeep - 0.2f)));
            if (back.y < 0f) free = Mathf.Min(free, (pivot.y - 0.25f) / -back.y);
            return Mathf.Max(0.9f, free);
        }

        /// <summary>A limb hangs down from its joint: turned so that it points this way instead.</summary>
        public static Quaternion Hang(Vector3 way, Vector3 right) { var up = -way.normalized; return Quaternion.LookRotation(Vector3.Cross(right, up).normalized, up); }

        // ---------------------------------------------------------------- the light

        void Light(Match g, float look, float pitch)
        {
            var turn = Quaternion.Euler(-pitch, look, 0f);
            var at = Match.TorchAt(new Vector2(GuardAt.x, GuardAt.z), look);
            bool on = g.Shines && Lamps < 0.6f && !(g.Battery < 0.1f && Mathf.Repeat(clock * 3.1f, 1f) < 0.12f);
            Vector3 way = turn * Vector3.forward, right = turn * Vector3.right, up = turn * Vector3.up;
            Shader.SetGlobalVector(torchAt, new Vector4(at.x, at.y, at.z, on ? 1f : 0f));
            Shader.SetGlobalVector(torchWay, new Vector4(way.x, way.y, way.z, Mathf.Cos(Rules.Beam * Mathf.Deg2Rad)));
            Shader.SetGlobalVector(torchRight, new Vector4(right.x, right.y, right.z, 1f / Mathf.Tan(ShowShade.Angle * 0.5f * Mathf.Deg2Rad)));
            Shader.SetGlobalVector(torchUp, new Vector4(up.x, up.y, up.z, Rules.Reach));
            bool eyes = Guards && !g.Over;
            Shader.SetGlobalVector(torchMore, new Vector4(1f / ShowShade.Size, eyes ? 0f : 1f, eyes ? 1f : 0f, clock % 1000f));
            Shader.SetGlobalVector(room, new Vector4(Lamps, 0f, 0f, 0f));
            if (on) shade.Draw(at, turn);
            Film.Glow = Mathf.Lerp(Film.Glow, !Guards && !g.Over && g.Lit ? 1f : 0f, 0.15f);
        }
    }
}
