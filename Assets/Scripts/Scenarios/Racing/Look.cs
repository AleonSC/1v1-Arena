using System.Collections.Generic;
using Racing.Procedural;
using Racing.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Racing
{
    /// <summary>What each kind of thing in ApexGlow.shader looks like. The same numbers as in there.</summary>
    public enum Shine { Trail, Flame, Beam, Shield, ItemBox, Dome, Flare, Pad, Halo }

    /// <summary>All materials, plus helpers that turn generated data into Unity objects.</summary>
    public sealed class Look
    {
        static readonly int KindId = Shader.PropertyToID("_Kind"), ColorId = Shader.PropertyToID("_Color"), PowerId = Shader.PropertyToID("_Power");

        /// <summary>Each car: its paint, its second colour, the neon under it, which stripes and which body.</summary>
        public struct Style
        {
            public Color paint, second, neon;
            public int livery, body;
        }

        public static readonly Color Cyan = new Color(0.16f, 0.80f, 1f), Pink = new Color(1f, 0.22f, 0.62f), Gold = new Color(1f, 0.74f, 0.22f), Red = new Color(1f, 0.27f, 0.20f);
        /// <summary>The colour of each size of slingshot, starting with none.</summary>
        public static readonly Color[] Charge = { Color.white, new Color(0.20f, 0.72f, 1f), new Color(1f, 0.52f, 0.08f), new Color(1f, 0.16f, 0.62f) };
        static readonly Color Black = new Color(0.07f, 0.07f, 0.08f), White = new Color(0.93f, 0.93f, 0.95f);

        public static readonly Style[] Styles =
        {
            new Style { paint = new Color(0.90f, 0.07f, 0.08f), second = White, neon = new Color(1f, 0.20f, 0.12f), livery = 1, body = 0 },
            new Style { paint = new Color(0.06f, 0.27f, 0.92f), second = White, neon = new Color(0.12f, 0.50f, 1f), livery = 1, body = 0 },
            new Style { paint = new Color(0.97f, 0.52f, 0.05f), second = Black, neon = new Color(1f, 0.55f, 0.1f), livery = 3, body = 2 },
            new Style { paint = new Color(0.05f, 0.62f, 0.42f), second = Black, neon = new Color(0.2f, 1f, 0.5f), livery = 2, body = 1 },
            new Style { paint = new Color(0.86f, 0.86f, 0.90f), second = new Color(0.90f, 0.10f, 0.35f), neon = Pink, livery = 4, body = 2 },
            new Style { paint = new Color(0.48f, 0.14f, 0.80f), second = Black, neon = new Color(0.7f, 0.3f, 1f), livery = 3, body = 1 },
            new Style { paint = new Color(0.97f, 0.83f, 0.10f), second = Black, neon = new Color(1f, 0.85f, 0.2f), livery = 1, body = 1 },
            new Style { paint = new Color(0.10f, 0.10f, 0.12f), second = Cyan, neon = Cyan, livery = 3, body = 2 },
        };

        readonly Material[] shared = new Material[(int)Surface.Count];
        readonly Shader glow, car, wormhole;

        // The lamps round the circuit, and the ones nearest to whatever was last asked about. As many as in ApexArt.cginc.
        const int MostLamps = 20;
        static readonly int LampAtId = Shader.PropertyToID("_ApexLampAt"), LampColorId = Shader.PropertyToID("_ApexLampColor"), LampCountId = Shader.PropertyToID("_ApexLampCount");
        readonly List<(Vector3 at, float reach, Color color)> lamps;
        readonly Vector4[] lampAt = new Vector4[MostLamps], lampColor = new Vector4[MostLamps];
        readonly float[] lampFar = new float[MostLamps];
        readonly MaterialPropertyBlock lit = new MaterialPropertyBlock();

        public Look(Track track, World world)
        {
            lamps = world.Lamps;
            glow = Resources.Load<Shader>("ApexGlow");
            car = Resources.Load<Shader>("ApexCar");
            wormhole = Resources.Load<Shader>("ApexWormhole");
            Shader.SetGlobalTexture("_ApexNoise", NoiseMap);

            shared[(int)Surface.Road] = new Material(Resources.Load<Shader>("ApexRoad"));
            shared[(int)Surface.Solid] = new Material(Resources.Load<Shader>("ApexSurface"));
            if (track.Which == Layout.City)
            {
                Shader tower = Resources.Load<Shader>("ApexTower");
                Vector2 streets = CityMesh.Corner(track);
                shared[(int)Surface.Tower] = new Material(tower);
                Material ground = shared[(int)Surface.Streets] = new Material(tower);
                ground.SetFloat(KindId, 1);
                ground.SetVector("_Grid", new Vector4(streets.x, streets.y, CityMesh.Cell, 0));
            }
            else shared[(int)Surface.Land] = new Material(Resources.Load<Shader>("ApexLand"));
            if (track.Which == Layout.Harbour) shared[(int)Surface.Water] = new Material(Resources.Load<Shader>("ApexSea"));
            shared[(int)Surface.Flare] = Glow(Shine.Flare, new Color(1.6f, 1.6f, 1.6f));
            shared[(int)Surface.Pad] = Glow(Shine.Pad, new Color(0.03f, 1.5f, 0.95f));
            shared[(int)Surface.Beam] = Glow(Shine.Beam, new Color(1f, 1f, 1f));
        }

        static Texture2D noise;
        static Texture2D NoiseMap
        {
            get
            {
                if (noise == null) noise = Tex(Pixels.Noise(256), 256, true);
                return noise;
            }
        }

        /// <summary>Light without substance, see ApexGlow.shader.</summary>
        /// <param name="light">An amount of light, not a screen colour: it can be more than 1.</param>
        public Material Glow(Shine kind, Color light, float power = 1)
        {
            var m = new Material(glow);
            m.SetFloat(KindId, (float)kind);
            Tint(m, light, power);
            return m;
        }

        /// <summary>The tunnel of a wormhole, or a portal with a rim of this light. See ApexWormhole.shader.</summary>
        public Material Wormhole(bool portal, Color light)
        {
            var m = new Material(wormhole);
            m.SetFloat(KindId, portal ? 1 : 0);
            Tint(m, light, 1);
            return m;
        }

        // As vectors, because Unity converts colours in projects that use linear colour.
        public static void Tint(Material m, Color light, float power)
        {
            m.SetVector(ColorId, new Vector4(light.r, light.g, light.b, 1));
            m.SetFloat(PowerId, power);
        }

        /// <summary>For cars, mines and rockets, see ApexCar.shader.</summary>
        public Material Paint(Style style)
        {
            var m = new Material(car);
            m.SetVector("_Paint", style.paint);
            m.SetVector("_Second", style.second);
            m.SetVector("_Glow", style.neon);
            m.SetFloat("_Livery", style.livery);
            return m;
        }

        /// <param name="data">Numbers rather than a picture, so it must not be converted from screen colours.</param>
        public static Texture2D Tex(Color32[] pixels, int width, bool data = false)
        {
            var t = new Texture2D(width, pixels.Length / width, TextureFormat.RGBA32, true, data)
            {
                wrapMode = data ? TextureWrapMode.Repeat : TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8,
            };
            t.SetPixels32(pixels);
            t.Apply(true, true);
            return t;
        }

        public static Mesh Upload(string name, MeshData data)
        {
            var mesh = new Mesh { name = name, indexFormat = data.Vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(data.Vertices);
            mesh.SetNormals(data.Normals);
            mesh.SetColors(data.Colors);
            mesh.SetUVs(0, data.First);
            mesh.SetUVs(1, data.Second);
            mesh.SetUVs(2, data.Third);
            mesh.SetTriangles(data.Triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        public static Renderer Spawn(string name, Mesh mesh, Transform parent, Material material, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = shadows;
            return r;
        }

        /// <summary>The material of a surface, or null where there is none of it.</summary>
        public Material Of(Surface surface) => shared[(int)surface];

        static readonly int PartId = Shader.PropertyToID("_ApexPart");

        /// <summary>Part of the world, with the material its surface calls for, and the lamps near it.</summary>
        public void Spawn(Piece piece, Transform parent)
        {
            bool light = piece.surface == Surface.Flare || piece.surface == Surface.Pad || piece.surface == Surface.Beam;
            Renderer r = Spawn(piece.name, Upload(piece.name, piece.mesh), parent, shared[(int)piece.surface], !light && piece.surface != Surface.Streets && piece.surface != Surface.Water);
            r.receiveShadows = !light;
            lit.Clear();
            lit.SetFloat(PartId, piece.road ? 1 : 2); // for when it is built, see ApexEmerge.cginc
            int n = light || piece.surface == Surface.Water ? 0 : Nearest(r.bounds);
            if (n > 0)
            {
                lit.SetVectorArray(LampAtId, lampAt);
                lit.SetVectorArray(LampColorId, lampColor);
                lit.SetFloat(LampCountId, n);
            }
            r.SetPropertyBlock(lit);
        }

        /// <summary>Lights something that moves with the lamps near it.</summary>
        public void Lamps(Material m, Bounds where)
        {
            if (lamps.Count == 0) return;
            int n = Nearest(where);
            m.SetFloat(LampCountId, n);
            if (n == 0) return;
            m.SetVectorArray(LampAtId, lampAt);
            m.SetVectorArray(LampColorId, lampColor);
        }

        /// <summary>Finds the lamps that reach into a box, those it is deepest in the light of first. Returns how many there are.</summary>
        int Nearest(Bounds box)
        {
            int n = 0;
            foreach (var lamp in lamps)
            {
                float far = Mathf.Sqrt(box.SqrDistance(lamp.at)) / lamp.reach;
                if (far >= 1) continue;
                far -= lamp.reach * 0.0001f; // the bigger first
                int i = n;
                while (i > 0 && lampFar[i - 1] > far) i--;
                if (i == MostLamps) continue;
                if (n < MostLamps) n++;
                for (int k = n - 1; k > i; k--)
                {
                    lampFar[k] = lampFar[k - 1];
                    lampAt[k] = lampAt[k - 1];
                    lampColor[k] = lampColor[k - 1];
                }
                lampFar[i] = far;
                lampAt[i] = new Vector4(lamp.at.x, lamp.at.y, lamp.at.z, lamp.reach);
                lampColor[i] = new Vector4(lamp.color.r, lamp.color.g, lamp.color.b, 0);
            }
            return n;
        }
    }
}
