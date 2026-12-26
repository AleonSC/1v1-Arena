using System.Collections.Generic;
using Gap.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gap
{
    /// <summary>
    /// Everything that was there before anybody came: the land from GapLand, sun and sky, the outhouse, the supply plane, and a
    /// vulture that has seen this before.
    /// </summary>
    public sealed class GapAir
    {
        static readonly Vector3 sunAngles = new Vector3(42f, 60f, 0f); // from behind and to the left, so shadows fall along the canyon
        public static Vector3 ToSun => Quaternion.Euler(sunAngles) * Vector3.back;
        const float PlaneSpeed = 27f, PlaneHigh = Rules.DropHigh + 1.6f, PlaneSeen = 4.5f;

        readonly Transform root;
        readonly Mesh sky;
        readonly List<Mesh> made = new List<Mesh>();
        Transform land, house, door, plane, propeller, vulture, left, right;
        MeshRenderer vacant, occupied;
        int seed;
        float shut, slam = 9f;

        /// <summary>The canyon that is being shown: null until its number is known.</summary>
        public Canyon Canyon { get; private set; }
        /// <summary>Where the broken-down car's engine is.</summary>
        public Vector3 Engine { get; private set; }
        public Vector3 Plane => plane != null ? plane.position : Vector3.up * 99f;
        /// <summary>How close the plane is to dropping something, or how long ago it did: seconds, below 0 before.</summary>
        public float PlaneAt { get; private set; } = 99f;
        public Vector3 Vulture => vulture != null ? vulture.position : Vector3.up * 30f;

        public GapAir(Transform root)
        {
            this.root = root;
            Make.Atmosphere(new Color(0.42f, 0.46f, 0.5f), new Color(0.5f, 0.42f, 0.35f), new Color(0.32f, 0.22f, 0.15f), Color.black, 0f);
            var sun = Make.Sun(root, Color.white, 1f, sunAngles); // only for its shadows
            sun.shadowStrength = 1f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.35f;
            GapLook.Light("Sky", root, sky = Ball(), "GapSky");
        }

        public void Drop() { Object.Destroy(sky); foreach (var m in made) Object.Destroy(m); }

        /// <summary>A ball round the viewer, seen from inside.</summary>
        static Mesh Ball()
        {
            const int Round = 24, High = 14;
            var at = new List<Vector3>();
            var corners = new List<int>();
            for (int y = 0; y <= High; y++)
                for (int x = 0; x <= Round; x++)
                {
                    at.Add(Geo.Way(x * 360f / Round, -90f + y * 180f / High));
                    if (y == High || x == Round) continue;
                    int i = y * (Round + 1) + x;
                    corners.AddRange(new[] { i, i + 1, i + Round + 1, i + 1, i + Round + 2, i + Round + 1 });
                }
            var m = new Mesh { name = "Sky" };
            m.SetVertices(at);
            m.SetTriangles(corners, 0);
            return m;
        }

        // ---------------------------------------------------------------- building it

        void Build(int number)
        {
            seed = number;
            Canyon = new Canyon(number);
            if (land != null) { foreach (var m in made) Object.Destroy(m); made.Clear(); Object.Destroy(land.gameObject); }
            land = new GameObject("Land").transform;
            land.SetParent(root, false);

            var all = new GapLand(Canyon);
            foreach (var p in all.Patches)
            {
                var mesh = new Mesh { name = p.Name };
                mesh.SetVertices(p.At);
                mesh.SetNormals(new List<Vector3>(p.Normals));
                mesh.SetUVs(1, p.Made);
                mesh.SetColors(p.Look.ConvertAll(c => new Color(c.x, c.y, c.z, c.w)));
                mesh.SetTriangles(p.Corners, 0);
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                made.Add(mesh);
                var r = GapLook.Surface(p.Name, land, mesh, "GapSolid");
                r.shadowCastingMode = p.Shades ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
            }
            foreach (var p in all.Props)
            {
                var spot = new GameObject(p.Name).transform;
                spot.SetParent(land, false);
                spot.localPosition = p.At;
                spot.localRotation = Geo.Facing(p.Yaw);
                spot.localScale = Vector3.one * p.Size;
                GapLook.Paint(GapLook.Copy("Scenery", p.Name, spot), new Color(p.Tint.x, p.Tint.y, p.Tint.z), 0f, Color.white, 0f);
                if (p.Name == "Car") Engine = spot.TransformPoint(new Vector3(0f, 1.0f, 1.7f));
            }

            house = new GameObject("Outhouse").transform;
            house.SetParent(land, false);
            house.localPosition = Geo.Flat(Canyon.House);
            house.localRotation = Geo.Facing(180f);
            GapLook.Copy("Outhouse", "House", house);
            door = GapLook.Joint("Outhouse", "Door", house);
            vacant = GapLook.Copy("Outhouse", "Vacant", door);
            occupied = GapLook.Copy("Outhouse", "Occupied", door);

            plane = new GameObject("Plane").transform;
            plane.SetParent(land, false);
            GapLook.Copy("Scenery", "Plane", plane);
            propeller = GapLook.Joint("Scenery", "Propeller", plane);

            vulture = new GameObject("Vulture").transform;
            vulture.SetParent(land, false);
            vulture.localScale = Vector3.one * 1.3f;
            GapLook.Copy("Scenery", "Vulture", vulture);
            left = GapLook.Joint("Scenery", "WingL", vulture);
            right = GapLook.Joint("Scenery", "WingR", vulture);
        }

        public void Slam() => slam = 0f;

        // ---------------------------------------------------------------- every frame

        public void Update(GapState s, float dt)
        {
            if (s.Seed != seed) Build(s.Seed);
            var sun = ToSun;
            Shader.SetGlobalVector(sunId, new Vector4(sun.x, sun.y, sun.z, s.Time));

            // The door stands open until somebody is behind it.
            bool taken = s.Men[0].Relieved || s.Men[1].Relieved;
            shut = Mathf.MoveTowards(shut, taken ? 1f : 0f, dt / 0.16f);
            slam += dt;
            float ring = Mathf.Exp(-slam * 5f), creak = 3f * Mathf.Sin(s.Time * 0.7f) + 1.5f * Mathf.Sin(s.Time * 1.9f);
            door.localRotation = Geo.Turn(Vector3.up, Mathf.Lerp(-104f + creak, 0f, shut * shut));
            house.localRotation = Geo.Facing(180f) * Geo.Turn(Vector3.forward, 2.4f * ring * Mathf.Sin(slam * 38f)) * Geo.Turn(Vector3.right, 1.6f * ring * Mathf.Sin(slam * 31f + 1f));
            vacant.enabled = !taken;
            occupied.enabled = taken;

            // It crosses the rim just as the next delivery starts to fall.
            float since = s.Drops > 0 ? Rules.DropEvery - s.Plane : 99f;
            PlaneAt = !s.Going ? PlaneAt + dt : s.Plane < since ? -s.Plane : since;
            bool near = Mathf.Abs(PlaneAt) < PlaneSeen;
            if (plane.gameObject.activeSelf != near) plane.gameObject.SetActive(near);
            float way = s.Drops % 2 == 0 ^ PlaneAt > 0f ? 1f : -1f;
            plane.localPosition = new Vector3(way * PlaneAt * PlaneSpeed, PlaneHigh + 0.22f * PlaneAt * PlaneAt + 0.3f * Mathf.Sin(s.Time * 1.7f), -5.4f);
            plane.localRotation = Geo.Facing(90f * way, 0.95f * PlaneAt) * Geo.Turn(Vector3.forward, 5f * Mathf.Sin(s.Time * 1.3f));
            propeller.localRotation = Quaternion.Euler(0f, 0f, s.Time * 1900f % 360f);

            float a = s.Time * 0.21f, wide = 13f + 4f * Mathf.Sin(a * 0.43f);
            vulture.localPosition = new Vector3(Mathf.Sin(a) * wide * 1.3f, 14f + 1.8f * Mathf.Sin(a * 1.3f), Canyon.Width * 0.6f + Mathf.Cos(a) * wide);
            vulture.localRotation = GapPose.Aim(new Vector3(Mathf.Cos(a) * 1.3f, 0.05f * Mathf.Cos(a * 1.3f), -Mathf.Sin(a)), Vector3.up) * Geo.Turn(Vector3.forward, -17f);
            float beat = Mathf.Clamp01(Mathf.Sin(s.Time * 0.33f) * 4f - 2.8f), wing = 9f + 2f * Mathf.Sin(s.Time * 1.1f) + 26f * beat * Mathf.Sin(s.Time * 7f);
            left.localRotation = Geo.Turn(Vector3.forward, -wing);
            right.localRotation = Geo.Turn(Vector3.forward, wing);
        }

        static readonly int sunId = Shader.PropertyToID("_GapSun");
    }
}
