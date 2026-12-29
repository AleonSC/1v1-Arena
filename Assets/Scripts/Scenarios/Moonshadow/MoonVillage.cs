using System.Collections.Generic;
using Moon.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Moon
{
    /// <summary>The village on screen: houses and gardens, doors and what's left of them, lanterns, what lies and flies about, smoke, and the night over it.</summary>
    public sealed class MoonVillage
    {
        static readonly int glow = Shader.PropertyToID("_Glow"), color = Shader.PropertyToID("_Color"), rips = Shader.PropertyToID("_Rips"), fold = Shader.PropertyToID("_Fold");

        readonly Village place;
        readonly Transform root;
        readonly World world;

        // ---- doors
        sealed class Leaf { public MoonModel Whole, Torn; public readonly Vector4[] Rips = new Vector4[6]; public int Count; public float Open = -1f; }
        readonly Leaf[] leaves;
        // ---- lanterns
        readonly MoonModel[] lamps;
        readonly MeshRenderer[] halos;
        readonly float[] swing;
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        // ---- things
        sealed class Item
        {
            public int Id = -1;
            public ThingKind Kind;
            public MoonModel Model;
            public MoonNinja Double;
            public float Fell;
            /// <summary>So that it isn't lost in the dark: a light round it, and a streak behind it while it flies.</summary>
            public MeshRenderer Halo, Streak;
            public Vector3 Was, Way;
            public float Flown;
        }
        readonly Item[] items = new Item[MoonState.MostThings];
        readonly Dictionary<ThingKind, Stack<MoonModel>> spare = new Dictionary<ThingKind, Stack<MoonModel>>();
        readonly Stack<MoonNinja>[] doubles = { new Stack<MoonNinja>(), new Stack<MoonNinja>() };
        readonly Figure still = new Figure();
        // ---- bits of doors and logs that fly about
        struct Bit { public MoonModel Model; public Vector3 Vel, Spin; public float Left, Drag; }
        readonly List<Bit> bits = new List<Bit>();
        readonly Stack<MoonModel> scraps = new Stack<MoonModel>(), logs = new Stack<MoonModel>();
        readonly Clouds[] clouds = new Clouds[2];

        public MoonVillage(Transform root, World world, MoonPlace looks)
        {
            this.root = root;
            this.world = world;
            place = world.Place;
            foreach (string part in looks.Models) MoonLook.Put(part, root, default, 0f, false);
            if (looks.Half != null) for (int i = 0; i < 2; i++) MoonLook.Put(looks.Half, root, default, i * 180f, false);

            leaves = new Leaf[place.Panels.Count];
            for (int i = 0; i < leaves.Length; i++)
            {
                var p = place.Panels[i];
                leaves[i] = new Leaf { Whole = MoonLook.Put(p.Wood ? "DoorWood" : "Shoji", root, p.At(0f), p.AlongX ? 0f : 90f) };
            }

            lamps = new MoonModel[place.Lamps.Count];
            halos = new MeshRenderer[lamps.Length];
            swing = new float[lamps.Length];
            var ring = MoonLook.New("Halo", "MoonGlow");
            ring.enableInstancing = true;
            for (int i = 0; i < lamps.Length; i++)
            {
                var l = place.Lamps[i];
                lamps[i] = MoonLook.Put("Lamp" + l.Kind, root, l.At - (l.Kind == LampKind.Floor ? Vector3.up * 0.42f : Vector3.zero));
                halos[i] = MoonLook.Surface("Halo", root, MoonLook.Sheet, ring);
                halos[i].transform.localPosition = l.At;
                halos[i].transform.localScale = Vector3.one * (l.Kind == LampKind.Hanging ? 1.9f : l.Kind == LampKind.Stone ? 1.2f : l.Kind == LampKind.Afloat ? 1f : 1.5f);
                halos[i].localBounds = new Bounds(Vector3.zero, Vector3.one * 1.5f);
            }

            for (int i = 0; i < looks.Water.Length; i++)
            {
                var sheet = new Mesh { name = "Water", vertices = looks.Water[i].At, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
                sheet.RecalculateBounds();
                var water = MoonLook.New("Water " + place.Name + i, "MoonWater");
                water.SetVector("_Flow", looks.Water[i].Flow);
                water.SetFloat("_Falls", looks.Falls);
                MoonLook.Surface("Water", root, sheet, water).receiveShadows = true;
            }

            MoonLook.Surface(looks.Snows ? "Snow" : "Petals", root, Petals(looks.Snows ? 1100 : 420), MoonLook.New("Petals", "MoonPetals"));
            var ball = Make.Shape(PrimitiveType.Sphere);
            var sky = MoonLook.Surface("Sky", root, ball.GetComponent<MeshFilter>().sharedMesh, MoonLook.New("Sky", "MoonSky"));
            Object.Destroy(ball);
            sky.transform.localScale = Vector3.one * 2000f;

            var moon = Make.Sun(root, new Color(0.56f, 0.71f, 1f), 0.45f, Vector3.zero);
            moon.transform.rotation = Quaternion.LookRotation(-World.Moon);
            moon.shadowStrength = 1f;
            moon.shadowBias = 0.03f;
            moon.shadowNormalBias = 0.35f;

            var streak = MoonLook.New("Streak", "MoonGlow");
            streak.SetFloat("_Shape", 5f);
            streak.enableInstancing = true;
            for (int i = 0; i < items.Length; i++)
            {
                items[i] = new Item { Halo = MoonLook.Surface("Thing halo", root, MoonLook.Sheet, ring), Streak = MoonLook.Surface("Thing streak", root, MoonLook.Sheet, streak) };
                items[i].Halo.localBounds = items[i].Streak.localBounds = new Bounds(Vector3.zero, Vector3.one * 1.5f);
                items[i].Halo.enabled = items[i].Streak.enabled = false;
            }
            // A cloud looks different from inside one's own.
            for (int p = 0; p < 2; p++) clouds[p] = new Clouds(root, p);
        }

        static Mesh Petals(int many)
        {
            var at = new Vector3[many * 4];
            var uv = new Vector2[many * 4];
            var sides = new int[many * 6];
            for (int i = 0; i < many; i++)
                for (int k = 0; k < 4; k++)
                {
                    float x = k == 0 || k == 3 ? 0f : 1f, y = k < 2 ? 0f : 1f;
                    at[i * 4 + k] = new Vector3(x * 2f - 1f, y * 2f - 1f, i + 1f);
                    uv[i * 4 + k] = new Vector2(x, y);
                    if (k == 0) { int n = 0; foreach (int c in new[] { 0, 2, 1, 0, 3, 2 }) sides[i * 6 + n++] = i * 4 + c; }
                }
            return new Mesh { name = "Petals", vertices = at, uv = uv, triangles = sides, bounds = MoonLook.Everywhere };
        }

        // ---------------------------------------------------------------- every frame

        public void Update(MoonState s, MoonLight light, float dt)
        {
            for (int i = 0; i < leaves.Length; i++) Door(i, s);
            for (int i = 0; i < lamps.Length; i++)
            {
                float on = light.Burns[i];
                lamps[i].Set(b => b.SetFloat(glow, on), "Lamp");
                halos[i].enabled = on > 0.01f;
                block.Clear();
                block.SetVector(color, new Vector4(1f, 0.52f, 0.2f, 0.2f * on));
                halos[i].SetPropertyBlock(block);
                if (place.Lamps[i].Kind == LampKind.Afloat) lamps[i].Root.localPosition = place.Lamps[i].At + Vector3.up * (0.018f * Mathf.Sin(s.Time * 1.4f + i * 2.1f));
                if (place.Lamps[i].Kind != LampKind.Hanging) continue;
                // Those that hang move a little, and more when somebody has just seen to them.
                swing[i] = Mathf.MoveTowards(swing[i], 0f, dt * 0.5f);
                float t = s.Time * 2.4f + i * 1.7f, much = (place.Lamps[i].Room < 0 ? 2.4f : 0.7f) + 14f * swing[i];
                lamps[i].Root.localRotation = Quaternion.Euler(much * Mathf.Sin(t), 0f, much * 0.7f * Mathf.Cos(t * 0.83f));
            }
            Things(s, light, dt);
            Fly(dt);
            for (int p = 0; p < 2; p++) clouds[p].Update(s);
        }

        void Door(int i, MoonState s)
        {
            var leaf = leaves[i];
            var p = place.Panels[i];
            bool burst = s.Burst[i];
            if (burst && leaf.Torn == null)
            {
                leaf.Torn = MoonLook.Put("ShojiBroken", root, p.Foot, p.AlongX ? 0f : 90f);
                leaf.Torn.Set(b => b.SetFloat(fold, 0.05f), "Paper");
                leaf.Torn.Shown = false;
            }
            leaf.Whole.Shown = !burst;
            if (leaf.Torn != null && leaf.Torn.Shown != burst) { leaf.Torn.Shown = burst; leaf.Torn.Root.localPosition = p.At(s.Open[i]) + p.Out * Side(p); }
            if (burst || s.Open[i] == leaf.Open) return;
            leaf.Open = s.Open[i];
            // It runs in a groove of its own, past the one next to it.
            leaf.Whole.Root.localPosition = p.At(leaf.Open) + p.Out * Side(p);
        }

        static float Side(Panel p) => p.Slides == 0 ? 0f : -0.02f;

        /// <summary>A cut in the paper, or a hole.</summary>
        public void Rip(int i, Vector3 at, float size)
        {
            var leaf = leaves[i];
            var p = place.Panels[i];
            Vector3 from = at - leaf.Whole.Root.localPosition;
            float across = p.AlongX ? from.x : -from.z;
            bool hole = size < 0.2f;
            // The one that has been there longest closes: there is room for six.
            leaf.Rips[leaf.Count++ % 6] = new Vector4(across, from.y, Mathf.Max(size, 0.03f), hole ? 1000f : Random.Range(-50f, 50f));
            leaf.Whole.Set(b => b.SetVectorArray(rips, leaf.Rips), "Paper");
        }

        /// <summary>A new round: everything is whole again.</summary>
        public void Mend()
        {
            foreach (var leaf in leaves)
            {
                if (leaf.Count == 0) continue;
                leaf.Count = 0;
                System.Array.Clear(leaf.Rips, 0, 6);
                leaf.Whole.Set(b => b.SetVectorArray(rips, leaf.Rips), "Paper");
            }
        }

        public void Touch(int lamp) => swing[lamp] = 1f;

        // ---------------------------------------------------------------- what is about

        /// <summary>How much larger than life each of them is: the picture is only 216 lines high.</summary>
        static float Big(ThingKind k) => k == ThingKind.Kunai ? 1.7f : k == ThingKind.Dart ? 2.4f : k == ThingKind.Cracker ? 1.8f : 1.5f;

        static string Name(ThingKind k) => k == ThingKind.Kunai ? "Kunai" : k == ThingKind.Dart ? "Dart" : k == ThingKind.Cracker ? "Cracker" : "Spike";

        MoonModel Get(ThingKind kind)
        {
            if (spare.TryGetValue(kind, out var left) && left.Count > 0) { var m = left.Pop(); m.Shown = true; return m; }
            if (kind != ThingKind.Spikes) { var one = MoonLook.Put(Name(kind), root); one.Root.localScale = Vector3.one * Big(kind); return one; }
            // A handful of them, near each other while they fly
            var holder = new GameObject("Spikes").transform;
            holder.SetParent(root, false);
            var all = new MoonModel(holder);
            for (int i = 0; i < 11; i++) MoonLook.Put("Spike", holder).Root.localScale = Vector3.one * Big(kind);
            return all;
        }

        void Things(MoonState s, MoonLight light, float dt)
        {
            int body = 2;
            for (int i = 0; i < items.Length; i++)
            {
                var t = s.Things[i];
                var item = items[i];
                if (item.Id >= 0 && (!t.On || t.Id != item.Id)) Put(item);
                if (!t.On || t.Kind == ThingKind.Smoke) continue;
                if (item.Id < 0)
                {
                    item.Id = t.Id;
                    item.Kind = t.Kind;
                    item.Fell = t.Settled ? 1f : 0f;
                    item.Was = t.Pos;
                    item.Way = t.Way;
                    item.Flown = 0f;
                    if (t.Kind == ThingKind.Double) { item.Double = doubles[t.Owner].Count > 0 ? doubles[t.Owner].Pop() : new MoonNinja(root, t.Owner); item.Double.Shown = true; item.Double.Tint(Make.PlayerColors[t.Owner]); }
                    else item.Model = Get(t.Kind);
                }
                switch (t.Kind)
                {
                    case ThingKind.Double:
                        still.Kit = new Kit { Weapon = (Weapon)Mathf.Clamp(t.Extra, 0, 2) };
                        still.Pos = t.Pos; still.Face = still.Yaw = t.Yaw;
                        item.Double.Update(still, world, dt);
                        if (body < MoonLight.Bodies) item.Double.Shade(light, body++, still);
                        break;
                    case ThingKind.Spikes: Spikes(item, t, dt); break;
                    case ThingKind.Cracker:
                        item.Model.Root.localPosition = t.Pos;
                        item.Model.Root.localRotation = t.Settled ? Quaternion.Euler(84f, t.Id * 77f, 0f) : Quaternion.Euler(t.Age * 700f, t.Id * 77f, 0f);
                        break;
                    default:
                        // A kunai stuck in something shows most of itself.
                        item.Model.Root.localPosition = t.Pos - (t.Settled ? t.Way * (0.1f * Big(t.Kind)) : Vector3.zero);
                        item.Model.Root.localRotation = Quaternion.LookRotation(t.Way) * Quaternion.Euler(0f, 0f, t.Settled ? t.Id * 60f : t.Age * 900f);
                        break;
                }
                if (item.Model != null) Glow(item, t);
            }
            for (; body < MoonLight.Bodies; body++) light.Body(body, Vector3.zero, 0f, null, null);
        }

        /// <summary>
        /// The light on something thrown, in the colour of whoever threw it: bright with a streak behind it while it's in the
        /// air, and slowly up and down where it lies or sticks.
        /// </summary>
        void Glow(Item item, in Lying t)
        {
            Vector3 step = t.Pos - item.Was;
            float far = step.magnitude;
            if (far > 0.001f)
            {
                // Sent back by a parry: the streak starts over.
                if (Vector3.Dot(step, item.Way) < 0f) item.Flown = 0f;
                item.Way = step / far;
                item.Flown += far;
                item.Was = t.Pos;
            }
            bool quick = t.Kind == ThingKind.Kunai || t.Kind == ThingKind.Dart, lit = t.Kind == ThingKind.Cracker;
            Color c = lit ? new Color(1f, 0.6f, 0.25f) : Color.Lerp(Make.PlayerColors[t.Owner], Color.white, 0.3f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(t.Age * 3.2f + t.Id);

            float size = t.Settled ? t.Kind == ThingKind.Spikes ? 1.7f : 0.6f : lit ? 0.95f : 0.75f, much = t.Settled && !lit ? 0.16f + 0.2f * pulse : 0.7f;
            Vector3 at = t.Settled ? t.Pos + Vector3.up * (t.Kind == ThingKind.Spikes ? 0.2f : lit ? 0.1f : 0f) - (quick ? t.Way * 0.15f : Vector3.zero) : t.Pos;
            item.Halo.enabled = true;
            item.Halo.transform.localPosition = at;
            item.Halo.transform.localScale = Vector3.one * size;
            Paint(item.Halo, c, much);

            // What sticks in something starts counting its age again: the streak goes out behind it.
            float left = !t.Settled ? 1f : quick ? 1f - t.Age / 0.22f : 0f, length = Mathf.Min(item.Flown, quick ? 3.2f : 1.3f) * left;
            item.Streak.enabled = length > 0.05f;
            if (length <= 0.05f) return;
            item.Streak.transform.localPosition = t.Pos - item.Way * (length * 0.5f);
            item.Streak.transform.localRotation = Quaternion.FromToRotation(Vector3.right, item.Way);
            item.Streak.transform.localScale = new Vector3(length, quick ? 0.11f : 0.16f, 1f);
            Paint(item.Streak, c, (quick ? 1.3f : 0.8f) * left);
        }

        static void Paint(MeshRenderer r, Color c, float much)
        {
            block.Clear();
            block.SetVector(color, new Vector4(c.r, c.g, c.b, much));
            r.SetPropertyBlock(block);
        }

        void Put(Item item)
        {
            item.Id = -1;
            item.Halo.enabled = item.Streak.enabled = false;
            if (item.Double != null) { item.Double.Shown = false; doubles[item.Double.Who].Push(item.Double); item.Double = null; }
            if (item.Model == null) return;
            item.Model.Shown = false;
            if (!spare.TryGetValue(item.Kind, out var left)) spare[item.Kind] = left = new Stack<MoonModel>();
            left.Push(item.Model);
            item.Model = null;
        }

        void Spikes(Item item, Lying t, float dt)
        {
            float was = item.Fell;
            item.Fell = Mathf.MoveTowards(item.Fell, t.Settled ? 1f : 0f, dt * 5f);
            var all = item.Model.Root;
            all.localPosition = t.Pos;
            if (was >= 1f && item.Fell >= 1f && all.GetChild(0).hasChanged == false) return;
            for (int i = 0; i < all.childCount; i++)
            {
                float a = i * 2.4f + t.Id, r = Rules.SpikeSize * 0.92f * Mathf.Sqrt((i + 0.6f) / all.childCount);
                var one = all.GetChild(i);
                Vector3 lies = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                float y = world.Top(t.Pos.x + lies.x, t.Pos.z + lies.z, t.Pos.y + 0.4f) - t.Pos.y;
                lies.y = Mathf.Abs(y) < 0.45f ? y : 0f;
                one.localPosition = Vector3.Lerp(lies * 0.16f + Vector3.up * (0.05f * (i % 3)), lies, item.Fell) + Vector3.up * (0.5f * item.Fell * (1f - item.Fell));
                one.localRotation = Quaternion.Euler(0f, i * 97f, 0f) * Quaternion.Euler((1f - item.Fell) * (400f * t.Age + i * 50f), 0f, 0f);
                one.hasChanged = false;
            }
        }

        // ---------------------------------------------------------------- bits

        /// <summary>A door comes apart: paper and laths, the way whoever went through it was going.</summary>
        public void Burst(int i, Vector3 way, float speed)
        {
            var p = place.Panels[i];
            for (int k = 0; k < 16; k++)
            {
                Vector3 at = p.Foot + p.Way * Random.Range(-0.45f, 0.45f) + Vector3.up * Random.Range(0.35f, 1.9f);
                Add(scraps, "Scrap", at, way * speed * Random.Range(0.2f, 0.9f) + Random.insideUnitSphere * 1.8f + Vector3.up * 1.2f, Random.Range(2.5f, 4.5f), 1.7f, Random.Range(0.5f, 1.25f));
            }
        }

        /// <summary>What is left of a double.</summary>
        public void Timber(Vector3 at) => Add(logs, "Log", at, Random.insideUnitSphere * 0.8f + Vector3.up * 2f, 5f, 0.2f, 1f);

        void Add(Stack<MoonModel> from, string name, Vector3 at, Vector3 vel, float life, float drag, float size)
        {
            if (bits.Count > 60) return;
            var m = from.Count > 0 ? from.Pop() : MoonLook.Put(name, root);
            m.Shown = true;
            m.Root.localPosition = at;
            m.Root.localRotation = name == "Log" ? Quaternion.identity : Random.rotation;
            m.Root.localScale = Vector3.one * size;
            bits.Add(new Bit { Model = m, Vel = vel, Spin = name == "Log" ? new Vector3(70f, 0f, 40f) : Random.insideUnitSphere * 500f, Left = life, Drag = drag });
        }

        void Fly(float dt)
        {
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                var t = b.Model.Root;
                b.Left -= dt;
                if (b.Left <= 0f)
                {
                    b.Model.Shown = false;
                    (t.name == "Log" ? logs : scraps).Push(b.Model);
                    bits.RemoveAt(i);
                    continue;
                }
                if (b.Left < 0.5f) t.localScale *= 1f - Mathf.Min(1f, dt * 5f);
                Vector3 at = t.localPosition;
                b.Vel += Vector3.down * (9.8f * dt);
                b.Vel *= Mathf.Exp(-b.Drag * dt);
                at += b.Vel * dt;
                float low = world.Top(at.x, at.z, at.y + 0.5f) + (t.name == "Log" ? 0.13f : 0.015f);
                if (at.y < low)
                {
                    at.y = low;
                    b.Vel = new Vector3(b.Vel.x * 0.4f, b.Vel.y < -1.5f ? -b.Vel.y * 0.25f : 0f, b.Vel.z * 0.4f);
                    b.Spin *= 0.3f;
                    if (t.name == "Log") t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.LookRotation(Vector3.up, t.up.sqrMagnitude > 0f ? World.Flat(t.up + Vector3.right * 0.01f) : Vector3.right), 1f - Mathf.Exp(-9f * dt));
                }
                else t.localRotation = Quaternion.Euler(b.Spin * dt) * t.localRotation;
                t.localPosition = at;
                bits[i] = b;
            }
        }

        /// <summary>
        /// Smoke, as one of the two sees it: their own is thin, the other's is a wall. Every puff is a sheet that turns to the
        /// camera; there are two sets of them, on layers only one camera draws.
        /// </summary>
        sealed class Clouds
        {
            const int Most = 6, Puffs = 46;
            readonly int viewer;
            readonly Mesh mesh = new Mesh { name = "Smoke", indexFormat = IndexFormat.UInt32 };
            readonly MeshRenderer renderer;
            readonly Vector3[] at = new Vector3[Most * Puffs * 4], size = new Vector3[Most * Puffs * 4];
            readonly Color[] how = new Color[Most * Puffs * 4];

            public Clouds(Transform root, int viewer)
            {
                this.viewer = viewer;
                var uv = new Vector2[at.Length];
                var sides = new int[Most * Puffs * 6];
                for (int i = 0, n = 0; i < Most * Puffs; i++)
                {
                    for (int k = 0; k < 4; k++) uv[i * 4 + k] = new Vector2(k == 0 || k == 3 ? 0f : 1f, k < 2 ? 0f : 1f);
                    foreach (int c in new[] { 0, 2, 1, 0, 3, 2 }) sides[n++] = i * 4 + c;
                }
                mesh.MarkDynamic();
                mesh.vertices = at; mesh.normals = size; mesh.uv = uv; mesh.colors = how; mesh.triangles = sides;
                mesh.bounds = MoonLook.Everywhere;
                var m = MoonLook.New("Smoke", "MoonSmoke");
                m.SetVector(color, new Vector4(0.62f, 0.66f, 0.74f, 1f));
                renderer = MoonLook.Surface("Smoke " + (viewer + 1), root, mesh, m);
                renderer.gameObject.layer = Make.PrivateLayer(viewer);
                renderer.enabled = false;
            }

            static float Hash(int n) { float x = Mathf.Sin(n * 12.9898f) * 43758.547f; return x - Mathf.Floor(x); }

            public void Update(MoonState s)
            {
                int used = 0;
                foreach (var t in s.Things)
                {
                    if (!t.On || t.Kind != ThingKind.Smoke || used == Most) continue;
                    float grown = 1f - Mathf.Exp(-t.Age / Rules.SmokeGrow * 1.6f), thin = Mathf.Clamp01((Rules.SmokeFor + 0.2f - t.Age) / 1.6f), mine = t.Owner == viewer ? 0.1f : 1f;
                    for (int i = 0; i < Puffs; i++)
                    {
                        int id = t.Id * 131 + i;
                        // Evenly through a flat dome, and slowly round
                        float u = (i + 0.5f) / Puffs, a = i * 2.39996f + t.Age * (0.12f + 0.1f * Hash(id)), high = Hash(id + 7), r = Rules.SmokeSize * 0.86f * Mathf.Sqrt(u) * grown * Mathf.Sqrt(Mathf.Max(0.05f, 1f - 0.75f * high * high));
                        Vector3 p = t.Pos + new Vector3(Mathf.Cos(a) * r, 0.35f + high * 2.7f * grown + 0.12f * t.Age * Hash(id + 3), Mathf.Sin(a) * r);
                        float big = Mathf.Lerp(0.5f, 1.55f + 0.6f * Hash(id + 11), grown);
                        var c = new Color(Hash(id + 1), Hash(id + 2), Hash(id + 5), thin * mine * 0.92f);
                        for (int k = 0; k < 4; k++) { int n = (used * Puffs + i) * 4 + k; at[n] = p; size[n] = new Vector3(big, 0f, 0f); how[n] = c; }
                    }
                    used++;
                }
                bool any = used > 0;
                if (renderer.enabled != any) renderer.enabled = any;
                if (!any) return;
                for (int n = used * Puffs * 4; n < at.Length; n++) { size[n] = Vector3.zero; how[n] = Color.clear; }
                mesh.vertices = at; mesh.normals = size; mesh.colors = how;
            }
        }
    }
}
