using System.Collections.Generic;
using Ships.Sim;
using UnityEngine;

namespace Ships
{
    /// <summary>One ship on screen: its hull with the holes in it, wheel, guns, sail and flag, and the water in its waist.</summary>
    public sealed class ShipBody
    {
        /// <summary>How far the wheel turns from straight to hard over, how far a gun jumps back, and how big one ball's hole is.</summary>
        public const float WheelTurn = 250f, Recoil = 0.46f, HoleSize = 0.23f;
        /// <summary>In how many pulls a gun is hauled back to its port.</summary>
        public const int Hauls = 4;
        /// <summary>The middle of the wheel.</summary>
        public static readonly Vector3 WheelAt = new Vector3(0f, Hull.QuarterDeck + 0.88f, Hull.WheelZ - 0.2f);
        /// <summary>The grating that water wells up through.</summary>
        public static readonly Vector3 Grating = new Vector3(0f, 0f, -1.62f);

        sealed class Cannon { public Transform Carriage, Barrel; }

        public readonly Transform Root;
        public readonly Transform Wheel;
        readonly ShipModel hull, sail, flag;
        readonly Cannon[] guns = new Cannon[4];
        readonly ShipModel[] ropes = new ShipModel[8]; // two to a gun: left and right of whoever stands behind it
        readonly ShipModel[] splinters = new ShipModel[Rules.MostHoles];
        readonly float[] opened = new float[Rules.MostHoles];
        readonly MeshRenderer water, jets;
        readonly Mesh stream;
        readonly List<Vector3> at = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> corners = new List<int>();
        readonly Vector4[] holes = new Vector4[Rules.MostHoles], rips = new Vector4[Rules.MostRips];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly float ownTime;
        float billow = 0.8f;

        static readonly int toShip = Shader.PropertyToID("_ToShip"), fromShip = Shader.PropertyToID("_FromShip"), holeCount = Shader.PropertyToID("_HoleCount"), holeAt = Shader.PropertyToID("_Holes"),
            ripCount = Shader.PropertyToID("_RipCount"), ripAt = Shader.PropertyToID("_Rips"), sailSet = Shader.PropertyToID("_Sail"), flood = Shader.PropertyToID("_Flood"), kind = Shader.PropertyToID("_Kind"), tint = Shader.PropertyToID("_Tint");

        public ShipBody(int player, Transform root)
        {
            Root = new GameObject(Make.PlayerName(player) + "'s ship").transform;
            Root.SetParent(root, false);
            ownTime = player * 3.7f;
            Color color = Make.PlayerColors[player];
            hull = ShipLook.Add("Ship", Root, wet: ShipLook.HullWet, wetPart: "Hull").Tint(color);
            Wheel = ShipLook.Add("Wheel", Root, WheelAt).Root;
            for (int i = 0; i < 4; i++)
            {
                var gun = ShipLook.Add("Cannon", Root, Hull.Guns[i]);
                guns[i] = new Cannon { Carriage = gun.Joint("Carriage"), Barrel = gun.Joint("Barrel") };
            }
            for (int i = 0; i < ropes.Length; i++) ropes[i] = ShipLook.Add("Line", Root);
            // Where these two hang is worked out by their shader, from the ship's own metres.
            sail = ShipLook.Add("Sail", Root).Tint(color);
            flag = ShipLook.Add("Flag", Root).Tint(color);
            for (int i = 0; i < splinters.Length; i++) { splinters[i] = ShipLook.Add("Splinters", Root); splinters[i].Shown = false; }

            water = ShipLook.Surface("Water", Root, Pool(), ShipLook.Plain("Water", "Broadside/ShipWater"));
            stream = new Mesh { name = "Jets" };
            stream.MarkDynamic();
            jets = ShipLook.Surface("Jets", Root, stream, ShipLook.Plain("Jets", "Broadside/ShipWater"));
            jets.sharedMaterial.SetFloat(kind, 1f);
        }

