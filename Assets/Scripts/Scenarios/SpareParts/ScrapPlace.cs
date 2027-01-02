using System.Collections.Generic;
using Scrap.Sim;
using UnityEngine;

namespace Scrap
{
    /// <summary>Where it happens: the box in its hall, with a crowd round it, and the workshop where the robots are built.</summary>
    public sealed class ScrapPlace
    {
        /// <summary>How high the panes are, how far down the hall's floor is, and where the lamps hang.</summary>
        public const float High = 2.7f, Down = -0.9f, Lamps = 6.4f;
        /// <summary>Where the drivers stand, and how high.</summary>
        public const float DriverAt = 7.75f, DriverUp = 0.55f;
        /// <summary>The turntables in the workshop, and how high they are.</summary>
        public const float TableAt = 1.75f, TableUp = 0.16f, TableR = 0.98f;

        static readonly int now = Shader.PropertyToID("_ScrapNow"), roll = Shader.PropertyToID("_Roll");
        static readonly string[] folk = { "npc_man_big", "npc_man_casual", "npc_man_hoodie", "npc_man_punk", "npc_man_old", "npc_woman_casual", "npc_woman_sporty", "npc_woman_old", "npc_woman_winter", "npc_kid_boy", "npc_kid_girl", "worker_clown", "worker_chef", "worker_mechanic" };

        readonly Shop shop = new Shop();
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly Transform hall, work;
        readonly Material solid, crowd, air, glass;
        readonly Transform[] lids = new Transform[2], saws = new Transform[4], tables = new Transform[2];
        readonly Light sun;
        float turned;

        public ScrapPlace(Transform parent)
        {
            solid = Shop.Metal(); crowd = Shop.Metal(); air = Shop.Air(-5); glass = Shop.Air(5);
            solid.name = "Scrap place";
            hall = new GameObject("Hall").transform; hall.SetParent(parent, false);
            work = new GameObject("Workshop").transform; work.SetParent(parent, false);
            sun = Make.Sun(parent, Color.white, 1f, Quaternion.LookRotation(-new Vector3(0.28f, 0.93f, -0.24f)).eulerAngles); // as in Scrap.cginc
            sun.shadowStrength = 1f;
            sun.shadowBias = 0.02f; sun.shadowNormalBias = 0.25f;
            Floor(); Walls(); Hall(); People(); Rig(); Workshop();
        }

        public void Destroy() { foreach (var m in meshes) Object.Destroy(m); foreach (var m in new[] { solid, crowd, air, glass }) Object.Destroy(m); }

        /// <summary>lively: how loud the crowd is. house: how bright the lamps are.</summary>
        public void Show(Box box, bool building, float time, float house, float lively, float dt)
        {
            if (hall.gameObject.activeSelf == building) hall.gameObject.SetActive(!building);
            if (work.gameObject.activeSelf != building) work.gameObject.SetActive(building);
            float pit = box.Pit, up = box.Saws(out int pair);
            Shader.SetGlobalVector(now, new Vector4(time, building ? 1f : house, pit, building ? 1f : 0f));
            crowd.SetVector(roll, new Vector4(0f, 0f, lively, 0f));
            turned = (turned + dt * 16f) % 360f;
            if (building) { for (int p = 0; p < 2; p++) tables[p].localRotation = Quaternion.Euler(0f, Table(p), 0f); return; }
            float open = pit * pit * (3f - 2f * pit) * 88f;
            for (int s = 0; s < 2; s++) lids[s].localRotation = Quaternion.Euler(0f, 0f, s == 0 ? -open : open);
            for (int i = 0; i < 4; i++)
            {
                float mine = i / 2 == pair ? Mathf.Max(0f, up) : 0f, shake = i / 2 == pair && up < 0f ? 0.02f : 0f;
                Vector3 at = Box.SawAt(i / 2, i % 2);
                saws[i].localPosition = new Vector3(at.x, Mathf.Lerp(-Rules.SawRadius - 0.03f, 0f, mine) + shake, at.z);
                saws[i].localRotation = Quaternion.Euler(0f, 0f, time * 2600f % 360f);
            }
        }

