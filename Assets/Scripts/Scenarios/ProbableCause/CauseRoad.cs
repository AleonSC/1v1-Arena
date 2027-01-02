using System.Collections.Generic;
using System.Globalization;
using TrafficStop.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrafficStop
{
    /// <summary>
    /// The bridge, the river below it, whatever grows on the banks (Plants.txt, which Blender wrote), and who drives by. Before the
    /// stop that only depends on the time. After it nobody comes but who the simulation sends, so that lights far off always mean
    /// something.
    /// </summary>
    public sealed class CauseRoad
    {
        const float Every = 11.5f, Speed = 27f, FarLane = -7.7f, NearLane = -4.4f;
        static readonly Color[] paints = { new Color(0.62f, 0.12f, 0.10f), new Color(0.18f, 0.28f, 0.42f), new Color(0.72f, 0.70f, 0.64f), new Color(0.16f, 0.17f, 0.19f), new Color(0.70f, 0.52f, 0.16f), new Color(0.20f, 0.36f, 0.26f) };

        readonly List<Mesh> made = new List<Mesh>();
        readonly Transform[] passing = new Transform[2];
        readonly MeshRenderer[] looks = new MeshRenderer[2];
        readonly Transform truck, river;
        /// <summary>Who the simulation sent, and for how long they have been on their way.</summary>
        Nuisance sent;
        float sentFor;
        int slot = -1, count;
        bool near;

        /// <summary>Whoever is nearest on the road: where its lamps are, which way it goes, how big it is (0: nobody).</summary>
        public Vector3 By { get; private set; }
        public float ByWay { get; private set; }
        public float BySize { get; private set; }
        /// <summary>Where the truck is, while there is one.</summary>
        public bool TruckComes => sent == Nuisance.Truck;
        public Vector3 TruckAt => truck.position;

        public CauseRoad(Transform root)
        {
            CauseLook.Part("Bridge", "Bridge", root);
            river = CauseLook.Joint("River", root);
            foreach (var far in new[] { CauseLook.Part("Bridge", "Banks", root), CauseLook.Part("Bridge", "River", river), CauseLook.Part("Road", "Treeline", root) }) { far.shadowCastingMode = ShadowCastingMode.Off; far.receiveShadows = false; }
            Plant(root);
            for (int i = 0; i < 2; i++)
            {
                passing[i] = CauseLook.Joint(i == 0 ? "Passing car" : "Passing van", root);
                looks[i] = CauseLook.Part("Cars", i == 0 ? "Saloon" : "Van", passing[i]);
                passing[i].gameObject.SetActive(false);
            }
            truck = CauseLook.Joint("Truck", root);
            CauseLook.Part("Cars", "Truck", truck);
            truck.gameObject.SetActive(false);
        }

        public void Drop() { foreach (var m in made) Object.Destroy(m); }

        /// <summary>One mesh for every 32 metres of either side, so that what's behind a camera isn't drawn.</summary>
        void Plant(Transform root)
        {
            var list = Resources.Load<TextAsset>("ProbableCause/Plants");
            if (list == null) { Debug.LogError("Missing: Resources/ProbableCause/Plants.txt"); return; }
            var shapes = CauseLook.File("Road");
            var plots = new Dictionary<int, List<CombineInstance>>();
            foreach (string line in list.text.Split('\n'))
            {
                var w = line.Trim().Split(' ');
                if (w.Length < 6 || !shapes.TryGetValue(w[0], out var shape)) continue;
                float N(int i) => float.Parse(w[i], CultureInfo.InvariantCulture);
                var at = new Vector3(N(1), N(2), N(3));
                bool small = w[0][0] == 'T' || w[0][0] == 'B';
                int plot = (Mathf.FloorToInt(at.z / 32f) + 50) * 4 + (at.x > 0f ? 1 : 0) + (small ? 2 : 0);
                if (!plots.TryGetValue(plot, out var all)) plots[plot] = all = new List<CombineInstance>();
                all.Add(new CombineInstance { mesh = shape.Mesh, transform = Matrix4x4.TRS(at, Quaternion.Euler(0f, N(4), 0f), Vector3.one * N(5)) * Matrix4x4.TRS(Vector3.zero, shape.Rest, shape.Scale) });
            }
            foreach (var plot in plots)
            {
                var mesh = new Mesh { name = "Plants " + plot.Key, indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(plot.Value.ToArray(), true, true);
                mesh.UploadMeshData(true);
                made.Add(mesh);
                CauseLook.Surface(mesh.name, root, mesh, CauseLook.Solid, true);
            }
        }

        static float Chance(int n) { float v = Mathf.Sin(n * 12.9898f + 4.1f) * 43758.547f; return v - Mathf.Floor(v); }

        /// <summary>How much of what the officer sees is headlights, 0 to 1.</summary>
        public static float Glare(CauseState s)
        {
            if (s.Trouble != Nuisance.Car && s.Trouble != Nuisance.Truck) return 0f;
            return Mathf.Clamp01(s.TroubleFor * 5f) * Mathf.Clamp01(((s.Trouble == Nuisance.Car ? Rules.CarBlinds : Rules.TruckBlinds) - s.TroubleFor) * 2.5f);
        }

        public void Update(CauseState s, float dt)
        {
            float t = s.Time;
            // The river never lies quite still, and the moon in it doesn't either.
            river.localPosition = new Vector3(0.7f * Mathf.Sin(t * 0.31f), 0.05f * Mathf.Sin(t * 0.8f), 0.9f * Mathf.Sin(t * 0.23f + 1f));

            // Whoever was sent is seen from afar, and then drives on for as long as they can be seen.
            var comes = s.Coming == Nuisance.Car || s.Coming == Nuisance.Truck ? s.Coming : Nuisance.None;
            if (comes != Nuisance.None) { if (sent != comes || sentFor > Rules.Warning(comes)) count++; sent = comes; sentFor = Rules.Warning(comes) - s.ComingIn; }
            else if (s.Trouble == Nuisance.Car || s.Trouble == Nuisance.Truck) { sent = s.Trouble; sentFor = Rules.Warning(sent) + s.TroubleFor; }
            else if (sent != Nuisance.None && (sentFor += dt) > 12f) sent = Nuisance.None;

            // Before that it's whoever happens to pass. In the near lane only while nobody stands beside it.
            int n = Mathf.FloorToInt(t / Every);
            if (n != slot) { slot = n; near = s.Phase == Phase.Hide && s.Clock > 12f && Chance(n + 90) < 0.6f; }
            bool big = sent == Nuisance.Truck, ours = sent == Nuisance.Car;
            float way = near && !ours ? 1f : -1f, z = ours ? (Rules.Warning(sent) + Rules.PassesAt - sentFor) * Speed : way * (t - n * Every - 5.2f) * Speed;
            int look = ours ? count * 3 : n, kind = Chance(look + 31) < 0.7f ? 0 : 1;
            bool by = ours ? z > -160f : sent == Nuisance.None && Chance(n + 7) < 0.8f && Mathf.Abs(z) < 140f && (s.Phase == Phase.Hide || s.Outcome != 0);
            for (int i = 0; i < 2; i++)
            {
                bool on = by && kind == i;
                if (passing[i].gameObject.activeSelf != on) passing[i].gameObject.SetActive(on);
                if (!on) continue;
                passing[i].SetPositionAndRotation(new Vector3(way > 0f ? NearLane : FarLane, 0f, z), Quaternion.Euler(0f, way > 0f ? 0f : 180f, 0f));
                CauseLook.Paint(looks[i], paints[(int)(Chance(look + 55) * paints.Length) % paints.Length]);
            }
            BySize = by ? 1f : 0f; ByWay = way;
            By = new Vector3(way > 0f ? NearLane : FarLane, 0.7f, z + way * 2.2f);

            if (truck.gameObject.activeSelf != big) truck.gameObject.SetActive(big);
            if (!big) return;
            z = (Rules.Warning(sent) + Rules.PassesAt - sentFor) * Speed;
            truck.SetPositionAndRotation(new Vector3(FarLane, 0.012f * Mathf.Sin(t * 31f), z), Quaternion.Euler(0f, 180f + 0.3f * Mathf.Sin(t * 3f), 0f));
            BySize = 2f; ByWay = -1f; By = new Vector3(FarLane, 1.2f, z - 6.5f);
        }
    }
}