        public void Drop() { Object.Destroy(stream); Object.Destroy(water.GetComponent<MeshFilter>().sharedMesh); }

        static float Smooth(float a, float b, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, v));

        /// <summary>How far a gun stands back from its port, 0 to 1: it jumps as it fires, and is hauled out again while it loads.</summary>
        public static float Back(Gun g)
        {
            if (g.Ready) return 0f;
            float at = g.Load * Hauls, done = Mathf.Floor(at);
            return Mathf.Clamp01((0.96f - g.Kick) * 14f) * (1f - (done + Smooth(0.3f, 0.95f, at - done)) / Hauls);
        }

        /// <summary>How far the hands on the rope have pulled, 0 to 1: they reach forward, then haul.</summary>
        public static float Pull(Gun g)
        {
            float at = Mathf.Repeat(g.Load * Hauls, 1f);
            return at < 0.3f ? 1f - Smooth(0f, 0.25f, at) : Smooth(0.3f, 0.95f, at);
        }

        /// <summary>Where a rope runs through the block beside a gun's port. hand: -1 left, 1 right of whoever stands behind the gun. Art/Broadside/ship.py hangs the blocks there.</summary>
        public static Vector3 Sheave(int gun, float hand)
        {
            float side = Mathf.Sign(Hull.Guns[gun].x), z = Hull.Guns[gun].z - side * hand * 0.65f;
            return new Vector3(side * (Hull.Half(z, 0.9f) - 0.27f), 0.86f, z) + new Vector3(-side * 0.8f, -0.35f, side * hand * 0.18f).normalized * 0.155f;
        }

        /// <summary>The touch hole of a gun that is run out, in the ship's own metres.</summary>
        public Vector3 Vent(int gun, float swing) => Hull.GunAt(gun, swing) + Quaternion.Inverse(Root.rotation) * (guns[gun].Barrel.rotation * new Vector3(0f, 0.15f, -0.36f));

        /// <summary>Lays a rope, which is a metre long as it was made, from one spot to another.</summary>
        public static void Stretch(ShipModel rope, Vector3 from, Vector3 to)
        {
            var way = to - from;
            if (way.sqrMagnitude < 1e-6f) return;
            rope.Root.localPosition = from;
            rope.Root.localRotation = Quaternion.LookRotation(way);
            rope.Root.localScale = new Vector3(1f, 1f, way.magnitude);
        }

