using System;
using Ships.Sim;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Ships
{
    /// <summary>
    /// The sea, the sky and the light: fair weather that turns into the squall. Hands them to the shaders, both to the shared
    /// Arena/Art ones (see Core/Art/Backdrop.cs, which does the same for other games) and to Broadside's own.
    /// </summary>
    public sealed class ShipAir
    {
        /// <summary>All light is in linear units: 1 lights white paint to white.</summary>
        struct Weather
        {
            public Vector3 Sun, Zenith, Horizon, Ground, Glow;
            public float Haze, Exposure;
            public Vector4 Clouds;

            public static Weather Between(Weather a, Weather b, float t) => new Weather
            {
                Sun = Vector3.Lerp(a.Sun, b.Sun, t), Zenith = Vector3.Lerp(a.Zenith, b.Zenith, t), Horizon = Vector3.Lerp(a.Horizon, b.Horizon, t), Ground = Vector3.Lerp(a.Ground, b.Ground, t),
                Glow = Vector3.Lerp(a.Glow, b.Glow, t), Haze = Mathf.Lerp(a.Haze, b.Haze, t), Exposure = Mathf.Lerp(a.Exposure, b.Exposure, t), Clouds = Vector4.Lerp(a.Clouds, b.Clouds, t),
            };
        }

        static readonly Weather fair = new Weather
        {
            Sun = new Vector3(2.7f, 2.05f, 1.3f), Zenith = new Vector3(0.10f, 0.25f, 0.55f), Horizon = new Vector3(0.66f, 0.68f, 0.66f), Ground = new Vector3(0.07f, 0.12f, 0.14f),
            Glow = new Vector3(0.95f, 0.62f, 0.32f), Haze = 0.0019f, Exposure = 0.82f, Clouds = new Vector4(0.46f, 0.62f, 0.3f, 0.006f),
        };
        static readonly Weather squall = new Weather
        {
            Sun = new Vector3(0.34f, 0.36f, 0.38f), Zenith = new Vector3(0.10f, 0.125f, 0.15f), Horizon = new Vector3(0.24f, 0.28f, 0.30f), Ground = new Vector3(0.04f, 0.055f, 0.06f),
            Glow = new Vector3(0.05f, 0.05f, 0.05f), Haze = 0.0062f, Exposure = 0.95f, Clouds = new Vector4(0.86f, 0.8f, 0.42f, 0.03f),
        };

        /// <summary>The sun stands ahead of both ships as they set out, so it's in nobody's back.</summary>
        static readonly Vector3 sunAngles = new Vector3(27f, 190f, 0f);
        public static Vector3 ToSun => Quaternion.Euler(sunAngles) * Vector3.back;

        const int MapSize = 256, Lamps = 8, Lanterns = 3;
        const float MapWide = 256f, MapStep = 0.05f;

        readonly Vector4[] lampAt = new Vector4[Lamps], lampLight = new Vector4[Lamps], nothing = new Vector4[4];
        readonly float[] lampLeft = new float[Lamps], lampLong = new float[Lamps];
        readonly Vector3[] lampColor = new Vector3[Lamps];
        readonly Matrix4x4[] into = new Matrix4x4[2];
        readonly Vector4[] ships = new Vector4[2], rings = new Vector4[8], rocks = new Vector4[8];
        readonly float[] foam = new float[MapSize * MapSize];
        readonly byte[] pixels = new byte[MapSize * MapSize];
        readonly Texture2D map;
        readonly Light sun;
        readonly MeshRenderer rain;
        int nextRing, nextLamp;
        float mapWait, bolt, nextBolt = 4f;

        /// <summary>1 as lightning strikes.</summary>
        public float Bolt => bolt;
        public bool Struck { get; private set; }

        public ShipAir(Transform root)
        {
            Make.Atmosphere(new Color(0.5f, 0.55f, 0.6f), new Color(0.45f, 0.48f, 0.5f), new Color(0.2f, 0.25f, 0.28f), Color.black, 0f);
            sun = Make.Sun(root, Color.white, 1f, sunAngles); // only for its shadows
            sun.shadowStrength = 1f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.4f;

            var sky = ShipLook.Surface("Sky", root, Ball(), ShipLook.Plain("Sky", "ArenaSky"));
            sky.transform.localScale = Vector3.one * 700f;
            ShipLook.Surface("Sea", root, Disc(), ShipLook.Plain("Sea", "Broadside/ShipSea"), true);
            rain = ShipLook.Surface("Rain", root, Streaks(1700), ShipLook.Plain("Rain", "Broadside/ShipRain"));

            map = new Texture2D(MapSize, MapSize, TextureFormat.R8, false, true) { name = "Wakes", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            map.LoadRawTextureData(pixels);
            map.Apply(false);
            for (int i = 0; i < Sea.Rocks.Length; i++) { var r = Sea.Rocks[i]; rocks[i] = new Vector4(r.At.x, r.At.y, r.Radius, r.High); }
            for (int i = 0; i < rings.Length; i++) rings[i] = new Vector4(0f, 0f, 99f, 0f);
            for (int i = 0; i < Lamps; i++) lampAt[i] = new Vector4(0f, -9999f, 0f, 1f);
        }

        public void Drop() => UnityEngine.Object.Destroy(map);

        // ---------------------------------------------------------------- what happens to it

        /// <summary>Something hit the sea.</summary>
        public void Ring(Vector3 at, float hard) => rings[nextRing++ % rings.Length] = new Vector4(at.x, at.z, 0f, hard);

        /// <summary>A light that goes out again.</summary>
        public void Flash(Vector3 at, Vector3 light, float range, float seconds)
        {
            int i = Lanterns + nextLamp++ % (Lamps - Lanterns);
            lampAt[i] = new Vector4(at.x, at.y, at.z, 1f / range);
            lampColor[i] = light;
            lampLeft[i] = lampLong[i] = seconds;
        }

        void Lantern(int i, Vector3 at, Vector3 light, float range)
        {
            lampAt[i] = new Vector4(at.x, at.y, at.z, 1f / range);
            lampLight[i] = light;
        }

        /// <summary>Leaves foam on the sea that takes a while to go.</summary>
        void Stamp(Vector2 at, float wide, float much)
        {
            float scale = MapSize / MapWide, x = (at.x / MapWide + 0.5f) * MapSize - 0.5f, y = (at.y / MapWide + 0.5f) * MapSize - 0.5f, r = wide * scale;
            for (int j = Mathf.Max(0, Mathf.CeilToInt(y - r)); j <= Mathf.Min(MapSize - 1, y + r); j++)
                for (int i = Mathf.Max(0, Mathf.CeilToInt(x - r)); i <= Mathf.Min(MapSize - 1, x + r); i++)
                {
                    float d = ((i - x) * (i - x) + (j - y) * (j - y)) / (r * r), v = much * (1f - d);
                    if (d < 1f && foam[j * MapSize + i] < v) foam[j * MapSize + i] = v;
                }
        }

        void Wakes(ShipState s, float dt)
        {
            mapWait -= dt;
            if (mapWait > 0f || dt <= 0f) return;
            float gone = Mathf.Exp(-(MapStep - mapWait) / 5.5f);
            mapWait = MapStep;
            for (int i = 0; i < 2; i++)
            {
                var ship = s.Ships[i];
                if (ship.Sinking > 7f) continue;
                float fast = Mathf.Clamp01(ship.Speed / Rules.TopSpeed);
                if (ship.Sinking > 0f) Stamp(ship.At, 5.5f, 0.85f * Mathf.Clamp01(ship.Sinking));
                else for (int k = 0; k < 3; k++) Stamp(ship.At - ship.Ahead * (7.2f + k * 0.4f), 2.1f, 0.95f * fast);
            }
            for (int i = 0; i < foam.Length; i++)
            {
                float f = foam[i];
                if (f <= 0f) continue;
                foam[i] = f = f < 0.02f ? 0f : f * gone;
                pixels[i] = (byte)(f * 255f);
            }
            map.LoadRawTextureData(pixels);
            map.Apply(false);
        }

        // ---------------------------------------------------------------- every frame

        static Vector4 V(Vector3 v, float w = 0f) => new Vector4(v.x, v.y, v.z, w);

        public void Update(ShipState s, float dt)
        {
            float bad = Mathf.SmoothStep(0f, 1f, s.Squall);
            var w = Weather.Between(fair, squall, bad);

            // Lightning, in the squall only: two or three quick flashes.
            Struck = false;
            bolt = Mathf.Max(0f, bolt - dt * 3.2f);
            if (bad > 0.6f && dt > 0f && (nextBolt -= dt) < 0f) { nextBolt = Random.Range(5f, 11f); bolt = 1f; Struck = true; }
            float lit = bolt > 0f ? bolt * (0.55f + 0.45f * Mathf.Sin(bolt * 31f)) : 0f;
            w.Horizon += new Vector3(0.75f, 0.85f, 1.05f) * (lit * 0.8f);
            w.Zenith += new Vector3(0.5f, 0.6f, 0.8f) * (lit * 0.8f);

            Shader.SetGlobalVector("_ArtSunDir", V(ToSun));
            Shader.SetGlobalVector("_ArtSun", V(w.Sun));
            Shader.SetGlobalVector("_ArtZenith", V(w.Zenith));
            Shader.SetGlobalVector("_ArtHorizon", V(w.Horizon));
            Shader.SetGlobalVector("_ArtGround", V(w.Ground));
            Shader.SetGlobalVector("_ArtGlow", V(w.Glow, 7f));
            Shader.SetGlobalVector("_ArtFog", new Vector4(w.Haze, -1000f, 0.02f, w.Exposure));
            Shader.SetGlobalVector("_ArtMist", V(w.Horizon));
            Shader.SetGlobalVector("_ArtCloud", w.Clouds);
            Shader.SetGlobalVector("_ArtFill", V(w.Horizon * 0.4f));
            Shader.SetGlobalVector("_ArtWind", new Vector4(s.Time, 1f, 0f, 0f));
            Shader.SetGlobalVectorArray("_ArtRoomMin", nothing);
            Shader.SetGlobalVectorArray("_ArtRoomMax", nothing);
            Shader.SetGlobalVectorArray("_ArtRoomOpen", nothing);

            // The lanterns at the sterns, and the lighthouse. They only matter once it gets dark.
            for (int i = 0; i < 2; i++) Lantern(i, s.Ships[i].Sinking > 2f ? Vector3.down * 9999f : s.Lies[i].Out(LanternAt), new Vector3(1f, 0.52f, 0.2f) * (0.9f + 2.6f * bad), 9f);
            Lantern(2, new Vector3(Sea.LighthouseAt.x, 18.4f, Sea.LighthouseAt.y), new Vector3(1f, 0.8f, 0.5f) * (1f + 60f * bad), 34f);
            for (int i = Lanterns; i < Lamps; i++)
            {
                lampLeft[i] = Mathf.Max(0f, lampLeft[i] - dt);
                float k = lampLeft[i] > 0f ? lampLeft[i] / lampLong[i] : 0f;
                lampLight[i] = lampColor[i] * (k * k);
                if (k <= 0f) lampAt[i] = new Vector4(0f, -9999f, 0f, 1f);
            }
            Shader.SetGlobalVectorArray("_ArtLampPos", lampAt);
            Shader.SetGlobalVectorArray("_ArtLampColor", lampLight);

            for (int i = 0; i < rings.Length; i++) rings[i].z += dt;
            for (int i = 0; i < 2; i++)
            {
                var ship = s.Ships[i];
                into[i] = ShipLook.In(s.Lies[i]);
                // A ship keeps the sea out until it goes under.
                ships[i] = new Vector4(Mathf.Clamp01(ship.Speed / Rules.TopSpeed), ship.Flood, ship.Sail, ship.Sinking < 0.45f ? 1f : 0f);
            }
            Shader.SetGlobalVectorArray("_ShipsWaves", Sea.Waves);
            Shader.SetGlobalVector("_ShipsSea", new Vector4(s.Time, s.Swell, bad, 0f));
            Shader.SetGlobalMatrixArray("_ShipsIn", into);
            Shader.SetGlobalVectorArray("_ShipsState", ships);
            Shader.SetGlobalVectorArray("_ShipsRocks", rocks);
            Shader.SetGlobalVectorArray("_ShipsRings", rings);
            Shader.SetGlobalTexture("_ShipsRipples", ShipLook.Ripples);
            Shader.SetGlobalTexture("_ShipsWakes", map);
            Shader.SetGlobalFloat("_ShipsWide", MapWide);
            Wakes(s, dt);
            bool raining = s.Squall > 0.02f;
            if (rain.enabled != raining) rain.enabled = raining;
        }

        /// <summary>Where a ship's stern lantern hangs.</summary>
        public static readonly Vector3 LanternAt = new Vector3(0f, 2.7f, -7.35f);

        // ---------------------------------------------------------------- meshes

        static Mesh Made(string name, Vector3[] at, int[] corners, Vector2[] uv = null)
        {
            var m = new Mesh { name = name, vertices = at };
            if (uv != null) m.uv = uv;
            m.triangles = corners;
            m.bounds = ShipLook.Everywhere;
            return m;
        }

        /// <summary>Rings round the camera, close together near it and further apart further out: x and z say which way, y how far.</summary>
        static Mesh Disc()
        {
            const int round = 248;
            var far = new System.Collections.Generic.List<float> { 0f };
            for (float r = 0.5f; r < 900f; r += Mathf.Max(0.42f, r * 0.0285f)) far.Add(r);
            far.Add(4000f);
            int n = far.Count;
            var at = new Vector3[n * round];
            var corners = new int[(n - 1) * round * 6];
            for (int i = 0, k = 0; i < n; i++)
                for (int j = 0; j < round; j++)
                {
                    float a = (j + (i & 1) * 0.5f) * Mathf.PI * 2f / round;
                    at[i * round + j] = new Vector3(Mathf.Sin(a), far[i], Mathf.Cos(a));
                    if (i == n - 1) continue;
                    int p = i * round + j, q = i * round + (j + 1) % round;
                    corners[k++] = p; corners[k++] = p + round; corners[k++] = q;
                    corners[k++] = q; corners[k++] = p + round; corners[k++] = q + round;
                }
            return Made("Sea", at, corners);
        }

        static Mesh Ball()
        {
            const int across = 24, up = 12;
            var at = new Vector3[(across + 1) * (up + 1)];
            var corners = new int[across * up * 6];
            for (int j = 0, k = 0; j <= up; j++)
                for (int i = 0; i <= across; i++)
                {
                    float a = i * Mathf.PI * 2f / across, b = (j / (float)up - 0.5f) * Mathf.PI;
                    at[j * (across + 1) + i] = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Cos(a) * Mathf.Cos(b));
                    if (i == across || j == up) continue;
                    int p = j * (across + 1) + i, q = p + across + 1;
                    corners[k++] = p; corners[k++] = p + 1; corners[k++] = q;
                    corners[k++] = q; corners[k++] = p + 1; corners[k++] = q + 1;
                }
            return Made("Sky", at, corners);
        }

        static Mesh Streaks(int count)
        {
            var at = new Vector3[count * 4];
            var uv = new Vector2[count * 4];
            var corners = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                var p = new Vector3(Random.value, Random.value, Random.value);
                for (int c = 0; c < 4; c++) { at[i * 4 + c] = p; uv[i * 4 + c] = new Vector2(c & 1, c >> 1); }
                int k = i * 6, v = i * 4;
                corners[k] = v; corners[k + 1] = v + 2; corners[k + 2] = v + 1; corners[k + 3] = v + 1; corners[k + 4] = v + 2; corners[k + 5] = v + 3;
            }
            return Made("Rain", at, corners, uv);
        }
    }
}
