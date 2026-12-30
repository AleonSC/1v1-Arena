using TrafficStop.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrafficStop
{
    /// <summary>
    /// The light: the moon, the officer's torch, the headlights behind, the strobes on the roof, the little lamps in the car and
    /// whoever drives by. The first three are Unity lights, for their shadows; the rest is handed to the shaders. What counts everywhere
    /// is how much red, blue or plain light there is: see Cause.cginc.
    /// </summary>
    public sealed class CauseNight
    {
        /// <summary>Where the moon shines from: the same way as the disc in Cause.cginc, but higher, or shadows would never end.</summary>
        public static readonly Vector3 MoonAt = new Vector3(0.1703f, 0.5736f, 0.8012f);

        const int Lamps = 12;
        /// <summary>As wide as the officer can see, so the driver can tell from the light what's safe.</summary>
        const float TorchWide = Rules.Cone * 2f - 2f;
        const float TorchFar = 13f, HeadsWide = 58f, HeadsFar = 34f;
        static readonly int lampId = Shader.PropertyToID("_CauseLamp"), lookId = Shader.PropertyToID("_CauseLampLook"), wayId = Shader.PropertyToID("_CauseLampWay"), moonId = Shader.PropertyToID("_CauseMoon"),
            spotId = Shader.PropertyToID("_CauseSpot"), spotWayId = Shader.PropertyToID("_CauseSpotWay"), spotLookId = Shader.PropertyToID("_CauseSpotLook"),
            strobeId = Shader.PropertyToID("_CauseStrobe"), carId = Shader.PropertyToID("_CauseCar"), colorId = Shader.PropertyToID("_Color"), shapeId = Shader.PropertyToID("_Shape");
        static readonly Vector4 allRound = new Vector4(0f, 0f, 1f, -2f);
        static readonly Color red = new Color(1f, 0.416f, 0.345f), blue = new Color(0.435f, 0.612f, 1f), warm = new Color(1f, 0.761f, 0.102f), beamColor = new Color(0.30f, 0.26f, 0.14f);

        /// <summary>A lamp that shines at whoever looks: a flat star.</summary>
        sealed class Star { public MeshRenderer Look; public Vector3 At, Way; public Color Color; public float Size; public int Points; }

        readonly Vector4[] lamp = new Vector4[Lamps], look = new Vector4[Lamps], way = new Vector4[Lamps], spot = new Vector4[2], spotWay = new Vector4[2];
        readonly Light sky, torch, heads;
        readonly MeshRenderer torchCone;
        readonly MeshRenderer[] headCones = new MeshRenderer[2];
        readonly Transform ball;
        readonly Star[] stars = new Star[6]; // the strobes, the cruiser's headlights, whoever comes by, the torch
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Mesh cone, sphere, quad;
        Vector3 torchFrom, torchTo = Vector3.forward, headAt;
        float beams, shining, dome = 1f, coming, beat = -1f;
        int early = 8; // frames in which everything is on already, out of sight: getting it ready takes a moment, and nobody should wait for that when the cruiser pulls up

        /// <summary>How bright red and blue are at this moment.</summary>
        public float Red { get; private set; }
        public float Blue { get; private set; }

        public CauseNight(Transform root)
        {
            Make.Atmosphere(new Color(0.30f, 0.33f, 0.50f), new Color(0.24f, 0.27f, 0.42f), new Color(0.16f, 0.18f, 0.30f), Color.black, 0f); // for dust and smoke

            sky = Make.Sun(root, Color.white, 1f, Quaternion.LookRotation(-MoonAt).eulerAngles);
            sky.name = "Moon";
            sky.shadowStrength = 1f; sky.shadowBias = 0.03f; sky.shadowNormalBias = 0.3f;
            torch = Make.Spot(root, Vector3.zero, Color.white, TorchFar, TorchWide, 1f);
            heads = Make.Spot(root, Vector3.zero, Color.white, HeadsFar, HeadsWide, 1f);
            foreach (var l in new[] { torch, heads }) { l.shadowStrength = 1f; l.shadowBias = 0.02f; l.shadowNormalBias = 0.12f; l.shadowNearPlane = 0.16f; l.renderMode = LightRenderMode.ForcePixel; l.cullingMask = ~0; }

            cone = Cone(); sphere = Ball(); quad = Quad();
            torchCone = CauseLook.Surface("Torchlight", root, cone, CauseLook.Get("CauseCone"));
            for (int i = 0; i < 2; i++) headCones[i] = CauseLook.Surface("Headlight", root, cone, CauseLook.Get("CauseCone"));
            for (int i = 0; i < stars.Length; i++) stars[i] = new Star { Look = CauseLook.Surface("Star", root, quad, CauseLook.Get("CauseFlare")), Color = i == 0 ? red : i == 1 ? blue : warm, Points = i < 2 ? 8 : 12 };
            ball = CauseLook.Surface("Sky", root, sphere, CauseLook.Get("CauseSky")).transform;
            for (int i = 0; i < Lamps; i++) way[i] = allRound;
        }

        public void Drop() { Object.Destroy(cone); Object.Destroy(sphere); Object.Destroy(quad); }

        /// <summary>How much red, blue and light to see by a lamp gives. kind: 0 shines everywhere, 1 outdoors and in through the windows, 2 in the car and a little out of it.</summary>
        static Vector4 Look(float red, float blue, float light, float kind = 0f) => new Vector4(red, blue, light, kind);
        static Vector4 At(Vector3 p, float reach) => new Vector4(p.x, p.y, p.z, reach);

        /// <summary>
        /// A strobe: one long swell, then nothing while the other has its turn. Real ones flicker, but these fill half the screen at
        /// once, and that must never happen more than three times a second.
        /// </summary>
        static float Flash(float t) { t = Mathf.Repeat(t, 1f); return Mathf.SmoothStep(0f, 1f, t / 0.16f) * Mathf.SmoothStep(0f, 1f, (0.52f - t) / 0.18f); }

        /// <summary>cruiser: where it is now. torchAt, torchWay: the officer's torch, and whether it's lit.</summary>
        public void Update(CauseState s, CauseWagon wagon, CauseRoad road, Vector3 cruiser, Vector3 torchAt, Vector3 torchWay, bool lit, float over, float dt)
        {
            float t = s.Time;
            Vector3 car = wagon.At;
            Shader.SetGlobalVector(moonId, new Vector4(MoonAt.x, MoonAt.y, MoonAt.z, t));
            Shader.SetGlobalVector(carId, car);

            coming = Mathf.MoveTowards(coming, s.Phase == Phase.Hide ? 0f : 1f, dt <= 0f ? 1f : dt * 3f);
            beat = beat < 0f ? t * 0.8f : beat + dt * (s.Trouble == Nuisance.Siren || s.Coming == Nuisance.Siren ? 1.3f : 0.8f);
            Red = coming * Flash(beat); Blue = coming * Flash(beat + 0.5f);
            // The light in the roof: on while the driver gets things ready, and once more when it gets serious.
            dome = Mathf.MoveTowards(dome, s.Phase == Phase.Stop ? 0.26f : wagon.Open(Car.Dome) > 0.5f ? 0.8f : 1f, dt * 2f);
            Shader.SetGlobalVector(strobeId, new Vector4(Red, Blue, 1f, dome));

            lamp[0] = At(car + new Vector3(0f, 1.40f, 0.14f), 2.6f); look[0] = Look(0f, 0f, 1.7f * dome, 2f);
            lamp[1] = At(car + new Vector3(-0.30f, 1.02f, 0.66f), 1.15f); look[1] = Look(0f, 0f, 0.5f, 2f);
            lamp[2] = At(cruiser + new Vector3(-0.42f, 1.62f, 0.05f), 30f); look[2] = Look(75f * Red, 0f, 0f, 1f);
            lamp[3] = At(cruiser + new Vector3(0.42f, 1.62f, 0.05f), 30f); look[3] = Look(0f, 75f * Blue, 0f, 1f);
            lamp[4] = At(car + wagon.Turn * new Vector3(0f, 0.68f, 2.35f), 26f); look[4] = Look(0f, 0f, 1f, 1f);
            var ahead = wagon.Turn * new Vector3(0f, -0.10f, 0.995f); way[4] = new Vector4(ahead.x, ahead.y, ahead.z, 0.88f);
            lamp[5] = At(car + new Vector3(0f, 0.72f, -2.72f), 5f); look[5] = Look(s.Outcome == 2 && over > 0.9f ? 0.7f : 1.3f, 0f, 0f, 1f);
            // Where the torch hits, it lights up the rest a little.
            var hit = torchAt + torchWay * Reach(torchAt - car, torchWay);
            lamp[6] = At(hit - torchWay * 0.10f + Vector3.up * 0.05f, 2.4f);
            shining = Mathf.MoveTowards(shining, lit ? 1f : 0f, dt * 12f);
            look[6] = Look(0f, 0f, 0.5f * shining);
            lamp[7] = At(cruiser + new Vector3(-1.32f, 1.24f, 0.25f), 2.2f); look[7] = Look(0f, s.Phase == Phase.Hide ? 0f : 0.8f, 0f, 1f);
            lamp[8] = At(road.By, 30f); look[8] = Look(0f, 0f, 1.1f * road.BySize, 1f);
            way[8] = new Vector4(0.02f, -0.08f, 0.99f * road.ByWay, 0.80f);
            lamp[9] = At(road.TruckComes ? road.TruckAt + new Vector3(1.3f, 1.4f, 0f) : road.By + new Vector3(0f, 0.2f, -4.4f * road.ByWay), road.TruckComes ? 12f : 5f);
            look[9] = road.TruckComes ? Look(0f, 0f, 4f, 1f) : Look(1.5f * road.BySize, 0f, 0f, 1f);
            // Caught: the last picture gets a light of its own, from where the camera goes.
            lamp[10] = At(new Vector3(s.Officer.At.x < 0f ? -2.2f : 2.2f, 2.1f, 3.6f), 9f);
            look[10] = Look(0f, 0f, s.Outcome == 1 ? 9f * Mathf.SmoothStep(0f, 1f, over / 0.5f) : 0f);
            look[11] = Vector4.zero;
            Shader.SetGlobalVectorArray(lampId, lamp); Shader.SetGlobalVectorArray(lookId, look); Shader.SetGlobalVectorArray(wayId, way);

            // These two Unity knows about as well; how much light they give is up to the shaders.
            torchFrom = torchAt; torchTo = torchWay;
            torch.enabled = shining > 0.01f;
            torch.transform.SetPositionAndRotation(torchAt, Quaternion.LookRotation(torchWay));
            bool rig = s.Phase == Phase.Hide, ready = rig && early > 0;
            if (early > 0) early--;
            heads.enabled = !rig || ready;
            var nose = cruiser + new Vector3(0f, 0.72f, 2.62f);
            heads.transform.SetPositionAndRotation(nose, Quaternion.Euler(2.2f, 0f, 0f));
            spot[0] = At(torchAt, TorchFar); spotWay[0] = Way(torchWay, TorchWide);
            spot[1] = At(nose, HeadsFar); spotWay[1] = Way(heads.transform.forward, HeadsWide);
            Shader.SetGlobalVectorArray(spotId, spot); Shader.SetGlobalVectorArray(spotWayId, spotWay);
            Shader.SetGlobalVector(spotLookId, new Vector4(1.35f * shining, rig ? 0f : 0.95f, 0f, 0f));

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f, on = i == 0 ? Red : Blue;
                Set(stars[i], cruiser + new Vector3(0.38f * side, 1.62f, 0.05f), Vector3.zero, on > 0.04f ? 0.22f + 0.62f * on : 0f);
                Set(stars[2 + i], nose + new Vector3(0.62f * side, 0f, 0f), Vector3.forward, rig ? 0f : 0.55f);
            }
            headAt = nose; beams = ready ? 0.004f : rig ? 0f : 0.42f;
            Set(stars[4], road.By, Vector3.forward * road.ByWay, 1.5f * road.BySize);
            Set(stars[5], torchAt, torchWay, 0.34f * shining);
            if (ready) foreach (var star in stars) Set(star, new Vector3(0f, -3f, 10f), Vector3.zero, 0.2f); // under the road
        }

        static Vector4 Way(Vector3 to, float wide) => new Vector4(to.x, to.y, to.z, Mathf.Cos((wide * 0.5f - 0.6f) * Mathf.Deg2Rad));

        static void Set(Star star, Vector3 at, Vector3 to, float size) { star.At = at; star.Way = to; star.Size = size; }

        /// <summary>About how far a torch shines before there's something: the car's far side, or the ground.</summary>
        static float Reach(Vector3 from, Vector3 to)
        {
            float far = 4f;
            if (to.y < -0.02f) far = Mathf.Min(far, (from.y - (Mathf.Abs(from.x) < 1.7f ? 0.45f : 0.02f)) / -to.y);
            if (Mathf.Abs(from.z) < 2.4f && Mathf.Abs(to.x) > 0.05f) { float side = (0.78f * Mathf.Sign(to.x) - from.x) / to.x; if (side > 0f) far = Mathf.Min(far, side); }
            return Mathf.Max(0.3f, far);
        }

        void Shine(MeshRenderer r, Vector3 tip, Vector3 to, float slope, float far, float strength, float starts)
        {
            r.enabled = strength > 0.0003f;
            if (!r.enabled) return;
            r.transform.SetPositionAndRotation(tip, CausePose.Aim(to, Vector3.up));
            r.transform.localScale = new Vector3(slope * far * 1.04f, slope * far * 1.04f, far);
            block.Clear();
            block.SetVector(colorId, new Vector4(beamColor.r, beamColor.g, beamColor.b, strength));
            block.SetVector(shapeId, new Vector4(slope, far, 0.42f, starts));
            r.SetPropertyBlock(block);
        }

        /// <summary>Just before a camera draws. own: it looks out of the eyes of whoever holds the torch, who only sees the first bit of its beam.</summary>
        public void Seen(Vector3 eye, bool own)
        {
            ball.position = eye;
            Shine(torchCone, torchFrom - torchTo * 0.08f, torchTo, Mathf.Tan((TorchWide * 0.5f - 1.5f) * Mathf.Deg2Rad), own ? 1.5f : 5f, (own ? 0.55f : 1f) * shining, 0.10f);
            for (int i = 0; i < 2; i++)
            {
                // From behind, or right in front, a beam is no more than an odd shape in the air. (While it's only getting ready, it has to be drawn all the same.)
                var tip = headAt + new Vector3(i == 0 ? -0.62f : 0.62f, 0f, 0.02f); var to = Quaternion.Euler(3f, i == 0 ? -1.5f : 1.5f, 0f) * Vector3.forward;
                Shine(headCones[i], tip, to, 0.24f, 9f, beams * (beams < 0.01f ? 1f : Mathf.Clamp01((0.93f - Mathf.Abs(Vector3.Dot((eye - tip).normalized, to))) * 5f)), 0.10f);
            }
            for (int i = 0; i < stars.Length; i++)
            {
                var star = stars[i];
                // A headlight only dazzles who is in front of it.
                float size = star.Size * (star.Way == Vector3.zero ? 1f : Mathf.Clamp01((Vector3.Dot((eye - star.At).normalized, star.Way) - 0.30f) * 1.8f));
                if (i == 5 && own) size = 0f;
                size = Mathf.Min(size, 0.13f * (eye - star.At).magnitude); // right beside it there would be nothing else
                star.Look.enabled = size > 0.03f;
                if (size <= 0.03f) continue;
                star.Look.transform.position = star.At;
                block.Clear();
                block.SetVector(colorId, new Vector4(star.Color.r, star.Color.g, star.Color.b, 1f));
                block.SetVector(shapeId, new Vector4(size, star.Points, 0.2f, i < 2 ? 0.34f : 0.55f));
                star.Look.SetPropertyBlock(block);
            }
        }

        /// <summary>For the stars; the shader says how big they are.</summary>
        static Mesh Quad() => new Mesh
        {
            name = "Star", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) }, triangles = new[] { 0, 2, 1, 1, 2, 3 },
            bounds = new Bounds(Vector3.zero, Vector3.one * 4f),
        };

        /// <summary>From its tip at the middle, one metre along z, and as wide.</summary>
        static Mesh Cone()
        {
            const int n = 40;
            var at = new Vector3[n + 2];
            var corners = new int[n * 6];
            at[n] = Vector3.zero; at[n + 1] = Vector3.forward;
            for (int i = 0; i < n; i++)
            {
                float a = 2f * Mathf.PI * i / n;
                at[i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 1f);
                int k = (i + 1) % n, c = i * 6;
                corners[c] = n; corners[c + 1] = k; corners[c + 2] = i;
                corners[c + 3] = n + 1; corners[c + 4] = i; corners[c + 5] = k;
            }
            return new Mesh { name = "Cone", vertices = at, triangles = corners, bounds = new Bounds(Vector3.forward * 0.5f, new Vector3(2f, 2f, 1f)) };
        }

        /// <summary>Seen from inside.</summary>
        static Mesh Ball()
        {
            const int around = 32, high = 16;
            var at = new Vector3[(around + 1) * (high + 1)];
            var corners = new int[around * high * 6];
            for (int y = 0, i = 0; y <= high; y++)
                for (int x = 0; x <= around; x++, i++)
                {
                    float a = 2f * Mathf.PI * x / around, b = Mathf.PI * (y / (float)high - 0.5f);
                    at[i] = new Vector3(Mathf.Cos(b) * Mathf.Cos(a), Mathf.Sin(b), Mathf.Cos(b) * Mathf.Sin(a));
                }
            for (int y = 0, c = 0; y < high; y++)
                for (int x = 0; x < around; x++, c += 6)
                {
                    int i = y * (around + 1) + x;
                    corners[c] = i; corners[c + 1] = i + 1; corners[c + 2] = i + around + 1; corners[c + 3] = i + 1; corners[c + 4] = i + around + 2; corners[c + 5] = i + around + 1;
                }
            return new Mesh { name = "Sky", vertices = at, triangles = corners, bounds = new Bounds(Vector3.zero, Vector3.one * 900f) };
        }
    }
}
