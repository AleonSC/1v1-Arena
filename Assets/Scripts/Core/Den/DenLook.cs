using System.Collections.Generic;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/Den), gives them their materials, and tells the shaders what light is on.
    /// Every mesh is named Part_Material, and that is all the game goes by.
    /// </summary>
    public static class DenLook
    {
        /// <summary>Texture, smoothness, metalness, and what kind of texture it is (see Den.shader). base.py has the same table, with how large the textures lie. Heist's are borrowed for some.</summary>
        static readonly Dictionary<string, (string texture, float smooth, float metal, float sort)> Table = new Dictionary<string, (string, float, float, float)>
        {
            ["Carpet"] = ("Den/Carpet", 0.04f, 0f, 0f), ["Wallpaper"] = ("Den/Wallpaper", 0.16f, 0f, 0f), ["Plaid"] = ("Den/Plaid", 0.06f, 0f, 0f),
            ["Rug"] = ("Den/Rug", 0.05f, 0f, 1f), ["Quilt"] = ("Den/Quilt", 0.06f, 0f, 1f), ["Decal"] = ("Den/Decals", 0.45f, 0f, 1f), ["Paper"] = ("Den/Posters", 0.3f, 0f, 1f), ["Film"] = ("Den/Films", 0.3f, 0f, 1f), ["Print"] = ("Den/Prints", 0.1f, 0f, 1f), ["Card"] = ("Den/Cards", 0.35f, 0f, 1f), ["Page"] = ("Den/Shop", 0.5f, 0f, 1f), ["Stock"] = ("Den/Furniture", 0.35f, 0f, 1f), ["Ad"] = ("Den/ArcadeAd", 0.35f, 0f, 1f),
            ["Panel"] = ("Heist/Wood", 0.42f, 0f, 0f), ["Wood"] = ("Heist/Wood", 0.55f, 0f, 0f), ["Steel"] = ("Heist/Metal", 0.6f, 0.85f, 0f), ["Leather"] = ("Heist/Leather", 0.45f, 0f, 0f),
            ["Plastic"] = ("Heist/Smooth", 0.55f, 0f, 0f), ["Gloss"] = ("Heist/Smooth", 0.9f, 0f, 0f), ["Rubber"] = ("Heist/Smooth", 0.3f, 0f, 0f), ["Paint"] = ("Heist/Smooth", 0.6f, 0f, 0f),
            ["Cloth"] = ("Heist/Fabric", 0.06f, 0f, 0f), ["Hair"] = ("Den/Hair", 0.42f, 0f, 0f), ["Skin"] = ("Heist/Plaster", 0.4f, 0f, 0f), ["Plaster"] = ("Heist/Plaster", 0.18f, 0f, 0f), ["Floor"] = ("Heist/Concrete", 0.42f, 0f, 0f), ["Felt"] = ("Heist/Fabric", 0.04f, 0f, 0f),
            ["Stone"] = ("Heist/Stone", 0.12f, 0f, 0f), ["Mirror"] = ("Heist/Smooth", 1f, 1f, 0f), ["Glow"] = ("Heist/Smooth", 0.5f, 0f, 0f), ["Shade"] = ("Heist/Fabric", 0.05f, 0f, 0f), ["Sky"] = ("Heist/Smooth", 0f, 0f, 1f), ["Ware"] = ("Den/Ware", 0.5f, 0f, 1f), ["Masks"] = ("Den/Masks", 1f, 0f, 0.75f),
        };

        /// <summary>What an item of clothing is made of, if it isn't plain: texture, how often it repeats, smoothness, metalness, sort. people.py has the same.</summary>
        static readonly Dictionary<string, (string texture, float times, float smooth, float metal, float sort)> Cloths = new Dictionary<string, (string, float, float, float, float)>
        {
            ["Stripes"] = ("Den/Stripes", 1f, 0.06f, 0f, 2f), ["Plaid"] = ("Den/Plaid", 0.444f, 0.06f, 0f, 1f), ["Denim"] = ("Den/Denim", 1.6f, 0.08f, 0f, 0f),
            ["Jazz"] = ("Den/Jazz", 0.3f, 0.35f, 0f, 1f), ["Shiny"] = ("Heist/Metal", 0.4f, 0.75f, 0.9f, 0f),
            ["TieDye"] = ("Den/TieDye", 0.36f, 0.08f, 0f, 1f), ["Camo"] = ("Den/Camo", 0.42f, 0.06f, 0f, 1f), ["Leopard"] = ("Den/Leopard", 0.45f, 0.12f, 0f, 1f), ["Knit"] = ("Den/Knit", 0.5f, 0.05f, 0f, 1f),
            ["Checker"] = ("Den/Checker", 1.45f, 0.2f, 0f, 2f), ["Slips"] = ("Den/Checker", 2.9f, 0.2f, 0f, 2f), ["Tartan"] = ("Den/Tartan", 0.8f, 0.05f, 0f, 2f), ["Cow"] = ("Den/Cow", 9f, 0.55f, 0f, 2f),
        };

        static readonly Dictionary<string, Material> still = new Dictionary<string, Material>(), moving = new Dictionary<string, Material>();
        static Shader solid, screen, glass;
        static readonly int lampsAt = Shader.PropertyToID("_DenLampOf"), airs = Shader.PropertyToID("_DenRoomOf"), roomLamps = Shader.PropertyToID("_DenRoomLampOf"), porchAt = Shader.PropertyToID("_DenPorch"), tv = Shader.PropertyToID("_DenTv"), tv2 = Shader.PropertyToID("_DenTv2"), count = Shader.PropertyToID("_DenCount"), balls = Shader.PropertyToID("_DenBalls"), boxes = Shader.PropertyToID("_DenBox");

        static Shader Load(string name)
        {
            var s = Resources.Load<Shader>("Den/" + name);
            if (s != null) return s;
            Debug.LogError("Missing shader: Resources/Den/" + name);
            return Make.LitBase.shader;
        }

        static void Shaders()
        {
            if (solid == null) { solid = Load("Den"); screen = Load("DenScreen"); glass = Load("DenGlass"); }
        }

        /// <summary>Hands the shaders the light that was baked. Again whenever the room comes back.</summary>
        public static void Relight()
        {
            for (int i = 0; i < Baked.Length; i++)
            {
                if (light[i] == null) light[i] = Resources.Load<Texture2D>("Den/" + Baked[i]);
                Shader.SetGlobalTexture("_Den" + Baked[i], light[i]);
            }
        }

        /// <summary>The lighting that never changes.</summary>
        public static void Prepare()
        {
            Shaders();
            Relight();
            Bedroom(Den.Sim.Plan.Start, none, none, 0);
            Glows(none, none);
            Moved(room0, room0, 0, room0, room0, 0);
            Garage(false); Attic(false); Pool(pool); Stow(heap, heap, 0);
            DenWormhole.Reset();
            Shader.SetGlobalVector(stage, Vector4.zero); // the editor keeps it when the game is stopped during a face-off, and the whole house would be lit red and blue the next time
        }

        static readonly int stage = Shader.PropertyToID("_DenStage"), garage = Shader.PropertyToID("_DenGarage"), attic = Shader.PropertyToID("_DenAttic"), poolAt = Shader.PropertyToID("_DenPool");
        static readonly Vector4[] pool = new Vector4[OnTable];
        /// <summary>Whether the next picture is one of the garage (see DenDoor.cginc).</summary>
        public static void Garage(bool looks) => Shader.SetGlobalFloat(garage, looks ? 1f : 0f);
        /// <summary>And of the attic over it. Then the other one has to be told so too.</summary>
        public static void Attic(bool looks) => Shader.SetGlobalFloat(attic, looks ? 1f : 0f);
        /// <summary>The most things on the table in the garage that leave a shade there. Den.cginc has the same.</summary>
        public const int OnTable = 24;
        /// <summary>What lies on the table in the garage, so many at most: x and z are where it touches that, y is how far its shade reaches, and w is 1 if it's there.</summary>
        public static void Pool(Vector4[] at) => Shader.SetGlobalVectorArray(poolAt, at);

        static readonly int stowed = Shader.PropertyToID("_DenStowed"), stowAt = Shader.PropertyToID("_DenStowAt"), stowHalf = Shader.PropertyToID("_DenStowHalf");
        /// <summary>The most things on the basement's floor that leave a shade there. Den.cginc has the same.</summary>
        public const int Piles = 16;
        static readonly Vector4[] heap = new Vector4[Piles];
        /// <summary>What stands on the basement's floor, in the same numbers as for Bedroom.</summary>
        public static void Stow(Vector4[] at, Vector4[] half, int n) { Shader.SetGlobalVectorArray(stowAt, at); Shader.SetGlobalVectorArray(stowHalf, half); Shader.SetGlobalFloat(stowed, n); }

        /// <summary>The light that was baked: the house's, the yard's, the garage's, the attic's and the basement's.</summary>
        static readonly string[] Baked = { "Lamps", "Lamps1", "Lamps2", "Night", "Extra", "Around", "Bare", "YardLight", "GarageLamp", "GarageNight", "AtticLight", "AtticAround", "BasementLamp", "BasementNight" };
        /// <summary>Those pictures. Kept here, or Unity takes them for unused after a match and unloads them: the room comes back flat and far too bright.</summary>
        static readonly Texture2D[] light = new Texture2D[Baked.Length];

        static readonly int fire = Shader.PropertyToID("_DenHearth");
        /// <summary>How high the fire burns right now, about 1.</summary>
        public static void Fire(float high) => Shader.SetGlobalFloat(fire, high);

        /// <summary>What isn't where it was when the light was baked: the boxes that things have left, and the ones they're in now. The same numbers as for Bedroom, so many of each at most (see Den.cginc).</summary>
        public const int Moves = 24;
        static readonly Vector4[] room0 = new Vector4[Moves];
        static readonly int moved = Shader.PropertyToID("_DenMoved"), leftAt = Shader.PropertyToID("_DenLeftAt"), leftHalf = Shader.PropertyToID("_DenLeftHalf"), putAt = Shader.PropertyToID("_DenPutAt"), putHalf = Shader.PropertyToID("_DenPutHalf");
        public static void Moved(Vector4[] left, Vector4[] leftSize, int gone, Vector4[] put, Vector4[] putSize, int here)
        {
            Shader.SetGlobalVectorArray(leftAt, left); Shader.SetGlobalVectorArray(leftHalf, leftSize);
            Shader.SetGlobalVectorArray(putAt, put); Shader.SetGlobalVectorArray(putHalf, putSize);
            Shader.SetGlobalVector(moved, new Vector4(gone, here));
        }

        static readonly int dyes = Shader.PropertyToID("_DenDye");
        static readonly Vector4[] dye = new Vector4[Den.Sim.Decor.Surfaces];
        /// <summary>What colours the wallpaper, the trim and the boards have been painted: see Dyed in Den.cginc.</summary>
        public static void Paint(Den.Sim.Decor all)
        {
            for (int i = 0; i < dye.Length; i++)
            {
                var c = Rgb(all.Paint[i] ?? 0);
                dye[i] = new Vector4(c.r, c.g, c.b, all.Paint[i].HasValue ? 1f : 0f);
            }
            Shader.SetGlobalVectorArray(dyes, dye);
        }

        static readonly int bed = Shader.PropertyToID("_DenBed"), stands = Shader.PropertyToID("_DenStands"), standAt = Shader.PropertyToID("_DenStandAt"), standHalf = Shader.PropertyToID("_DenStandHalf"), glowAt = Shader.PropertyToID("_DenGlowAt"), glows = Shader.PropertyToID("_DenGlows");
        static readonly Vector4[] none = new Vector4[Stands];

        /// <summary>How the bedroom is built, and what stands in it: the middle of each with its turn in radians, and half its size. So many of them at most (see Den.cginc).</summary>
        public const int Stands = 32;
        public static void Bedroom(Den.Sim.Plan room, Vector4[] at, Vector4[] half, int n)
        {
            Shader.SetGlobalVector(bed, new Vector4(room.Left, room.Near, room.Lamp.x, room.Lamp.y));
            Shader.SetGlobalVectorArray(standAt, at); Shader.SetGlobalVectorArray(standHalf, half); Shader.SetGlobalFloat(stands, n);
        }

        /// <summary>The little lights in there: where, and how bright.</summary>
        public const int Lights = 8;
        static readonly Vector4[] lightAt = new Vector4[Lights], lightOf = new Vector4[Lights];
        public static void Glows(Vector4[] at, Vector4[] of)
        {
            System.Array.Copy(at, lightAt, Lights); System.Array.Copy(of, lightOf, Lights);
            Shader.SetGlobalVectorArray(glowAt, lightAt); Shader.SetGlobalVectorArray(glows, lightOf);
        }

        /// <summary>How strong a lamp's bulb looks right now.</summary>
        public static float Bulb(Den.Sim.Lamp lamp) => bulbs[(int)lamp].w;

        const float Exposure = 1.9f;

        /// <summary>How a room looks at one setting of its dimmer.</summary>
        struct Mood
        {
            public float Lamps, Night, Screen; // how strong the light is, next to Exposure
            public float Fall, Gain;           // how much faster it falls off than it really does, and what makes up for that
            public float Bulbs, Mirrors;
            public Vector3 Warm;

            public static Mood Mix(Mood a, Mood b, float t) => new Mood
            {
                Lamps = Mathf.Lerp(a.Lamps, b.Lamps, t), Night = Mathf.Lerp(a.Night, b.Night, t), Screen = Mathf.Lerp(a.Screen, b.Screen, t),
                Fall = Mathf.Lerp(a.Fall, b.Fall, t), Gain = Mathf.Lerp(a.Gain, b.Gain, t),
                Bulbs = Mathf.Lerp(a.Bulbs, b.Bulbs, t), Mirrors = Mathf.Lerp(a.Mirrors, b.Mirrors, t), Warm = Vector3.Lerp(a.Warm, b.Warm, t),
            };
        }

        // Off, cosy and all the way up. Cosy was fitted to the picture that Art/Den/look.py room draws in Blender.
        static readonly Mood
            Off = new Mood { Lamps = 0f, Night = 0.20f, Screen = 0.55f, Fall = 0.9f, Gain = 0.62f, Bulbs = 0.3f, Mirrors = 0.6f, Warm = new Vector3(1.6f, 0.95f, 0.5f) },
            Cosy = new Mood { Lamps = 0.08f, Night = 0.11f, Screen = 0.5f, Fall = 1.1f, Gain = 0.6f, Bulbs = 0.5f, Mirrors = 0.7f, Warm = new Vector3(1.5f, 1f, 0.62f) },
            Full = new Mood { Lamps = 0.25f, Night = 0.30f, Screen = 0.8f, Fall = 0.35f, Gain = 0.95f, Bulbs = 0.85f, Mirrors = 0.8f, Warm = new Vector3(1.05f, 1f, 0.95f) };

        static Mood At(float lamps)
        {
            const float mid = Den.Sim.Dimmer.Cosy;
            return lamps < mid ? Mood.Mix(Off, Cosy, lamps / mid) : Mood.Mix(Cosy, Full, (lamps - mid) / (1f - mid));
        }

        /// <summary>How many lamps there are to switch: Den.Sim.Lamp says which. The first two and the fan's share the living room, and each of the others has a room to itself.</summary>
        public const int Lamps = 9;
        const float Tall = 0.6f; // how much of the light of the living room's two lamps is the floor lamp's
        const float High = 0.35f; // and how much of all of it comes from under the ceiling fan
        /// <summary>Which lamp each room but that one has, in the order of _DenRoomOf in Den.cginc.</summary>
        static int Of(int room) => room < 6 ? room + 1 : (int)Den.Sim.Lamp.Cellar;
        /// <summary>How light it is in the living room. The two lamps alone can do that, and the fan's nearly.</summary>
        static float Living(float[] lamps) => Mathf.Max(Mathf.Lerp(lamps[1], lamps[0], Tall), lamps[(int)Den.Sim.Lamp.Fan] * 0.85f);
        /// <summary>
        /// How many the shaders have room for (Den.cginc). Unity keeps a global array as long as it was the first time it was set, until the editor is started again: when a lamp was
        /// added to arrays that just fitted, it stayed dark there, whatever its switch did. If this ever has to grow, give the three arrays new names.
        /// </summary>
        const int Room = 16;
        static readonly Vector4[] bulbs = new Vector4[Room], rooms = new Vector4[Room], roomLight = new Vector4[Room];
        static readonly float[] same = new float[Lamps];

        /// <summary>How bright each of the lamps is, 0 to 1, what light the big TV and the small one give, and the porch.</summary>
        public static void Light(float[] lamps, Vector3 big, Vector3 small, float porch)
        {
            for (int i = 0; i < Lamps; i++)
            {
                var m = At(lamps[i]);
                bulbs[i] = m.Warm * (m.Lamps * Exposure);
                bulbs[i].w = m.Bulbs * Mathf.Clamp01(lamps[i] * 20f);
            }
            for (int i = 0; i < Lamps - 2; i++)
            {
                // How well you see in the dark, and what else there is to see by, goes by how light it is in there.
                var m = At(i > 0 ? lamps[Of(i)] : Living(lamps));
                rooms[i] = new Vector4(m.Night * Exposure, m.Screen * Exposure, m.Fall, m.Gain);
                roomLight[i] = i > 0 ? bulbs[Of(i)] : Vector4.Lerp(Vector4.Lerp(bulbs[1], bulbs[0], Tall), bulbs[(int)Den.Sim.Lamp.Fan], High);
                roomLight[i].w = (0.25f * m.Night + 0.75f * m.Lamps) * Exposure * m.Mirrors;
            }
            Shader.SetGlobalVectorArray(lampsAt, bulbs);
            Shader.SetGlobalVectorArray(airs, rooms);
            Shader.SetGlobalVectorArray(roomLamps, roomLight);
            Shader.SetGlobalFloat(porchAt, porch * Exposure);
            Shader.SetGlobalVector(tv, big);
            Shader.SetGlobalVector(tv2, small);
        }

        /// <summary>All of them alike.</summary>
        public static void Light(float lamps, Vector3 big, Vector3 small, float porch)
        {
            for (int i = 0; i < Lamps; i++) same[i] = lamps;
            Light(same, big, small, porch);
        }

        /// <summary>The light that falls out of the fridge and out of the microwave, 0 to 1.</summary>
        public static void Boxes(float fridge, float micro) => Shader.SetGlobalVector(boxes, new Vector4(fridge, micro));

        /// <summary>What keeps light off the floor: this many balls at most (see Den.cginc).</summary>
        public const int Balls = 28;
        public static void Shade(Vector4[] all, int n) { Shader.SetGlobalVectorArray(balls, all); Shader.SetGlobalFloat(count, n); }

        static void Picture(Material m, string slot, string name)
        {
            var t = Resources.Load<Texture2D>(name);
            if (t != null) m.SetTexture(slot, t); // or it keeps the shader's own
        }

        public static Material Get(string name, bool room)
        {
            var all = room ? still : moving;
            if (all.TryGetValue(name, out var m) && m != null) return m;
            Shaders();
            if (name == "Screen")
            {
                m = new Material(screen) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                m.SetFloat("_Show", 2f); // the arcade's, switched off; the TVs and a cabinet that's on get their own
                return all[name] = m;
            }
            if (!Table.TryGetValue(name, out var row)) row = ("Heist/Smooth", 0.5f, 0f, 0f);
            m = new Material(solid) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            Picture(m, "_Main", row.texture);
            if (name != "Mirror") Picture(m, "_Bumps", row.texture + "Bumps");
            m.SetVector("_Look", new Vector4(row.smooth, row.metal, row.sort, name == "Glow" ? 1f : name == "Shade" ? 2f : name == "Print" ? 3f : name == "Sky" ? 4f : 0f));
            m.SetFloat("_Still", room ? 1f : 0f);
            m.SetFloat("_Dye", name == "Wallpaper" ? 1f : name == "Panel" ? 2f : 0f);
            m.SetColor("_Glow", new Color(0f, 0f, 0f, name == "Glow" ? 2.6f : name == "Sky" ? 0.75f : 1f));
            return all[name] = m;
        }

        /// <summary>How much a thing belongs to the room (_Still in Den.shader): the bedroom itself, and what stands in there.</summary>
        public const float Shell = 0.3f, Standing = 0.2f;
        /// <summary>One of the room's own things that has been moved: it can't have its baked light any more, but its lamps still hang on the light switch.</summary>
        public const float Loose = 0.15f;
        /// <summary>The front door, and what's in front of it: where the wormhole is they aren't there (Torn in Worm.cginc).</summary>
        public const float Leaf = 0.03f;
        /// <summary>What was hidden behind one of those when the light was baked.</summary>
        public const float Hidden = 0.6f;

        /// <summary>The yard, which has a baked light of its own.</summary>
        public const float Outdoors = 2f;
        /// <summary>The garage, which has one too.</summary>
        public const float Parked = 3f;
        /// <summary>And so does the attic.</summary>
        public const float Aloft = 4f;
        /// <summary>And the basement.</summary>
        public const float Buried = 5f;

        /// <summary>Solid gold, whatever it was before. Its shade is in the renderer's own colour: see DenKid.Gild.</summary>
        public static Material Gold()
        {
            if (moving.TryGetValue("Gold", out var m) && m != null) return m;
            m = new Material(Get("Steel", false)) { name = "Gold", hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.SetVector("_Look", new Vector4(0.62f, 0.85f, 0f, -1f));
            return moving["Gold"] = m;
        }

        static Material pane;
        /// <summary>Glass that you see through: the sliding door's.</summary>
        static Material Pane()
        {
            if (pane != null) return pane;
            Shaders();
            return pane = new Material(glass) { name = "Glass", hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        /// <summary>The same for the bedroom, where nothing is baked, for what has been moved, and for the yard.</summary>
        public static Material Get(string name, float still)
        {
            if (name == "Pane") name = "Sky"; // a window that you look out of
            if (name == "Glass") return Pane();
            if (name == "Sky" && still < Outdoors && still != Leaf || name == "Screen") return Get(name, false);
            string key = name + still;
            if (moving.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Get(name, false)) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.SetFloat("_Still", still);
            return moving[key] = m;
        }

        /// <summary>For a screen that the game draws on itself.</summary>
        public static Material Display(Texture picture)
        {
            var m = new Material(Get("Paint", Standing)) { name = "Display", hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.SetTexture("_Main", picture);
            m.SetTexture("_Bumps", null);
            m.SetVector("_Look", new Vector4(0.6f, 0f, 1f, 0f));
            return m;
        }

        static readonly Dictionary<Material, Material> theirs = new Dictionary<Material, Material>();

        /// <summary>Somebody else's material, as near as the room's own shader gets: it's the only one that knows what light is on in here.</summary>
        public static Material Like(Material of)
        {
            if (of == null) return Get("Plastic", Standing);
            if (theirs.TryGetValue(of, out var m) && m != null) return m;
            m = new Material(Get("Paint", Standing)) { name = of.name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            string First(params string[] names) => System.Array.Find(names, of.HasProperty); // the old names, and those of the newer pipelines
            float Number(float or, params string[] names) => First(names) is string n ? Mathf.Clamp01(of.GetFloat(n)) : or;
            string picture = First("_MainTex", "_BaseMap", "_BaseColorMap", "_BaseColorTexture"), colour = First("_Color", "_BaseColor", "_BaseColorFactor"), bumps = First("_BumpMap", "_NormalMap", "_NormalTexture"), shines = First("_EmissionColor", "_EmissiveColor", "_EmissiveFactor");
            m.SetTexture("_Main", picture != null && of.GetTexture(picture) is Texture t && t != null ? t : Texture2D.whiteTexture);
            m.SetTexture("_Bumps", bumps != null ? of.GetTexture(bumps) : null);
            if (picture != null) { Vector2 size = of.GetTextureScale(picture), from = of.GetTextureOffset(picture); m.SetVector("_Cell", new Vector4(size.x, size.y, from.x, from.y)); }
            m.SetColor("_Tint", colour != null ? of.GetColor(colour) : Color.white);
            m.SetColor("_Trim", colour != null ? of.GetColor(colour) : Color.white);
            bool holes = of.IsKeywordEnabled("_ALPHATEST_ON") || of.IsKeywordEnabled("_ALPHABLEND_ON") || of.renderQueue >= 2450;
            m.SetVector("_Look", new Vector4(Number(0.4f, "_Glossiness", "_Smoothness"), Number(0f, "_Metallic"), 1f, holes ? 3f : 0f));
            var glow = shines != null && of.IsKeywordEnabled("_EMISSION") ? of.GetColor(shines) : Color.black;
            m.SetColor("_Glow", new Color(glow.r, glow.g, glow.b, 1f));
            return theirs[of] = m;
        }

        /// <summary>What a piece of clothing with this pattern is made of.</summary>
        public static Material Cloth(string pattern)
        {
            if (pattern == null || !Cloths.TryGetValue(pattern, out var row)) return Get("Cloth", false);
            if (moving.TryGetValue(pattern + " cloth", out var m) && m != null) return m;
            m = new Material(Get("Cloth", false)) { name = pattern + " cloth", hideFlags = HideFlags.DontUnloadUnusedAsset };
            Picture(m, "_Main", row.texture);
            Picture(m, "_Bumps", row.texture + "Bumps");
            m.SetVector("_Look", new Vector4(row.smooth, row.metal, row.sort, 0f));
            m.SetVector("_Cell", new Vector4(row.times, row.times, 0f, 0f));
            return moving[pattern + " cloth"] = m;
        }

        /// <summary>The TV's glass: a material that only it has.</summary>
        public static Material Screen()
        {
            Shaders();
            var m = new Material(screen) { name = "TV", hideFlags = HideFlags.DontUnloadUnusedAsset };
            Picture(m, "_Menu", "Den/Tv/Sky");
            return m;
        }

        /// <summary>What's around the players in the face-off: see DenStage.shader for the parts.</summary>
        public static Material Stage(int part)
        {
            var m = new Material(Load("DenStage")) { name = "Face-off " + part, hideFlags = HideFlags.DontUnloadUnusedAsset, renderQueue = part == 0 ? 1000 : part == 1 ? 1500 : part == 3 ? 2900 : 3000 };
            m.SetFloat("_Part", part);
            m.SetFloat("_From", (float)(part == 1 ? UnityEngine.Rendering.BlendMode.SrcAlpha : UnityEngine.Rendering.BlendMode.One));
            m.SetFloat("_To", (float)(part == 0 ? UnityEngine.Rendering.BlendMode.Zero : part == 1 || part > 2 ? UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : UnityEngine.Rendering.BlendMode.One));
            return m;
        }

        /// <summary>Where a card's face is on Cards.png: its number as in CardGame, and after those the back. base.py has the same: nine in a row, 227 x 317 each.</summary>
        public static Vector4 CardAt(int card)
        {
            const float sheet = 2048f, wide = 227f, tall = 317f, inset = 3f;
            return new Vector4((wide - inset * 2f) / sheet, (tall - inset * 2f) / sheet, (card % 9 * wide + inset) / sheet, 1f - ((card / 9 + 1) * tall - inset) / sheet);
        }

        public static Color Rgb(uint hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);

        /// <summary>A new copy of a model, facing +z. room: it never moves, and its light is baked. still: or it's in the bedroom, or it's the yard.</summary>
        public static DenModel Add(string name, Transform parent, bool room = false, float still = 0f)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var source = Resources.Load<GameObject>("Den/" + name);
            var model = new DenModel(holder);
            if (source == null) { Debug.LogError("Missing model: Resources/Den/" + name); return model; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : "Body", made = cut > 0 ? r.name.Substring(cut + 1) : "Paint";
                r.sharedMaterial = still > 0f ? Get(made, still) : Get(part == "Sky" ? "Sky" : made, room);
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                model.Add(part, made, r);
                if (name == "Room" && (part.StartsWith("Under") || part.EndsWith("Rest"))) r.gameObject.SetActive(false); // behind what stands there: see DenDecor
            }
            return model;
        }
    }

    /// <summary>A model in the scene, and its parts by name.</summary>
    public sealed class DenModel
    {
        public readonly Transform Root;
        public readonly List<(string part, string made, Renderer r)> All = new List<(string, string, Renderer)>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static readonly int turned = Shader.PropertyToID("_Turned"), tint = Shader.PropertyToID("_Tint"), trim = Shader.PropertyToID("_Trim"), glow = Shader.PropertyToID("_Glow"), cell = Shader.PropertyToID("_Cell");

        public DenModel(Transform root) => Root = root;

        public void Add(string part, string made, Renderer r) => All.Add((part, made, r));

        /// <summary>Hangs a part on a joint: a new node at `at`, in the model's own space, that the part turns with.</summary>
        public Transform Joint(string part, Vector3 at, Transform under = null)
        {
            var joint = new GameObject(part).transform;
            joint.SetParent(Root, false);
            joint.localPosition = at;
            foreach (var (name, _, r) in All) if (name == part) r.transform.SetParent(joint, true);
            if (under != null) joint.SetParent(under, true);
            return joint;
        }

        public void Paint(Renderer r, Color main, Color second)
        {
            r.GetPropertyBlock(block);
            block.SetColor(tint, main);
            block.SetColor(trim, second);
            r.SetPropertyBlock(block);
        }

        /// <summary>How far round its left and right a part has been turned since its light was baked, in radians: that light goes along with it then (see Parked in Den.cginc).</summary>
        public void Turned(string part, float by)
        {
            foreach (var (name, _, r) in All)
            {
                if (name != part) continue;
                r.GetPropertyBlock(block);
                block.SetFloat(turned, by);
                r.SetPropertyBlock(block);
            }
        }

        /// <summary>How strong a lamp shines.</summary>
        public void Glow(string part, float strength)
        {
            foreach (var (name, made, r) in All)
            {
                if (name != part || made != "Glow") continue;
                r.GetPropertyBlock(block);
                block.SetColor(glow, new Color(0f, 0f, 0f, strength));
                r.SetPropertyBlock(block);
            }
        }

        /// <summary>Light that something solid gives off by itself, on top of what falls on it.</summary>
        public void Shine(Renderer r, Color c)
        {
            r.GetPropertyBlock(block);
            block.SetColor(glow, new Color(c.r, c.g, c.b, 1f));
            r.SetPropertyBlock(block);
        }

        /// <summary>The same for all of a part, lamps aside.</summary>
        public void Shine(string part, Color c) { foreach (var (name, made, r) in All) if (name == part && made != "Glow" && made != "Pane" && made != "Shade") Shine(r, c); }

        /// <summary>Which part of its picture it shows: how large, and where from.</summary>
        public void Place(Renderer r, Vector4 part)
        {
            r.GetPropertyBlock(block);
            block.SetVector(cell, part);
            r.SetPropertyBlock(block);
        }

        /// <summary>Which picture of a sheet of 4 x 2 a print shows. No print is 0, so the first one is number 8.</summary>
        public void Cell(Renderer r, int n)
        {
            n %= 8;
            r.GetPropertyBlock(block);
            block.SetVector(cell, new Vector4(0.25f, 0.5f, n % 4 * 0.25f, 0.5f - 0.5f * (n / 4)));
            r.SetPropertyBlock(block);
        }
    }
}