        public void Update(Ship s, Berth lie, float dt)
        {
            Root.SetPositionAndRotation(lie.At, ShipLook.Turn(lie));
            Matrix4x4 into = ShipLook.In(lie), out_ = ShipLook.Out(lie);
            Wheel.localRotation = Quaternion.Euler(0f, 0f, -s.Rudder * WheelTurn);

            for (int i = 0; i < 4; i++)
            {
                var g = s.Guns[i];
                float yaw = Hull.Abeam(i) + g.Swing;
                var turn = Quaternion.Euler(0f, yaw, 0f);
                var hung = Hull.GunAt(i, g.Swing) + turn * new Vector3(0f, 0f, -Recoil * Back(g));
                var back = hung - Hull.Guns[i];
                guns[i].Carriage.localPosition = back;
                guns[i].Carriage.localRotation = turn;
                guns[i].Barrel.localPosition = back;
                // The barrel holds its aim against the horizon while the ship rolls under it.
                guns[i].Barrel.rotation = Quaternion.LookRotation(Geo.Way(s.Yaw + yaw, g.Up), lie.Up);
                for (int k = 0; k < 2; k++) Stretch(ropes[i * 2 + k], hung + turn * new Vector3(k == 0 ? -0.25f : 0.25f, -0.45f, -0.3f), Sheave(i, k == 0 ? -1f : 1f));
            }

            for (int i = 0; i < splinters.Length; i++)
            {
                bool there = i < s.HoleCount;
                if (!there) { splinters[i].Shown = false; opened[i] = 0f; continue; }
                var h = s.Holes[i];
                float size = HoleSize * Mathf.Sqrt(h.Size);
                opened[i] = Mathf.Lerp(opened[i], size, 1f - Mathf.Exp(-25f * dt));
                if (dt <= 0f) opened[i] = size;
                holes[i] = new Vector4(h.X, h.Y, h.Z, opened[i]);
                var out2 = Outward(h);
                splinters[i].Shown = true;
                splinters[i].Root.localPosition = new Vector3(h.X, h.Y, h.Z) - out2 * (Hull.Skin * 0.5f);
                splinters[i].Root.localRotation = Quaternion.LookRotation(out2, Vector3.up);
                splinters[i].Root.localScale = new Vector3(2f * opened[i], 2f * opened[i], 0.7f);
            }
            foreach (var r in hull.Renderers)
            {
                r.GetPropertyBlock(block);
                block.SetMatrix(toShip, into);
                block.SetFloat(holeCount, s.HoleCount);
                block.SetVectorArray(holeAt, holes);
                r.SetPropertyBlock(block);
            }

            for (int i = 0; i < rips.Length; i++) rips[i] = i < s.RipCount ? new Vector4(s.Rips[i].x, s.Rips[i].y) : Vector4.zero;
            float gust = 0.9f + 0.1f * Mathf.Sin(Time.time * 0.8f + ownTime);
            billow = Mathf.Lerp(billow, s.Afloat ? gust * (1f - 0.09f * s.RipCount) : 0.15f, 1f - Mathf.Exp(-1.5f * dt));
            Hang(sail, out_, new Vector4(s.Sail, billow, 0f, ownTime), s.RipCount, new Bounds(lie.Out(new Vector3(0f, 5.5f, 2f)), Vector3.one * 16f));
            Hang(flag, out_, new Vector4(1f, 1f, 1f, ownTime), 0, new Bounds(lie.Out(new Vector3(0f, 4f, -8.5f)), Vector3.one * 5f));

            float deep = s.Flood * Hull.FullDepth;
            bool wet = deep > 0.004f && s.Sinking < 0.6f;
            if (water.enabled != wet) water.enabled = wet;
            if (wet)
            {
                water.GetPropertyBlock(block);
                block.SetMatrix(fromShip, out_);
                block.SetMatrix(toShip, into);
                block.SetVector(flood, new Vector4(deep, 0.012f + 0.035f * Mathf.Clamp01(s.Flood * 2f), 0f, 0f));
                water.SetPropertyBlock(block);
            }
            Jets(s, out_, deep);
        }

        public static Vector3 Outward(Hole h) => h.Side == 0f ? Vector3.back : new Vector3(h.Side, 0f, 0f);

        void Hang(ShipModel m, Matrix4x4 out_, Vector4 set, int ripped, Bounds bounds)
        {
            foreach (var r in m.Renderers)
            {
                r.bounds = bounds; // the model itself lies flat somewhere else
                r.GetPropertyBlock(block);
                block.SetMatrix(fromShip, out_);
                block.SetVector(sailSet, set);
                block.SetFloat(ripCount, ripped);
                block.SetVectorArray(ripAt, rips);
                r.SetPropertyBlock(block);
            }
        }

        /// <summary>The sea coming in: an arc of water through every hole that isn't covered from the inside yet.</summary>
        void Jets(Ship s, Matrix4x4 out_, float deep)
        {
            at.Clear(); normals.Clear(); uvs.Clear(); colors.Clear(); corners.Clear();
            for (int i = 0; i < s.HoleCount && s.Sinking <= 0f; i++)
            {
                var h = s.Holes[i];
                bool open = h.Side != 0f && h.Z > Hull.WaistAft + 0.15f && h.Z < Hull.WaistFore - 0.15f && h.Y > deep - 0.05f;
                if (open) Jet(new Vector3(h.X - h.Side * 0.05f, h.Y, h.Z), -h.Side, h.Flow, opened[i], deep, i);
            }
            bool any = corners.Count > 0;
            if (jets.enabled != any) jets.enabled = any;
            if (!any) return;
            stream.Clear();
            stream.SetVertices(at); stream.SetNormals(normals); stream.SetUVs(0, uvs); stream.SetColors(colors); stream.SetTriangles(corners, 0, false);
            stream.bounds = new Bounds(Vector3.up, Vector3.one * 12f);
            jets.GetPropertyBlock(block);
            block.SetMatrix(fromShip, out_);
            jets.SetPropertyBlock(block);
        }

