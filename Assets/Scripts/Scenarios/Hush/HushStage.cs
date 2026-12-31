using System.Collections.Generic;
using Hushed.Sim;
using UnityEngine;

namespace Hushed
{
    /// <summary>
    /// The station with its lamps, boards and trains; and, once everybody is on board, the carriage with the tunnel going by. Both
    /// have the middle of the floor at 0, so only one of them is there at a time.
    /// </summary>
    public sealed class HushStage
    {
        /// <summary>How far a train's middle is from the platform's, and from one of its cars to the next.</summary>
        public const float Track = 8.04f;
        const float CarLong = 12.2f;
        /// <summary>A car from its middle out to its side, and from the floor up to its roof.</summary>
        public const float CarSide = 1.4f, CarRoof = 2.36f;
        const int Cars = 4;
        const float LeafAt = 1.335f, LeafWide = 0.66f;

        /// <summary>One car of a train. Its doors are pairs of leaves that slide apart.</summary>
        sealed class Car
        {
            public readonly Transform Root;
            readonly List<(Transform leaf, float side, float door, float way)> leaves = new List<(Transform, float, float, float)>();

            public Car(Transform parent)
            {
                Root = new GameObject("Car").transform;
                Root.SetParent(parent, false);
                HushLook.Add("Car", Root, HushLook.OfTrain, true);
                HushLook.Add("Strip", Root, HushLook.Air, true);
                foreach (float door in Carriage.Doors)
                    for (int s = -1; s < 2; s += 2)
                        for (int e = -1; e < 2; e += 2)
                        {
                            var leaf = HushLook.Add("Leaf", Root).Root;
                            leaf.localScale = new Vector3(s, 1f, -e); // as made it reaches from the middle of the door towards -z
                            leaves.Add((leaf, s, door, e));
                        }
                Open(0, 0f);
            }

            public void Open(int side, float much)
            {
                foreach (var (leaf, s, door, way) in leaves) leaf.localPosition = new Vector3(s * LeafAt, 0f, door + way * (s == side ? much * LeafWide : 0f));
            }
        }

        readonly GameObject station, ride;
        readonly HushModel[] whole = new HushModel[Station.Fixtures.Length], broken = new HushModel[Station.Fixtures.Length];
        readonly float[] sick = new float[Station.Lamps]; // a lamp that has only just been hit still flickers
        readonly Transform train;
        readonly Car[] cars = new Car[Cars];
        readonly Transform[] tube = new Transform[5];
        readonly HushBoard boards;
        int was = -1;
        float tunnel, power = 1f, stationPower = 1f;
        /// <summary>How fast the train beside the platform goes, and where the middle of it is.</summary>
        public float TrainSpeed { get; private set; }
        public float TrainAt { get; private set; } = 999f;
        /// <summary>How bright the carriage is, 0 to 1.</summary>
        public float Power => power;

        public HushStage(Transform root)
        {
            HushLook.Light();
            station = new GameObject("Station"); station.transform.SetParent(root, false);
            var at = station.transform;
            HushLook.Add("Station", at, HushLook.OfStation).Cuttable(1);
            for (int i = 0; i < whole.Length; i++)
            {
                var f = Station.Fixtures[i];
                if (i < Station.Lamps) { whole[i] = HushLook.Add("Lamp", at, f, 0f); broken[i] = HushLook.Add("LampBroken", at, f, 0f); }
                else if (Mathf.Abs(f.x) < 0.1f) whole[i] = HushLook.Add("MachinesLit", at, new Vector3(0f, 0f, Mathf.Sign(f.z) * Station.MachineAt), f.z > 0f ? 180f : 0f);
                else
                {
                    var pane = new Vector3(Mathf.Sign(f.x) * 1.17f, 0f, 0f);
                    whole[i] = HushLook.Add("Pane", at, pane, f.x > 0f ? 90f : -90f); broken[i] = HushLook.Add("PaneBroken", at, pane, f.x > 0f ? 90f : -90f);
                }
                broken[i]?.Show(false);
                int kind = i < Station.Lamps ? 2 : 1;
                whole[i].Cuttable(kind); broken[i]?.Cuttable(kind);
            }
            boards = new HushBoard(at);
            train = new GameObject("Train").transform; train.SetParent(at, false);
            for (int i = 0; i < Cars; i++) { cars[i] = new Car(train); cars[i].Root.localPosition = new Vector3(0f, 0f, (i - (Cars - 1) * 0.5f) * CarLong); }

            ride = new GameObject("Ride"); ride.transform.SetParent(root, false);
            for (int i = -1; i < 2; i++) new Car(ride.transform).Root.localPosition = new Vector3(0f, 0f, i * CarLong);
            for (int i = 0; i < tube.Length; i++) tube[i] = HushLook.Add("Tube", ride.transform).Root;
            ride.SetActive(false);
        }

