using TrafficStop.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrafficStop
{
    /// <summary>
    /// The light: the moon, the officer's torch, the headlights behind, the strobes on the roof, the little lamps in the car and
    /// whoever drives by. The first three are Unity lights, for their shadows; the rest is handed to the shaders (see Cause.cginc).
    /// </summary>
    public sealed class CauseNight
    {
        /// <summary>Where the moon stands, the same as in Cause.cginc.</summary>
        public static readonly Vector3 MoonAt = new Vector3(0.6124f, 0.5f, 0.6124f);

        const int Lamps = 12;
        static readonly int lampId = Shader.PropertyToID("_CauseLamp"), lookId = Shader.PropertyToID("_CauseLampLook"), wayId = Shader.PropertyToID("_CauseLampWay"), moonId = Shader.PropertyToID("_CauseMoon"),
            moonLookId = Shader.PropertyToID("_CauseMoonLook"), strobeId = Shader.PropertyToID("_CauseStrobe"), eyesId = Shader.PropertyToID("_CauseEyes"), carId = Shader.PropertyToID("_CauseCar"),
            colorId = Shader.PropertyToID("_Color"), shapeId = Shader.PropertyToID("_Shape");
        static readonly Vector4 allRound = new Vector4(0f, 0f, 1f, -2f);

        readonly Vector4[] lamp = new Vector4[Lamps], look = new Vector4[Lamps], way = new Vector4[Lamps];
        readonly Light sky, torch, heads;
        readonly MeshRenderer torchCone;
        readonly MeshRenderer[] headCones = new MeshRenderer[2];
        readonly Transform ball;
        readonly Transform[] flares = new Transform[2];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Mesh cone, sphere;
        float shining, dome = 1f, coming;
        int early = 8; // frames in which everything is on already, too faint to see: getting it ready takes a moment, and nobody should wait for that when the cruiser pulls up

        /// <summary>How bright red and blue are at this moment.</summary>
        public float Red { get; private set; }
        public float Blue { get; private set; }

        public CauseNight(Transform root)
        {
            Make.Atmosphere(new Color(0.11f, 0.13f, 0.19f), new Color(0.07f, 0.08f, 0.12f), new Color(0.03f, 0.035f, 0.04f), Color.black, 0f); // for dust and smoke

            sky = Make.Sun(root, Color.white, 1f, Quaternion.LookRotation(-MoonAt).eulerAngles);
            sky.name = "Moon";
            sky.shadowStrength = 1f; sky.shadowBias = 0.03f; sky.shadowNormalBias = 0.3f;
            torch = Make.Spot(root, Vector3.zero, new Color(1f, 0.95f, 0.84f), 13f, 46f, 1f);
            heads = Make.Spot(root, Vector3.zero, new Color(1f, 0.93f, 0.80f), 34f, 58f, 1f);
            foreach (var l in new[] { torch, heads }) { l.shadowStrength = 1f; l.shadowBias = 0.02f; l.shadowNormalBias = 0.12f; l.shadowNearPlane = 0.16f; l.renderMode = LightRenderMode.ForcePixel; l.cullingMask = ~0; }

            cone = Cone(); sphere = Ball();
            torchCone = CauseLook.Surface("Torchlight", root, cone, CauseLook.Get("CauseCone"));
            for (int i = 0; i < 2; i++)
            {
                headCones[i] = CauseLook.Surface("Headlight", root, cone, CauseLook.Get("CauseCone"));
                flares[i] = Looks.Glow(root, Vector3.zero, 1.6f, i == 0 ? new Color(1f, 0.10f, 0.06f) : new Color(0.10f, 0.28f, 1f), "Strobe").transform;
            }
            ball = CauseLook.Surface("Sky", root, sphere, CauseLook.Get("CauseSky")).transform;
            for (int i = 0; i < Lamps; i++) way[i] = allRound;
        }

        public void Drop() { Object.Destroy(cone); Object.Destroy(sphere); }

        /// <summary>Unity takes a light's strength for a colour picked by eye, and squares it, more or less.</summary>
        static float Strength(float real) => Mathf.Pow(Mathf.Max(real, 0f), 1f / 2.2f);

        /// <summary>kind: 0 shines everywhere, 1 outdoors and in through the windows, 2 in the car and a little out of it.</summary>
        static Vector4 Look(float r, float g, float b, float strength, float kind = 0f) => new Vector4(r * strength, g * strength, b * strength, kind);
        static Vector4 At(Vector3 p, float reach) => new Vector4(p.x, p.y, p.z, reach);

        /// <summary>A strobe's two quick flashes, then nothing.</summary>
        static float Flash(float t) { t = Mathf.Repeat(t, 1f); float a = Mathf.Exp(-Mathf.Pow((t - 0.10f) * 17f, 2f)), b = Mathf.Exp(-Mathf.Pow((t - 0.32f) * 17f, 2f)); return Mathf.Clamp01(a + b); }

        /// <summary>cruiser: where it is now. torchAt, torchWay: the officer's torch, and whether it's lit.</summary>
        public void Update(CauseState s, CauseWagon wagon, CauseRoad road, Vector3 cruiser, Vector3 torchAt, Vector3 torchWay, bool lit, float over, float dt)
        {
            float t = s.Time;
            Vector3 car = wagon.At;
            Shader.SetGlobalVector(moonId, new Vector4(MoonAt.x, MoonAt.y, MoonAt.z, t));
            Shader.SetGlobalVector(moonLookId, new Vector4(0.34f, 0.44f, 0.68f, 0f));
            Shader.SetGlobalVector(carId, car);

            coming = Mathf.MoveTowards(coming, s.Phase == Phase.Hide ? 0f : 1f, dt <= 0f ? 1f : dt * 3f);
            float beat = t * (s.Trouble == Nuisance.Siren || s.Coming == Nuisance.Siren ? 2.6f : 1.55f);
            Red = coming * Flash(beat); Blue = coming * Flash(beat + 0.5f);
            // The light in the roof: on while the driver gets things ready, and once more when it gets serious.
            dome = Mathf.MoveTowards(dome, s.Phase == Phase.Stop ? 0.17f : wagon.Open(Car.Dome) > 0.5f ? 0.7f : 1f, dt * 2f);
            Shader.SetGlobalVector(strobeId, new Vector4(Red, Blue, 1f, dome));

            lamp[0] = At(car + new Vector3(0f, 1.40f, 0.14f), 2.6f); look[0] = Look(1f, 0.74f, 0.42f, 0.70f * dome, 2f);
            lamp[1] = At(car + new Vector3(-0.30f, 1.02f, 0.66f), 1.15f); look[1] = Look(1f, 0.52f, 0.18f, 0.32f, 2f);
            lamp[2] = At(cruiser + new Vector3(-0.42f, 1.62f, 0.05f), 30f); look[2] = Look(1f, 0.07f, 0.04f, 7.5f * Red, 1f);
            lamp[3] = At(cruiser + new Vector3(0.42f, 1.62f, 0.05f), 30f); look[3] = Look(0.05f, 0.20f, 1f, 9.0f * Blue, 1f);
            lamp[4] = At(car + wagon.Turn * new Vector3(0f, 0.68f, 2.35f), 26f); look[4] = Look(1f, 0.84f, 0.58f, 5.5f, 1f);
            var ahead = wagon.Turn * new Vector3(0f, -0.10f, 0.995f); way[4] = new Vector4(ahead.x, ahead.y, ahead.z, 0.80f);
            lamp[5] = At(car + new Vector3(0f, 0.72f, -2.72f), 5f); look[5] = Look(1f, 0.05f, 0.03f, s.Outcome == 2 && over > 0.9f ? 0.5f : 0.9f, 1f);
            // Where the torch hits, it lights up the rest a little.
            var hit = torchAt + torchWay * Reach(torchAt - car, torchWay);
            lamp[6] = At(hit - torchWay * 0.10f + Vector3.up * 0.05f, 2.4f);
            shining = Mathf.MoveTowards(shining, lit ? 1f : 0f, dt * 12f);
            look[6] = Look(1f, 0.90f, 0.72f, 0.34f * shining);
            lamp[7] = At(cruiser + new Vector3(-1.32f, 1.24f, 0.25f), 2.2f); look[7] = Look(0.45f, 0.80f, 1f, s.Phase == Phase.Hide ? 0f : 0.42f, 1f);
            lamp[8] = At(road.By, 30f); look[8] = road.BySize > 0f ? Look(1f, 0.90f, 0.70f, 8f * road.BySize, 1f) : Vector4.zero;
            way[8] = new Vector4(0.02f, -0.08f, 0.99f * road.ByWay, 0.72f);
            lamp[9] = At(road.TruckComes ? road.TruckAt + new Vector3(1.3f, 1.4f, 0f) : road.By + new Vector3(0f, 0.2f, -4.4f * road.ByWay), road.TruckComes ? 12f : 5f);
            look[9] = road.TruckComes ? Look(1f, 0.55f, 0.20f, 3.4f, 1f) : road.BySize > 0f ? Look(1f, 0.05f, 0.03f, 1.4f, 1f) : Vector4.zero;
            for (int i = 10; i < Lamps; i++) look[i] = Vector4.zero;
            Shader.SetGlobalVectorArray(lampId, lamp); Shader.SetGlobalVectorArray(lookId, look); Shader.SetGlobalVectorArray(wayId, way);

            torch.enabled = shining > 0.01f;
            torch.transform.SetPositionAndRotation(torchAt, Quaternion.LookRotation(torchWay));
            torch.intensity = Strength(6.5f * shining);
            Shine(torchCone, torchAt - torchWay * 0.08f, torchWay, 0.33f, 7f, torch.color, 0.05f * shining, 0.09f);

            bool rig = s.Phase == Phase.Hide, ready = rig && early > 0;
            if (early > 0) early--;
            heads.enabled = !rig || ready;
            var nose = cruiser + new Vector3(0f, 0.72f, 2.62f);
            heads.transform.SetPositionAndRotation(nose, Quaternion.Euler(2.2f, 0f, 0f));
            heads.intensity = rig ? 0.01f : Strength(5.2f);
            for (int i = 0; i < 2; i++)
            {
                Shine(headCones[i], nose + new Vector3(i == 0 ? -0.62f : 0.62f, 0f, 0.02f), Quaternion.Euler(3f, i == 0 ? -1.5f : 1.5f, 0f) * Vector3.forward, 0.24f, 13f, heads.color, ready ? 0.0004f : rig ? 0f : 0.022f, 0.10f);
                float on = i == 0 ? Red : Blue;
                bool seen = on > 0.03f || ready;
                if (flares[i].gameObject.activeSelf != seen) flares[i].gameObject.SetActive(seen);
                if (ready) { flares[i].position = new Vector3(0f, -3f, 10f); flares[i].localScale = Vector3.one * 0.5f; } // under the road
                else if (seen) { flares[i].position = cruiser + new Vector3(i == 0 ? -0.38f : 0.38f, 1.60f, 0.05f); flares[i].localScale = Vector3.one * (0.5f + 1.7f * on); }
            }
        }

        /// <summary>About how far a torch shines before there's something: the car's far side, or the ground.</summary>
        static float Reach(Vector3 from, Vector3 to)
        {
            float far = 4f;
            if (to.y < -0.02f) far = Mathf.Min(far, (from.y - (Mathf.Abs(from.x) < 1.7f ? 0.45f : 0.02f)) / -to.y);
            if (Mathf.Abs(from.z) < 2.4f && Mathf.Abs(to.x) > 0.05f) { float side = (0.78f * Mathf.Sign(to.x) - from.x) / to.x; if (side > 0f) far = Mathf.Min(far, side); }
            return Mathf.Max(0.3f, far);
        }

        void Shine(MeshRenderer r, Vector3 tip, Vector3 to, float slope, float far, Color color, float strength, float starts)
        {
            r.enabled = strength > 0.0003f;
            if (!r.enabled) return;
            r.transform.SetPositionAndRotation(tip, CausePose.Aim(to, Vector3.up));
            r.transform.localScale = new Vector3(slope * far * 1.04f, slope * far * 1.04f, far);
            block.Clear();
            block.SetVector(colorId, new Vector4(color.r, color.g, color.b, strength));
            block.SetVector(shapeId, new Vector4(slope, far, 0f, starts));
            r.SetPropertyBlock(block);
        }

        /// <summary>Just before a camera draws. dark: how used to the dark its owner is; torch: whether they see the torch's beam, and not from behind it.</summary>
        public void Seen(Vector3 eye, float dark, bool beam)
        {
            ball.position = eye;
            Shader.SetGlobalVector(eyesId, new Vector4(dark, 0f, 0f, 0f));
            if (shining > 0.01f && torchCone.enabled != beam) torchCone.enabled = beam;
        }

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