        /// <summary>How far a turntable has turned.</summary>
        public float Table(int p) => p == 0 ? turned : -turned;

        Mesh Keep(string name) { var m = shop.Bake(name); meshes.Add(m); return m; }
        MeshRenderer Put(Transform under, string name, Material m, bool casts = true) => Shop.Hang(under, name, Keep(name), m, casts);

        static float Any(int i) { float v = Mathf.Sin(i * 91.7f + 1.3f) * 24634.63f; return v - Mathf.Floor(v); }

        // ---------------------------------------------------------------- the box

        void Floor()
        {
            var deck = new Stuff(Stuff.Deck, Color.grey, 0.5f, 0.4f);
            const float h = Rules.Half, p = Rules.PitHalf;
            void Slab(float x0, float x1, float z0, float z1) => shop.Sheet(new Vector3(x0, 0f, z0), new Vector3(x1 - x0, 0f, 0f), new Vector3(0f, 0f, z1 - z0), Vector3.up, deck);
            Slab(-h, h, -h, -p); Slab(-h, h, p, h); Slab(-h, -p, -p, p); Slab(p, h, -p, p);
            var shaft = new Stuff(Stuff.Plain, new Color(0.20f, 0.19f, 0.19f), 0.3f, 0.7f);
            float d = -Rules.PitDeep;
            shop.Sheet(new Vector3(-p, d, -p), new Vector3(2 * p, 0f, 0f), new Vector3(0f, 0f, 2 * p), Vector3.up, shaft);
            for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0f, i * 90f, 0f); shop.Quad(q * new Vector3(-p, d, p), q * new Vector3(p, d, p), q * new Vector3(p, 0f, p), q * new Vector3(-p, 0f, p), q * Vector3.back, shaft); }
            var spikes = Stuff.Steel;
            for (int i = 0; i < 25; i++) shop.Rod(new Vector3((i % 5 - 2) * 0.36f, d, (i / 5 - 2) * 0.36f), new Vector3((i % 5 - 2) * 0.36f, d + 0.22f, (i / 5 - 2) * 0.36f), 0.04f, 0.003f, spikes, 8, false);
            Put(hall, "Floor", solid);
            for (int s = 0; s < 2; s++)
            {
                float way = s == 0 ? 1f : -1f; // hinged on the outside, meeting in the middle
                shop.Sheet(new Vector3(s == 0 ? 0f : -p, 0f, -p), new Vector3(p, 0f, 0f), new Vector3(0f, 0f, 2 * p), Vector3.up, deck);
                shop.Box(new Vector3(way * p * 0.5f, -0.02f, 0f), new Vector3(p * 0.5f - 0.004f, 0.018f, p - 0.004f), Stuff.Dark, 0.002f);
                lids[s] = Put(hall, "Lid", solid).transform;
                lids[s].localPosition = new Vector3(-way * p, 0f, 0f);
            }
            var teeth = new Vector2[48];
            for (int i = 0; i < teeth.Length; i++) { float a = i * 2f * Mathf.PI / teeth.Length, r = Rules.SawRadius * (i % 3 == 0 ? 1f : i % 3 == 1 ? 0.88f : 0.93f); teeth[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }
            shop.Cut(Vector3.zero, Vector3.right, Vector3.up, 0.006f, Stuff.Steel, teeth);
            shop.Rod(new Vector3(0f, 0f, -0.012f), new Vector3(0f, 0f, 0.012f), 0.08f, 0.08f, Stuff.Paint(new Color(0.85f, 0.10f, 0.06f)), 18);
            var saw = Keep("Floor saw");
            for (int i = 0; i < 4; i++) saws[i] = Shop.Hang(hall, "Floor saw", saw, solid).transform;
        }