        /// <summary>Where the middle of the train is, seen along the platform, t seconds before it is here (below 0: since).</summary>
        static float Where(float t, bool stops, out float speed)
        {
            float half = CarLong * Cars * 0.5f + 1f;
            if (!stops)
            {
                speed = (44f + half * 2f) / Rules.Roar;
                return -22f - half - t * speed;
            }
            // Brakes all the way in.
            const float brake = 4.6f, from = 4.2f;
            float k = Mathf.Max(0f, t);
            speed = brake * Mathf.Min(k, from);
            return -(k < from ? 0.5f * brake * k * k : 0.5f * brake * from * from + brake * from * (k - from));
        }

        public void Update(HushState s, Vector4 flash, float dt)
        {
            if (station.activeSelf == s.Riding) { station.SetActive(!s.Riding); ride.SetActive(s.Riding); }
            if (s.Riding) { Rolling(s, flash, dt); return; }

            if (was != s.Broken)
            {
                for (int i = 0; i < whole.Length; i++)
                {
                    bool gone = (s.Broken >> i & 1) != 0, before = was >= 0 && (was >> i & 1) != 0;
                    whole[i].Show(!gone); broken[i]?.Show(gone);
                    if (i < sick.Length && gone && !before) sick[i] = was < 0 ? 0f : 0.5f;
                }
                was = s.Broken;
            }
            for (int i = 0; i < sick.Length; i++)
            {
                bool gone = (s.Broken >> i & 1) != 0;
                if (sick[i] > 0f) sick[i] = Mathf.Max(0f, sick[i] - dt);
                HushLook.Globes[i].w = !gone ? 1f : sick[i] > 0f && Mathf.PerlinNoise(s.Time * 40f, i) > 0.52f ? sick[i] * 1.4f : 0f;
            }

            // A train makes the lamps dip as it goes by.
            float at = Where(s.TrainT, s.Last, out float speed), way = s.TrainSide;
            TrainSpeed = speed; TrainAt = at * way;
            bool here = Mathf.Abs(at) < 60f;
            if (train.gameObject.activeSelf != here) train.gameObject.SetActive(here);
            if (here)
            {
                train.localPosition = new Vector3(s.TrainSide * Track, 0f, TrainAt);
                float open = s.Last ? Bend.Ease(0.5f, 1.4f, -s.TrainT) * (1f - Bend.Ease(1.9f, 2.7f, Rules.TrainSeconds + Rules.BoardingSeconds - s.Clock)) : 0f;
                foreach (var c in cars) c.Open(-s.TrainSide, open);
            }
            float dip = s.Loud && !s.Last ? 0.88f + 0.12f * Mathf.PerlinNoise(s.Time * 17f, 3f) : 1f;
            stationPower = Mathf.Lerp(stationPower, dip, 1f - Mathf.Exp(-20f * dt));
            boards.Update(s);
            HushLook.Shine(new Vector4(stationPower, 0f, 1f, s.Time), new Vector4(s.TrainSide, TrainAt, CarLong * Cars * 0.5f, here ? (speed > 1f ? 1.3f : 0.9f) : 0f), new Vector3(s.TrainSide * Track, 0f, TrainAt), flash);
        }

        void Rolling(HushState s, Vector4 flash, float dt)
        {
            // Pulls out, runs, and brakes for the next stop.
            float speed = 17f * Bend.Ease(-0.5f, 5f, s.RideT) * (1f - 0.75f * Bend.Ease(Rules.TrainSeconds - 6f, Rules.TrainSeconds + 1f, s.RideT));
            tunnel = (tunnel + speed * dt) % 12f;
            for (int i = 0; i < tube.Length; i++) tube[i].localPosition = new Vector3(0f, 0f, (i - 2) * 12f - tunnel);
            float want = s.Dark ? 0f : 1f;
            power = Mathf.MoveTowards(power, want, dt * (s.Dark ? 9f : 3f));
            float shown = power * (power > 0.02f && power < 0.98f ? (Mathf.PerlinNoise(s.Time * 45f, 7f) > 0.45f ? 1f : 0.15f) : 1f) * (0.97f + 0.03f * Mathf.PerlinNoise(s.Time * 13f, 1f));
            // In the dark only the tunnel's own lamps light them up as they go by.
            if (flash.w < 0.05f && power < 0.5f)
            {
                float z = 6f - Mathf.Repeat(tunnel, 6f) * 2f;
                flash = new Vector4(-2.1f, 1.9f, z, 1.5f * (1f - power));
            }
            HushLook.Shine(new Vector4(1f, 1f, shown, s.Time), Vector4.zero, Vector3.zero, flash);
        }

        public void Drop() => boards.Drop();

        // ---------------------------------------------------------------- for the opening film

        Transform second;
        Car[] others;