        const int Along = 9, Round = 7;
        void Jet(Vector3 from, float inwards, float flow, float size, float deep, int seed)
        {
            // Comes and goes with the waves outside; the more it is under water, the further it reaches.
            float t = Time.time * 2.3f + seed * 1.9f, strong = Mathf.Clamp01(flow * (0.82f + 0.28f * Mathf.Sin(t) + 0.14f * Mathf.Sin(t * 2.7f)));
            if (strong < 0.05f) return;
            float reach = 0.35f + 1.35f * strong, fall = Mathf.Max(0.02f, from.y - deep), long_ = Mathf.Sqrt(2f * fall / 9.8f), wide = size * (0.38f + 0.5f * strong);
            int first = at.Count;
            for (int k = 0; k < Along; k++)
            {
                float u = k / (Along - 1f), time = u * long_;
                var p = from + new Vector3(inwards * reach * (time + 0.05f * u), -4.9f * time * time, 0.07f * Mathf.Sin(t * 1.3f + u * 5f) * u);
                var way = new Vector3(inwards * reach, -9.8f * time, 0f).normalized;
                Vector3 side = Vector3.forward, up = Vector3.Cross(way, side);
                float r = wide * (0.95f - 0.35f * u + 0.5f * u * u);
                for (int j = 0; j <= Round; j++)
                {
                    float a = j * Mathf.PI * 2f / Round, wobble = 1f + 0.16f * Mathf.Sin(a * 3f + t * 5f - u * 9f);
                    var n = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    at.Add(p + n * (r * wobble));
                    normals.Add(n);
                    uvs.Add(new Vector2(j / (float)Round * 2f, u * (reach + fall) * 1.4f));
                    colors.Add(new Color(1f, 1f, 1f, Mathf.Min(1f, strong * 1.5f) * (1f - 0.3f * u)));
                    if (k == 0 || j == 0) continue;
                    int b = first + k * (Round + 1) + j, c = b - Round - 1;
                    corners.Add(c - 1); corners.Add(b - 1); corners.Add(c);
                    corners.Add(c); corners.Add(b - 1); corners.Add(b);
                }
            }
        }

        /// <summary>A flat grid over the waist. Its shader lifts it to the water's height and cuts it off at the ship's sides.</summary>
        static Mesh Pool()
        {
            const int across = 18, down = 26;
            var p = new Vector3[(across + 1) * (down + 1)];
            var tri = new int[across * down * 6];
            for (int j = 0, k = 0; j <= down; j++)
                for (int i = 0; i <= across; i++)
                {
                    p[j * (across + 1) + i] = new Vector3(Mathf.Lerp(-Hull.Beam, Hull.Beam, i / (float)across), 0f, Mathf.Lerp(Hull.WaistAft, Hull.WaistFore, j / (float)down));
                    if (i == across || j == down) continue;
                    int a = j * (across + 1) + i, b = a + across + 1;
                    tri[k++] = a; tri[k++] = b; tri[k++] = a + 1;
                    tri[k++] = a + 1; tri[k++] = b; tri[k++] = b + 1;
                }
            var m = new Mesh { name = "Pool", vertices = p, triangles = tri };
            m.bounds = new Bounds(Vector3.up * 0.5f, Vector3.one * 9f);
            return m;
        }
    }
}