        void Walls()
        {
            const float h = Rules.Half;
            var post = Stuff.Paint(new Color(0.16f, 0.17f, 0.19f), 0.35f);
            for (int side = 0; side < 4; side++)
            {
                shop.In(Vector3.zero, Quaternion.Euler(0f, side * 90f, 0f));
                bool ends = side % 2 == 1; // towards the drivers
                // What they are thrown against: a steel kerb with stripes.
                shop.Box(new Vector3(0f, 0.17f, h + 0.06f), new Vector3(h + 0.12f, 0.17f, 0.06f), Stuff.Dark, 0.012f);
                for (int i = 0; i < 24; i++) if (i % 2 == 0) shop.Quad(new Vector3(-h + i * 0.5f, 0.03f, h - 0.001f), new Vector3(-h + i * 0.5f + 0.5f, 0.03f, h - 0.001f), new Vector3(-h + i * 0.5f + 0.7f, 0.31f, h - 0.001f), new Vector3(-h + i * 0.5f + 0.2f, 0.31f, h - 0.001f), Vector3.back, new Stuff(Stuff.Plain, new Color(0.85f, 0.62f, 0.10f), 0f, 0.55f));
                for (int i = 0; i <= 4; i++) shop.Box(new Vector3(-h + i * 3f, High * 0.5f, h + 0.09f), new Vector3(0.045f, High * 0.5f, 0.05f), post, 0.01f);
                foreach (float y in new[] { High * 0.55f, High }) shop.Box(new Vector3(0f, y, h + 0.09f), new Vector3(h + 0.12f, 0.03f, 0.045f), post, 0.008f);
                // A strip of light along the top: red at one end, blue at the other.
                if (ends) shop.Box(new Vector3(0f, High + 0.05f, h + 0.09f), new Vector3(h, 0.014f, 0.02f), Stuff.Glows(Make.PlayerColors[side == 3 ? 0 : 1], 3.4f), 0.004f);
                else for (int e = 0; e < 2; e++) shop.Box(new Vector3((e == 0 ? -1f : 1f) * (h * 0.5f + 0.02f), High + 0.05f, h + 0.09f), new Vector3(h * 0.5f, 0.014f, 0.02f), Stuff.Glows(Make.PlayerColors[e == 0 == (side == 0) ? 0 : 1], 3.4f), 0.004f);
            }
            shop.In(Vector3.zero);
            Put(hall, "Frame", solid);
            for (int side = 0; side < 4; side++)
            {
                var q = Quaternion.Euler(0f, side * 90f, 0f);
                Vector3 a = q * new Vector3(-h, 0.33f, h + 0.05f), b = q * new Vector3(h, 0.33f, h + 0.05f), up = Vector3.up * (High - 0.33f), n = q * Vector3.back;
                shop.Four(shop.Air(a, n, Color.white, side * 12f, 0f, 10), shop.Air(b, n, Color.white, side * 12f + 12f, 0f, 10), shop.Air(b + up, n, Color.white, side * 12f + 12f, High, 10), shop.Air(a + up, n, Color.white, side * 12f, High, 10));
                var r = Put(hall, "Pane", glass, false);
                r.gameObject.layer = 0;
            }
        }

        // ---------------------------------------------------------------- the hall

