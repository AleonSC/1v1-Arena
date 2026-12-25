using Abduction.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Abduction
{
    /// <summary>
    /// The light: the moon, the lamps about the farm, the ship's beam and lights, the torch, and the morning. The moon, the beam
    /// and the torch are Unity lights, for their shadows; the rest is handed to the shaders (see Taken.cginc).
    /// </summary>
    public sealed class TakenNight
    {
        /// <summary>Where the moon stands, the same as in Taken.cginc, and where the sun comes up.</summary>
        public static readonly Vector3 MoonAt = new Vector3(-0.5174f, 0.5736f, -0.6350f), SunAt = new Vector3(0.9560f, 0.1700f, 0.2390f);

        const int Lamps = 12, First = 9;
        static readonly int lampId = Shader.PropertyToID("_TakenLamp"), lookId = Shader.PropertyToID("_TakenLampLook"), roomId = Shader.PropertyToID("_TakenLampRoom"), walkId = Shader.PropertyToID("_TakenWalk"),
            moonId = Shader.PropertyToID("_TakenMoon"), moonLookId = Shader.PropertyToID("_TakenMoonLook"), skyId = Shader.PropertyToID("_TakenSky"), eyesId = Shader.PropertyToID("_TakenEyes"),
            shipId = Shader.PropertyToID("_TakenShip"), shipLookId = Shader.PropertyToID("_TakenShipLook"), flashId = Shader.PropertyToID("_TakenFlash"), flashLookId = Shader.PropertyToID("_TakenFlashLook"),
            pulseId = Shader.PropertyToID("_TakenPulse"), roofsId = Shader.PropertyToID("_TakenRoofs"), colorId = Shader.PropertyToID("_Color"), shapeId = Shader.PropertyToID("_Shape");

        static readonly Vector4 anywhere = new Vector4(-99f, -99f, 99f, 99f);

        readonly Vector4[] lamp = new Vector4[Lamps], look = new Vector4[Lamps], room = new Vector4[Lamps], walk = new Vector4[4];
        readonly float[] shaken = new float[Lamps];
        readonly Light sky, beam, torch;
        readonly MeshRenderer beamCone, torchCone;
        readonly Transform ball;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Mesh cone, sphere;
        readonly Texture2D roofs;
        readonly Color32[] plan = new Color32[72 * 60];
        int known = -1;
        float beaming, idle, shining, flash;
        Vector3 flashAt;
        Color flashColor, tint;

        /// <summary>What the pulse has to do with either player's view: how strong its ring is.</summary>
        public Vector4 Ring;

        public TakenNight(Transform root, Color alien)
        {
            tint = alien;
            Make.Atmosphere(new Color(0.12f, 0.15f, 0.22f), new Color(0.07f, 0.09f, 0.13f), new Color(0.03f, 0.035f, 0.04f), Color.black, 0f); // for dust and smoke

            sky = Make.Sun(root, Color.white, 1f, Quaternion.LookRotation(-MoonAt).eulerAngles);
            sky.name = "Moon";
            sky.shadowStrength = 1f; sky.shadowBias = 0.04f; sky.shadowNormalBias = 0.35f;
            beam = Make.Spot(root, Vector3.zero, Color.white, 24f, 20f, 1f);
            torch = Make.Spot(root, Vector3.zero, new Color(1f, 0.93f, 0.78f), 17f, 40f, 1f);
            foreach (var l in new[] { beam, torch }) { l.shadowStrength = 1f; l.shadowBias = 0.03f; l.shadowNormalBias = 0.2f; l.shadowNearPlane = 0.25f; l.renderMode = LightRenderMode.ForcePixel; l.cullingMask = ~0; }

            cone = Cone(); sphere = Ball();
            beamCone = TakenLook.Surface("Beam", root, cone, TakenLook.Get("TakenCone"));
            torchCone = TakenLook.Surface("Torchlight", root, cone, TakenLook.Get("TakenCone"));
            ball = TakenLook.Surface("Sky", root, sphere, TakenLook.Get("TakenSky")).transform;

            roofs = new Texture2D(72, 60, TextureFormat.RGBA32, false, true) { name = "Roofs", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };

            for (int i = 0; i < Lamps; i++) { room[i] = anywhere; shaken[i] = 1f; }
            Set(0, -3.4f, 6.7f, 2.45f, 17f); Set(1, 11.55f, 2.2f, -11.1f, 9f);                                                          // the pole in the yard, the porch
            Set(2, -13f, 2.55f, 10.6f, 14f, -21f, 4f, -5f, 16f);                                                                       // the lantern in the barn
            Set(3, 15f, 2.3f, -12.8f, 9f, 12f, -18f, 18.4f, -8f); Set(4, 21.5f, 2.3f, -13f, 9f, 18.4f, -18f, 24f, -8f);                 // the farmhouse
            Set(5, 20.2f, 2.3f, 10.4f, 10f, 16f, 8f, 25f, 15f); Set(6, 17.3f, 1.0f, -9.4f, 7f, 12f, -18f, 18.4f, -8f);                   // the shed; the television
            Set(7, -13f, 1.7f, 3.0f, 8f, -21f, -7f, -5f, 3.9f); Set(8, 14.8f, 1.5f, 11.5f, 6.5f, 5f, 6f, 15.9f, 17f);                    // what gets out of the barn door and out of the shed's
        }

        void Set(int i, float x, float y, float z, float reach) => lamp[i] = new Vector4(x, y, z, reach);
        void Set(int i, float x, float y, float z, float reach, float x0, float z0, float x1, float z1) { Set(i, x, y, z, reach); room[i] = new Vector4(x0, z0, x1, z1); }

        public void Drop() { Object.Destroy(cone); Object.Destroy(sphere); Object.Destroy(roofs); }

        /// <summary>Unity takes a light's strength for a colour picked by eye, and squares it, more or less.</summary>
        static float Strength(float real) => Mathf.Pow(Mathf.Max(real, 0f), 1f / 2.2f);

        static Vector4 Look(float r, float g, float b, float strength, float outdoors = 0f) => new Vector4(r * strength, g * strength, b * strength, outdoors);

        /// <summary>Something bright for a moment: a shot, a ray going off.</summary>
        public void Flash(Vector3 at, Color color, float strength) { if (strength < flash) return; flashAt = at; flashColor = color; flash = strength; }

        /// <summary>torchAt, torchWay: where the farmer's torch is.</summary>
        public void Update(TakenState s, Vector3 ship, Vector3 torchAt, Vector3 torchWay, float over, float dt)
        {
            float t = s.Time, morning = s.Outcome == 3 ? Mathf.Lerp(s.Morning, 1f, Mathf.SmoothStep(0f, 1f, over / 2.8f)) : s.Morning;
            bool sunny = s.Outcome == 3 && over > 0.5f;
            Color bright = tint.linear;

            // The one light there are shadows from: the moon, or at the very end the sun.
            var from = sunny ? SunAt : MoonAt;
            sky.transform.rotation = Quaternion.LookRotation(-from);
            float up = sunny ? Mathf.SmoothStep(0f, 1f, (over - 0.5f) / 1.9f) : 1f - (s.Outcome == 3 ? Mathf.Clamp01(over / 0.5f) : morning * 0.8f);
            Shader.SetGlobalVector(moonId, new Vector4(from.x, from.y, from.z, t));
            Shader.SetGlobalVector(moonLookId, (sunny ? new Vector4(3.4f, 1.55f, 0.62f, 0f) : new Vector4(0.50f, 0.66f, 1.02f, 0f)) * up);
            Shader.SetGlobalVector(skyId, new Vector4(morning, s.Loud((int)Racket.Tv) ? 1f : 0.12f, 0f, 0f));

            // Lamps don't like it when that thing hangs over them.
            var over_ = new Vector2(ship.x, ship.z);
            for (int i = 0; i < First; i++)
            {
                float near = s.Flying && s.Outcome == 0 ? 1f - Mathf.Clamp01(((new Vector2(lamp[i].x, lamp[i].z) - over_).magnitude - 3f) / 6f) : 0f;
                float wild = near > 0f && Mathf.PerlinNoise(t * 13f, i * 7.3f) < 0.30f + 0.42f * near ? 0.12f : 1f;
                shaken[i] = Mathf.MoveTowards(shaken[i], wild, dt * 16f);
            }
            float flame = 0.86f + 0.22f * Mathf.PerlinNoise(t * 3.1f, 4f) + 0.05f * Mathf.Sin(t * 21f), tv = s.Loud((int)Racket.Tv) ? 1f + 0.9f * (Mathf.PerlinNoise(t * 9f, 8f) - 0.5f) : 0.10f, day = 1f - 0.6f * morning * morning;
            look[0] = Look(0.72f, 1f, 0.86f, 2.6f * shaken[0] * day, 1f);
            look[1] = Look(1f, 0.62f, 0.26f, 1.5f * shaken[1] * day, 1f);
            look[2] = Look(1f, 0.54f, 0.20f, 4.6f * flame);
            look[3] = Look(1f, 0.62f, 0.30f, 4.4f * shaken[3]); look[4] = Look(1f, 0.56f, 0.24f, 3.2f * shaken[4]);
            look[5] = Look(1f, 0.72f, 0.38f, 3.6f * shaken[5]);
            look[6] = Look(0.42f, 0.62f, 1f, 1.7f * tv);
            look[7] = Look(1f, 0.50f, 0.16f, 0.62f * flame); look[8] = Look(1f, 0.70f, 0.36f, 0.42f * shaken[8]);
            for (int i = First; i < Lamps; i++) look[i] = Vector4.zero;
            if (s.Alien.RayOn) { lamp[9] = new Vector4(s.Alien.RayAt.x, 1.35f, s.Alien.RayAt.y, 7f); look[9] = Look(bright.r, bright.g, bright.b, 2.6f); }
            if (s.Alien.Out && s.Outcome == 0) { lamp[10] = new Vector4(s.Alien.At.x, 1.3f, s.Alien.At.y, 2.6f); look[10] = Look(bright.r, bright.g, bright.b, s.Alien.RayWait <= 0f ? 0.16f : 0.05f); }

            // The ship: its lamps all the time, its beam when it's on, and a little of it to see by when it isn't.
            bool pulls = s.Ship.Beam && s.Ship.State == ShipPhase.Flying || s.Outcome == 1 && over < 2.1f;
            beaming = Mathf.MoveTowards(beaming, pulls ? 1f : 0f, dt * 6f);
            idle = Mathf.MoveTowards(idle, s.Ship.State == ShipPhase.Flying || s.Outcome != 0 && s.Outcome != 3 ? 1f : 0f, dt * 1.5f);
            float throb = 0.92f + 0.08f * Mathf.Sin(t * 5f);
            Shader.SetGlobalVector(shipId, new Vector4(ship.x, ship.y + 2.55f, ship.z, (s.Ship.State == ShipPhase.Parked && s.Outcome == 0 ? 0.55f : 1f) * throb));
            Shader.SetGlobalVector(shipLookId, new Vector4(bright.r, bright.g, bright.b, 0f) * 0.9f + new Vector4(0.25f, 0.25f, 0.25f, 0f));
            float strength = Mathf.Max(beaming, 0.07f * idle);
            beam.enabled = strength > 0.01f;
            beam.transform.SetPositionAndRotation(ship + Vector3.up * 2.05f, Quaternion.LookRotation(Vector3.down, Vector3.forward));
            beam.range = Mathf.Max(6f, (ship.y + 2.05f) * 1.35f);
            beam.color = Color.Lerp(tint, Color.white, 0.45f);
            beam.intensity = Strength(46f * strength * (0.94f + 0.06f * Mathf.Sin(t * 31f)));
            Shine(beamCone, ship + Vector3.up * (2.34f + 4.35f), Vector3.down, 0.115f, ship.y + 2.34f + 4.35f + 0.05f, Color.Lerp(tint, Color.white, 0.25f), 0.034f * beaming + 0.0022f * idle, 1f, 4.35f);

            shining = Mathf.MoveTowards(shining, s.Farmer.TorchOn && !(s.Farmer.Torch < 0.12f && Mathf.PerlinNoise(t * 17f, 2f) < 0.45f) ? 1f : 0f, dt * 14f);
            torch.enabled = shining > 0.01f;
            torch.transform.SetPositionAndRotation(torchAt, Quaternion.LookRotation(torchWay));
            torch.intensity = Strength(13f * shining);
            Shine(torchCone, torchAt - torchWay * 0.10f, torchWay, 0.25f, 12f, torch.color, 0.16f * shining, 0f, 0.10f);

            flash = Mathf.MoveTowards(flash * Mathf.Exp(-9f * dt), 0f, dt * 0.2f);
            Shader.SetGlobalVector(flashId, new Vector4(flashAt.x, flashAt.y, flashAt.z, flash));
            Shader.SetGlobalVector(flashLookId, new Vector4(flashColor.r, flashColor.g, flashColor.b, 0f));

            // Whoever goes through the corn, and what the ship blows down on it.
            walk[0] = s.Farmer.Hidden >= 0 ? Vector4.zero : new Vector4(s.Farmer.At.x, s.Farmer.At.y, 1.25f, Mathf.Clamp01(s.Farmer.Going.magnitude / 4f));
            walk[1] = s.Alien.Out ? new Vector4(s.Alien.At.x, s.Alien.At.y, 1.5f, Mathf.Clamp01(s.Alien.Going.magnitude / 4f)) : Vector4.zero;
            float low = Mathf.Clamp01(1.3f - ship.y / 16f);
            walk[2] = s.Flying && s.Outcome == 0 || s.Outcome == 1 || s.Outcome == 2 ? new Vector4(ship.x, ship.z, 5.5f + 2f * low, 0.8f + 0.8f * low) : Vector4.zero;
            Shader.SetGlobalVectorArray(walkId, walk);
            Shader.SetGlobalVectorArray(lampId, lamp); Shader.SetGlobalVectorArray(lookId, look); Shader.SetGlobalVectorArray(roomId, room);

            float gone = s.Alien.PulseAge * Rules.PulseSpeed;
            Ring = new Vector4(s.Alien.PulseAt.x, s.Alien.PulseAt.y, gone, gone < Rules.PulseRange && s.Outcome == 0 ? 1f - 0.75f * gone / Rules.PulseRange : 0f);

            if (known != s.Ripped) { known = s.Ripped; Roofs(s.Ripped); }
            Shader.SetGlobalTexture(roofsId, roofs);
        }

        void Shine(MeshRenderer r, Vector3 tip, Vector3 way, float slope, float far, Color color, float strength, float kind, float starts)
        {
            r.enabled = strength > 0.0003f;
            if (!r.enabled) return;
            r.transform.SetPositionAndRotation(tip, TakenPose.Aim(way, Vector3.forward));
            r.transform.localScale = new Vector3(slope * far * 1.04f, slope * far * 1.04f, far);
            block.Clear();
            block.SetVector(colorId, new Vector4(color.r, color.g, color.b, strength));
            block.SetVector(shapeId, new Vector4(slope, far, kind, starts));
            r.SetPropertyBlock(block);
        }

        /// <summary>Just before a camera draws. dark, heat: how well it sees in the dark, and by warmth; ring: how much of the pulse it gets to see.</summary>
        public void Seen(Vector3 eye, float dark, float heat, float ring)
        {
            ball.position = eye;
            Shader.SetGlobalVector(eyesId, new Vector4(dark, heat, 0f, 0f));
            Shader.SetGlobalVector(pulseId, new Vector4(Ring.x, Ring.y, Ring.z, Ring.w * ring));
        }

        /// <summary>The farm from above: what's under a roof, and what's between walls.</summary>
        void Roofs(int ripped)
        {
            for (int y = 0; y < 60; y++)
                for (int x = 0; x < 72; x++)
                {
                    var p = new Vector2(x + 0.5f - 36f, y + 0.5f - 30f);
                    int over = Farm.RoofOver(p);
                    bool inside = false;
                    foreach (var h in Farm.Houses) inside |= h.Holds(p);
                    plan[y * 72 + x] = new Color32((byte)(over >= 0 && !TakenState.Has(ripped, over) ? 255 : 0), (byte)(inside ? 255 : 0), 0, 255);
                }
            roofs.SetPixels32(plan);
            roofs.Apply(false);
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