        /// <summary>
        /// Every lamp whole, and a train or two where the film wants them: x is the side it is on (0: none), y where its middle is.
        /// </summary>
        public void Film(Vector2 one, Vector2 two, float time, bool signs)
        {
            station.SetActive(true); ride.SetActive(false);
            for (int i = 0; i < Station.Lamps; i++) HushLook.Globes[i].w = 1f;
            if (two.x != 0f && second == null)
            {
                second = new GameObject("Second train").transform; second.SetParent(station.transform, false);
                others = new Car[Cars];
                for (int i = 0; i < Cars; i++) { others[i] = new Car(second); others[i].Root.localPosition = new Vector3(0f, 0f, (i - (Cars - 1) * 0.5f) * CarLong); }
            }
            Put(train, cars, one);
            if (second != null) Put(second, others, two);
            boards.Show(signs);
            HushLook.Shine(new Vector4(1f, 0f, 1f, time), new Vector4(one.x, one.y, CarLong * Cars * 0.5f, one.x != 0f ? 1.3f : 0f), new Vector3(one.x * Track, 0f, one.y), Vector4.zero);
        }

        static void Put(Transform whole, Car[] of, Vector2 where)
        {
            whole.gameObject.SetActive(where.x != 0f);
            if (where.x == 0f) return;
            whole.localPosition = new Vector3(where.x * Track, 0f, where.y);
            foreach (var c in of) c.Open(0, 0f);
        }

        /// <summary>The station is the game's again, from the next Update.</summary>
        public void FilmDone()
        {
            if (second != null) Object.Destroy(second.gameObject);
            second = null;
            boards.Show(true);
            was = -1;
        }
    }

    /// <summary>The boards that say when the next train comes. Letters are squares cut from Board.png.</summary>
    public sealed class HushBoard
    {
        const string Letters = " 0123456789:ABCDEFGHIJKLMNOPQRSTUVWXYZ.-"; // the same row as in Art/Hush/textures.py
        /// <summary>Where they hang: Art/Hush/station.py.</summary>
        static readonly Vector2[] At = { new Vector2(-4.9f, -5.1f), new Vector2(4.9f, 5.1f), new Vector2(4.9f, -5.1f), new Vector2(-4.9f, 5.1f), new Vector2(0f, -20.2f), new Vector2(0f, 20.2f) };
        const float High = 3.24f, Off = 0.112f, Wide = 0.105f, Tall = 0.17f;

        readonly Mesh mesh;
        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>(), kinds = new List<Vector2>();
        readonly List<Color> colours = new List<Color>();
        readonly List<int> corners = new List<int>();
        string shown;

        readonly GameObject holder;

        public HushBoard(Transform parent)
        {
            holder = new GameObject("Signs");
            holder.transform.SetParent(parent, false);
            mesh = HushLook.Surface("Boards", holder.transform, "HushSpark");
        }

        public void Drop() => Object.Destroy(mesh);
        public void Show(bool on) { if (holder != null) holder.SetActive(on); }

        public void Update(HushState s)
        {
            int left = Mathf.CeilToInt(s.TrainT);
            string clock = left > 0 ? $"0:{left:00}" : s.Last ? "BOARDING" : "PASSING";
            string one = (s.Last ? "CENTRAL" : "EXPRESS").PadRight(20 - clock.Length) + clock;
            string two = s.TrainT < Rules.Warning && !s.Last ? "STAND BACK - NO STOP" : s.Last ? "ALL STATIONS" : "DOES NOT STOP HERE";
            string all = one + two;
            if (all == shown) return;
            shown = all;
            points.Clear(); normals.Clear(); uv.Clear(); kinds.Clear(); colours.Clear(); corners.Clear();
            bool near = s.TrainT < Rules.Warning;
            foreach (var at in At)
                for (int side = -1; side < 2; side += 2)
                {
                    Write(one, at, side, High + 0.105f, near ? new Color(1f, 0.55f, 0.12f) : new Color(1f, 0.72f, 0.25f));
                    Write(two, at, side, High - 0.105f, new Color(0.85f, 0.6f, 0.25f));
                }
            mesh.Clear();
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetUVs(1, kinds); mesh.SetColors(colours); mesh.SetTriangles(corners, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
        }

        void Write(string text, Vector2 at, int side, float high, Color colour)
        {
            // Read from its own side: on the +z side the words run towards -x.
            Vector3 right = new Vector3(-side, 0f, 0f), start = new Vector3(at.x, high, at.y + side * Off) - right * (Wide * 10f);
            for (int i = 0; i < text.Length && i < 20; i++)
            {
                int n = Letters.IndexOf(text[i]);
                if (n <= 0) continue;
                int b = points.Count;
                float u = n % 8 / 8f, v = 1f - (n / 8 + 1) / 5f;
                for (int k = 0; k < 4; k++)
                {
                    float x = k == 1 || k == 2 ? 1f : 0f, y = k >= 2 ? 1f : 0f;
                    points.Add(start + right * ((i + x) * Wide) + Vector3.up * ((y - 0.5f) * Tall));
                    normals.Add(Vector3.zero); uv.Add(new Vector2(u + x / 8f, v + y / 5f)); kinds.Add(new Vector2(0f, 4f)); colours.Add(colour);
                }
                corners.Add(b); corners.Add(b + 1); corners.Add(b + 2); corners.Add(b); corners.Add(b + 2); corners.Add(b + 3);
            }
        }
    }
}