        void Hall()
        {
            var ground = new Stuff(Stuff.Concrete, new Color(0.24f, 0.24f, 0.26f), 0f, 0.7f);
            shop.Sheet(new Vector3(-30f, Down, -30f), new Vector3(60f, 0f, 0f), new Vector3(0f, 0f, 60f), Vector3.up, ground);
            // The stage the box stands on.
            var skirt = new Stuff(Stuff.Plain, new Color(0.09f, 0.09f, 0.11f), 0f, 0.6f);
            const float e = Rules.Half + 0.45f;
            for (int i = 0; i < 4; i++)
            {
                shop.In(Vector3.zero, Quaternion.Euler(0f, i * 90f, 0f));
                shop.Quad(new Vector3(-e, Down, e), new Vector3(e, Down, e), new Vector3(e, 0f, e), new Vector3(-e, 0f, e), Vector3.forward, skirt);
                shop.Quad(new Vector3(-e, 0f, Rules.Half), new Vector3(e, 0f, Rules.Half), new Vector3(e, 0f, e), new Vector3(-e, 0f, e), Vector3.up, skirt);
                shop.Box(new Vector3(0f, -0.10f, e + 0.004f), new Vector3(e, 0.015f, 0.006f), Stuff.Glows(new Color(1f, 0.62f, 0.2f), 1.1f), 0.002f);
            }
            shop.In(Vector3.zero);
            // Where the drivers stand.
            for (int p = 0; p < 2; p++)
            {
                float s = p == 0 ? -1f : 1f;
                Color c = Make.PlayerColors[p];
                shop.Box(new Vector3(s * (DriverAt + 0.25f), (Down + DriverUp) * 0.5f, 0f), new Vector3(0.95f, (DriverUp - Down) * 0.5f, 1.5f), Stuff.Paint(new Color(0.14f, 0.14f, 0.16f), 0.5f), 0.02f);
                shop.Box(new Vector3(s * (DriverAt + 0.25f), DriverUp + 0.004f, 0f), new Vector3(0.90f, 0.006f, 1.44f), Stuff.Rubber, 0.002f);
                for (int e2 = -1; e2 <= 1; e2 += 2)
                {
                    shop.Box(new Vector3(s * (DriverAt + 0.25f), DriverUp - 0.03f, e2 * 1.505f), new Vector3(0.93f, 0.016f, 0.008f), Stuff.Glows(c, 3f), 0.002f);
                    shop.Pipe(0.018f, Stuff.Steel, 8, new Vector3(s * (DriverAt - 0.5f), DriverUp, e2 * 1.4f), new Vector3(s * (DriverAt - 0.5f), DriverUp + 0.62f, e2 * 1.4f), new Vector3(s * (DriverAt + 1.1f), DriverUp + 0.62f, e2 * 1.4f), new Vector3(s * (DriverAt + 1.1f), DriverUp, e2 * 1.4f));
                }
                shop.Pipe(0.018f, Stuff.Steel, 8, new Vector3(s * (DriverAt - 0.62f), DriverUp + 0.34f, -1.4f), new Vector3(s * (DriverAt - 0.62f), DriverUp + 0.34f, 1.4f));
                // Their corner: a screen with their colour, a toolbox, spare tyres.
                shop.Kit("supply_toolbox_open", new Vector3(s * (DriverAt + 0.75f), DriverUp + 0.01f, -0.95f), Quaternion.Euler(0f, 90f * s, 0f), 1.1f, c, 0.5f);
                shop.Kit("construction_tire_stack", new Vector3(s * (DriverAt + 0.7f), DriverUp + 0.01f, 1.0f), Quaternion.identity, 0.55f);
                shop.Kit("raceway_engine_block", new Vector3(s * (DriverAt + 0.2f), Down, -2.3f), Quaternion.Euler(0f, 40f * s, 0f), 0.8f);
            }
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? -1f : 1f, sz = i < 2 ? -1f : 1f;
                shop.Kit("stage_speaker_tower", new Vector3(sx * 8.6f, Down, sz * 7.3f), Quaternion.Euler(0f, sx * -45f + (sz > 0f ? 180f + sx * 90f : 0f), 0f), 1.9f);
            }
            for (int i = 0; i < 7; i++) for (int s = -1; s <= 1; s += 2) shop.Kit("stage_crowd_barrier", new Vector3((i - 3) * 2.02f, Down, s * 7.9f), Quaternion.Euler(0f, s > 0 ? 180f : 0f, 0f));
            // Benches: along both sides and behind the drivers.
            foreach (var (at, turn) in Benches()) shop.Kit("stadium_bleachers", at, turn, 1f, new Color(0.35f, 0.37f, 0.45f), 0.6f);
            // The big screens.
            for (int s = -1; s <= 1; s += 2)
            {
                shop.In(new Vector3(0f, 5.0f, s * 14.2f), Quaternion.Euler(12f * -s * -1f, s > 0 ? 0f : 180f, 0f));
                shop.Box(new Vector3(0f, 0f, 0.14f), new Vector3(4.15f, 2.4f, 0.12f), Stuff.Black, 0.03f);
                shop.Sheet(new Vector3(-4f, -2.25f, 0f), new Vector3(8f, 0f, 0f), new Vector3(0f, 4.5f, 0f), Vector3.back, new Stuff(Stuff.Screen, Color.white, 1f, 1f));
            }
            shop.In(Vector3.zero);
            Put(hall, "Hall", solid, false).receiveShadows = false;
        }

        static IEnumerable<(Vector3 at, Quaternion turn)> Benches()
        {
            for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2) yield return (new Vector3((i - 1.5f) * 5.2f, Down, s * 9.4f), Quaternion.Euler(0f, s > 0 ? 180f : 0f, 0f));
            for (int i = 0; i < 2; i++) for (int s = -1; s <= 1; s += 2) yield return (new Vector3(s * 11.2f, Down, (i - 0.5f) * 5.2f), Quaternion.Euler(0f, -90f * s, 0f));
        }

        void People()
        {
            int n = 0, bench = 0;
            foreach (var (at, turn) in Benches())
            {
                for (int row = 0; row < 5; row++)
                    for (int seat = 0; seat < 6; seat++)
                    {
                        n++;
                        if (Any(n) < 0.42f) continue;
                        Vector3 on = at + turn * new Vector3((seat - 2.5f) * 0.80f + (Any(n * 3) - 0.5f) * 0.22f, 0.54f + 0.4f * row, -0.02f - 0.75f * row);
                        // In front of the drivers' ends they wear their colour.
                        Color fan = Any(n * 7) < Mathf.InverseLerp(-9f, 9f, on.x) ? Make.PlayerColors[1] : Make.PlayerColors[0];
                        shop.Kit(folk[(int)(Any(n * 5) * folk.Length) % folk.Length], on, turn * Quaternion.Euler(0f, (Any(n * 11) - 0.5f) * 40f, 0f), 0.95f + Any(n * 13) * 0.1f, fan, Any(n * 17) < 0.45f ? 0.5f : 0.08f, Stuff.Crowd, Any(n * 19) * 0.98f + 0.01f);
                    }
                if (++bench % 2 == 0) Put(hall, "Crowd", crowd, false).receiveShadows = false;
            }
        }

        void Rig()
        {
            // Trusses over the box, with rows of lamps under them.
            for (int k = -1; k <= 1; k++)
                for (int i = -2; i <= 2; i++) shop.Kit("stage_truss", new Vector3(i * 3f, Lamps + 0.12f, k * 3.1f), Quaternion.identity);
            for (int s = -1; s <= 1; s += 2) for (int i = -2; i <= 2; i++) shop.Kit("stage_truss", new Vector3(s * 7.4f, Lamps + 0.42f, i * 3f), Quaternion.Euler(0f, 90f, 0f));
            for (int k = -1; k <= 1; k++)
                shop.Box(new Vector3(0f, Lamps, k * 3.1f), new Vector3(5.2f, 0.03f, 0.16f), Stuff.Glows(new Color(1f, 0.97f, 0.92f), 3.2f), 0.01f);
            for (int k = -1; k <= 1; k += 2) for (int i = -2; i <= 2; i++) shop.Kit("stage_light_spot", new Vector3(i * 2.6f, Lamps - 0.30f, k * 3.1f), Quaternion.Euler(20f * k, 0f, 0f), 0.9f);
            for (int i = 0; i < 4; i++) shop.Rod(new Vector3(i % 2 == 0 ? -7.4f : 7.4f, Down, i < 2 ? -7.1f : 7.1f), new Vector3(i % 2 == 0 ? -7.4f : 7.4f, Lamps + 0.6f, i < 2 ? -7.1f : 7.1f), 0.07f, 0.07f, Stuff.Dark, 10, false);
            Put(hall, "Rig", solid, false).receiveShadows = false;

            // Light you can see: cones from the lamps, red ones and blue ones from the corners.
            void Beam(Vector3 from, Vector3 to, float r0, float r1, Color c)
            {
                Vector3 way = (to - from).normalized, a = Vector3.Cross(way, Vector3.up); a = a.sqrMagnitude < 0.01f ? Vector3.right : a.normalized;
                Vector3 b = Vector3.Cross(way, a);
                for (int k = 0; k < 3; k++)
                {
                    float t = k * Mathf.PI / 3f;
                    Vector3 o = a * Mathf.Cos(t) + b * Mathf.Sin(t), n = Vector3.Cross(way, o);
                    shop.Four(shop.Air(from - o * r0, n, c, 0f, -1f, 11), shop.Air(from + o * r0, n, c, 0f, 1f, 11), shop.Air(to + o * r1, n, c, 1f, 1f, 11), shop.Air(to - o * r1, n, c, 1f, -1f, 11));
                }
            }
            for (int k = -1; k <= 1; k += 2) for (int i = -2; i <= 2; i++) Beam(new Vector3(i * 2.6f, Lamps - 0.1f, k * 3.1f), new Vector3(i * 2.0f, 0.4f, k * 1.7f), 0.10f, 0.95f, new Color(0.60f, 0.62f, 0.70f, 0.045f));
            for (int i = 0; i < 4; i++) Beam(new Vector3(i % 2 == 0 ? -7.4f : 7.4f, Lamps + 0.4f, i < 2 ? -7f : 7f), new Vector3(i % 2 == 0 ? 0f : 0f, 0.2f, i < 2 ? 2f : -2f), 0.12f, 1.3f, UI.Alpha(Make.PlayerColors[i % 2], 0.055f));
            Put(hall, "Beams", air, false);
        }

        // ---------------------------------------------------------------- the workshop

        void Workshop()
        {
            var ground = new Stuff(Stuff.Concrete, new Color(0.42f, 0.42f, 0.43f), 0f, 0.5f);
            var wall = new Stuff(Stuff.Concrete, new Color(0.34f, 0.38f, 0.42f), 0f, 0.8f);
            shop.Sheet(new Vector3(-8f, 0f, -7f), new Vector3(16f, 0f, 0f), new Vector3(0f, 0f, 11f), Vector3.up, ground);
            shop.Sheet(new Vector3(-8f, 0f, 3.6f), new Vector3(16f, 0f, 0f), new Vector3(0f, 4.4f, 0f), Vector3.back, wall);
            for (int s = -1; s <= 1; s += 2) shop.Sheet(new Vector3(s * 6.2f, 0f, -7f), new Vector3(0f, 0f, 11f), new Vector3(0f, 4.4f, 0f), Vector3.left * s, wall);
            // A stripe of each colour on the wall, and a yellow line on the floor.
            for (int p = 0; p < 2; p++) shop.Quad(new Vector3(p == 0 ? -6.2f : 0f, 1.95f, 3.59f), new Vector3(p == 0 ? 0f : 6.2f, 1.95f, 3.59f), new Vector3(p == 0 ? 0f : 6.2f, 2.10f, 3.59f), new Vector3(p == 0 ? -6.2f : 0f, 2.10f, 3.59f), Vector3.back, Stuff.Paint(Make.PlayerColors[p], 0.6f));
            shop.Quad(new Vector3(-6.2f, 0.002f, 1.9f), new Vector3(6.2f, 0.002f, 1.9f), new Vector3(6.2f, 0.002f, 2.0f), new Vector3(-6.2f, 0.002f, 2.0f), Vector3.up, Stuff.Paint(new Color(0.85f, 0.65f, 0.10f), 0.5f));

            shop.Kit("factory_shelf_rack", new Vector3(-4.4f, 0f, 3.0f), Quaternion.Euler(0f, 180f, 0f));
            shop.Kit("factory_shelf_rack", new Vector3(4.4f, 0f, 3.0f), Quaternion.Euler(0f, 180f, 0f));
            shop.Kit("shopfloor_workbench", new Vector3(-1.75f, 0f, 3.1f), Quaternion.Euler(0f, 180f, 0f), 1.1f);
            shop.Kit("shopfloor_workbench", new Vector3(1.75f, 0f, 3.1f), Quaternion.Euler(0f, 180f, 0f), 1.1f);
            shop.Kit("factory_robot_arm", new Vector3(0f, 0f, 1.35f), Quaternion.Euler(0f, 180f, 0f), 1.05f);
            shop.Kit("raceway_engine_block", new Vector3(-3.5f, 0f, 1.6f), Quaternion.Euler(0f, 130f, 0f));
            shop.Kit("raceway_engine_block", new Vector3(3.6f, 0f, 1.5f), Quaternion.Euler(0f, 220f, 0f));
            shop.Kit("construction_tire_stack", new Vector3(-5.3f, 0f, 1.5f), Quaternion.identity);
            shop.Kit("construction_tire_stack", new Vector3(5.3f, 0f, 1.6f), Quaternion.Euler(0f, 60f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                shop.Kit("supply_toolbox_open", new Vector3(s * 3.05f, 0f, -0.55f), Quaternion.Euler(0f, 180f + s * 25f, 0f), 1.25f);
                shop.Kit("power_angle_grinder", new Vector3(s * 1.4f, 1.10f, 2.95f), Quaternion.Euler(0f, 60f * s, 0f));
                shop.Kit("power_drill", new Vector3(s * 2.0f, 1.16f, 2.9f), Quaternion.Euler(0f, -110f * s, 0f));
                shop.Kit("tool_sledgehammer", new Vector3(s * 2.75f, 0.27f, 3.35f), Quaternion.Euler(-14f, 90f, 0f));
            }
            // Tools on the wall.
            for (int i = 0; i < 12; i++) shop.Kit(i % 3 == 1 ? "tool_sledgehammer" : "tool_spanner", new Vector3((i - 5.5f) * 0.30f, 2.62f, 3.54f), Quaternion.Euler(0f, 0f, i % 2 == 0 ? 8f : 172f), i % 3 == 1 ? 0.55f : 1.25f + 0.2f * (i % 4));
            shop.Box(new Vector3(0f, 2.62f, 3.585f), new Vector3(1.95f, 0.38f, 0.01f), Stuff.Paint(new Color(0.55f, 0.40f, 0.24f), 0.8f), 0.004f);
            // Lamps over the tables.
            for (int s = -1; s <= 1; s += 2)
            {
                shop.Box(new Vector3(s * TableAt, 3.35f, 0.3f), new Vector3(0.85f, 0.04f, 0.14f), Stuff.Black, 0.01f);
                shop.Box(new Vector3(s * TableAt, 3.30f, 0.3f), new Vector3(0.80f, 0.012f, 0.10f), Stuff.Glows(new Color(1f, 0.96f, 0.88f), 3f), 0.004f);
                shop.Turned(new Vector3(s * TableAt, 0f, 0f), Vector3.up, Stuff.Dark, 44, new Vector2(TableR + 0.10f, 0f), new Vector2(TableR + 0.08f, TableUp - 0.05f), new Vector2(TableR - 0.05f, TableUp - 0.045f));
            }
            Put(work, "Workshop", solid);
            for (int p = 0; p < 2; p++)
            {
                shop.Turned(Vector3.zero, Vector3.up, Stuff.Dark, 44, new Vector2(TableR, -0.05f), new Vector2(TableR, -0.012f), new Vector2(TableR - 0.012f, 0f), new Vector2(0f, 0f));
                shop.Turned(new Vector3(0f, 0.0015f, 0f), Vector3.up, Stuff.Glows(Make.PlayerColors[p], 1.8f), 44, new Vector2(TableR * 0.93f, 0f), new Vector2(TableR * 0.90f, 0f));
                for (int i = 0; i < 12; i++) shop.Box(Quaternion.Euler(0f, i * 30f, 0f) * new Vector3(0f, 0.001f, TableR * 0.965f), new Vector3(0.05f, 0.001f, 0.012f), i % 2 == 0 ? Stuff.Yellow : Stuff.Black, 0f, Quaternion.Euler(0f, i * 30f, 0f));
                tables[p] = Put(work, "Turntable", solid).transform;
                tables[p].localPosition = new Vector3(p == 0 ? -TableAt : TableAt, TableUp, 0f);
            }
        }
    }
}
