using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Helpers for building scenario worlds from code (no prefabs or art needed).
/// Everything made here is understood by the online Mirror, so it shows up for the joiner too.
/// </summary>
public static class Make
{
    public static readonly Color[] PlayerColors =
    {
        new Color(1.00f, 0.36f, 0.32f), // Player 1: red
        new Color(0.28f, 0.62f, 1.00f), // Player 2: blue
    };

    /// <summary>Everybody's colour in the living room, by their number there. In a match it's red against blue, whoever plays.</summary>
    public static readonly Color[] GuestColors =
    {
        PlayerColors[0], PlayerColors[1],
        new Color(0.30f, 0.80f, 0.42f), // Player 3: green
        new Color(0.72f, 0.45f, 1.00f), // Player 4: purple
    };

    /// <summary>Who plays as Player 1 and as Player 2, by their number in the living room.</summary>
    public static readonly int[] Seats = { 0, 1 };

    public static string PlayerName(int p) => p == 1 && Bot.Active ? "Bot" : "Player " + (Seats[p] + 1);

    public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
    public static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
    public static Color Vary(Color c, float amount) => Shade(c, 1f + Random.Range(-amount, amount));

    // ---------- 3D ----------

    static Material litBase;
    /// <summary>
    /// What everything lit is copied from. Primitives come with Unity's own default material, but builds leave that out
    /// when only code uses it and they turn pink. This one is in Resources, so it and its shader are always built in.
    /// </summary>
    public static Material LitBase
    {
        get
        {
            if (litBase == null) litBase = Resources.Load<Material>("Lit");
            if (litBase == null) litBase = new Material(Shader.Find("Standard"));
            return litBase;
        }
    }

    /// <summary>A new lit material. LitEmissive.mat in Resources keeps the "_EMISSION" version of it in builds.</summary>
    public static Material Lit(Color color) => new Material(LitBase) { color = color };

    /// <summary>Use instead of GameObject.CreatePrimitive, which is pink in builds (see LitBase).</summary>
    public static GameObject Shape(PrimitiveType type)
    {
        var go = GameObject.CreatePrimitive(type);
        go.GetComponent<Renderer>().sharedMaterial = LitBase;
        return go;
    }

    public static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color, string name = null, bool collider = true)
    {
        var go = Shape(type);
        if (name != null) go.name = name;
        if (!collider) StripCollider(go);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material.color = color;
        return go;
    }

    /// <summary>Just the collider of a primitive, for things whose looks come from an ArtModel.</summary>
    public static GameObject Solid(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (type == PrimitiveType.Cube) go.AddComponent<BoxCollider>();
        else if (type == PrimitiveType.Sphere) go.AddComponent<SphereCollider>().radius = 0.5f;
        else // Unity gives its cylinder a capsule too
        {
            var c = go.AddComponent<CapsuleCollider>();
            c.radius = 0.5f; c.height = 2f;
        }
        return go;
    }

    /// <summary>A collider-less, shadowless, unlit (self-lit) primitive: lamps, eyes, muzzle flashes, translucent FX.</summary>
    public static GameObject Glow(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color, string name = null)
    {
        var go = Prim(type, parent, pos, scale, color, name, collider: false);
        var r = go.GetComponent<Renderer>();
        r.material = Unlit(color);
        var mf = go.GetComponent<MeshFilter>();
        mf.sharedMesh = WhiteMesh(mf.sharedMesh, type); // Sprites/Default multiplies by vertex colour
        NoShadow(go);
        return go;
    }

    static readonly System.Collections.Generic.Dictionary<PrimitiveType, Mesh> whiteMeshes = new System.Collections.Generic.Dictionary<PrimitiveType, Mesh>();

    /// <summary>Copy of a primitive mesh with white vertex colours (name kept so Mirror recognises it).</summary>
    public static Mesh WhiteMesh(Mesh source, PrimitiveType type)
    {
        if (whiteMeshes.TryGetValue(type, out var m) && m != null) return m;
        m = Object.Instantiate(source);
        m.name = type.ToString();
        var colors = new Color[m.vertexCount];
        for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
        m.colors = colors;
        whiteMeshes[type] = m;
        return m;
    }

    /// <summary>Surface finish for lit materials: smoothness 0 = matte, 1 = glossy.</summary>
    public static GameObject Look(GameObject go, float smoothness, float metallic = 0f)
    {
        var m = go.GetComponent<Renderer>().material;
        m.SetFloat("_Glossiness", smoothness); // Built-in Standard
        m.SetFloat("_Smoothness", smoothness); // URP Lit
        m.SetFloat("_Metallic", metallic);
        return go;
    }

    public static GameObject NoShadow(GameObject go)
    {
        var r = go.GetComponent<Renderer>();
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go;
    }

    static Shader unlitShader;
    /// <summary>"Sprites/Default" is always included in builds, unlit and supports alpha — perfect for glow/FX.</summary>
    public static Material Unlit(Color color)
    {
        if (unlitShader == null) unlitShader = Shader.Find("Sprites/Default");
        return new Material(unlitShader) { color = color };
    }

    public static bool IsUnlit(Material m) => m != null && m.shader != null && m.shader.name == "Sprites/Default";

    public static void StripCollider(GameObject go)
    {
        var col = go.GetComponent<Collider>();
        if (col) Object.DestroyImmediate(col);
    }

    public static Light Sun(Transform parent, Color color, float intensity, Vector3 euler)
    {
        var go = new GameObject("Sun");
        go.transform.SetParent(parent, false);
        go.transform.rotation = Quaternion.Euler(euler);
        var light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = color;
        light.intensity = intensity;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = 0.8f;
        return light;
    }

    public static Light Sun(Transform parent) => Sun(parent, new Color(1f, 0.96f, 0.88f), 1.1f, new Vector3(50f, -30f, 0f));

    public static Light Lamp(Transform parent, Vector3 pos, Color color, float range, float intensity)
    {
        var go = new GameObject("Lamp");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = range;
        light.intensity = intensity;
        return light;
    }

    public static Camera Cam(Transform parent, string name, Color background)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = background;
        cam.depth = 0;
        cam.allowHDR = true; // lets bloom see how bright things really are
        go.AddComponent<PostFx>();
        return cam;
    }

    /// <summary>Built-in "TransparentFX" layer, used for things held right in front of a camera. Spot lights skip it.</summary>
    public const int HeldLayer = 1;

    /// <summary>
    /// Built-in layers for markers only one player should see: put them on PrivateLayer(owner) and take
    /// PrivateLayer(rival) out of each player's camera mask. Mirror doesn't send Player 1's to the joiner.
    /// </summary>
    public static int PrivateLayer(int player) => player == 0 ? 2 : 4; // "Ignore Raycast", "Water"

    /// <summary>A forward-facing cone of light (flashlights). Points along its local +Z.</summary>
    public static Light Spot(Transform parent, Vector3 pos, Color color, float range, float angle, float intensity)
    {
        var light = Lamp(parent, pos, color, range, intensity);
        light.type = LightType.Spot;
        light.spotAngle = angle;
        light.cullingMask = ~(1 << HeldLayer);
        light.shadows = LightShadows.Soft;
        light.shadowStrength = 0.9f;
        return light;
    }

    // ---------- backdrop (unlit, so fog doesn't swallow it) ----------

    /// <summary>Scatter stars over the upper sky at `distance`.</summary>
    public static void Stars(Transform parent, int count, float distance, float minElevation = 12f)
    {
        for (int i = 0; i < count; i++)
        {
            var dir = Quaternion.Euler(-Random.Range(minElevation, 80f), Random.Range(0f, 360f), 0) * Vector3.forward;
            float s = distance * Random.Range(0.0015f, 0.004f);
            var c = Color.Lerp(new Color(0.75f, 0.85f, 1f), new Color(1f, 0.92f, 0.8f), Random.value);
            Glow(PrimitiveType.Cube, parent, dir * distance, Vector3.one * s, Shade(c, Random.Range(0.5f, 1f)), "Star").transform.localRotation = Random.rotation;
        }
    }

    public static void Moon(Transform parent, Vector3 pos, float size, Color color)
    {
        Glow(PrimitiveType.Sphere, parent, pos * 1.02f, Vector3.one * size * 2.4f, UI.Alpha(color, 0.05f), "MoonHalo");
        Glow(PrimitiveType.Sphere, parent, pos * 1.01f, Vector3.one * size * 1.5f, UI.Alpha(color, 0.08f), "MoonHalo");
        Glow(PrimitiveType.Sphere, parent, pos, Vector3.one * size, color, "Moon");
    }

    /// <summary>Three-colour ambient light plus optional distance fog (fogDensity 0 = off).</summary>
    public static void Atmosphere(Color sky, Color equator, Color ground, Color fog, float fogDensity)
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = sky;
        RenderSettings.ambientEquatorColor = equator;
        RenderSettings.ambientGroundColor = ground;
        RenderSettings.fog = fogDensity > 0f;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fog;
        RenderSettings.fogDensity = fogDensity;
    }

    // ---------- 2D ----------

    static Sprite _square, _circle, _triangle;

    /// <summary>1x1 world-unit white square. Tint with SpriteRenderer.color, size with scale.</summary>
    public static Sprite Square => _square != null ? _square : (_square = BuildSprite(4, (x, y) => 1f));

    /// <summary>1-unit diameter anti-aliased white circle.</summary>
    public static Sprite Circle => _circle != null ? _circle : (_circle = BuildSprite(256, (x, y) =>
        Mathf.Clamp01((0.5f - new Vector2(x - 0.5f, y - 0.5f).magnitude) * 256f)));

    /// <summary>1x1 unit upward-pointing white triangle.</summary>
    public static Sprite Triangle => _triangle != null ? _triangle : (_triangle = BuildSprite(256, (x, y) =>
        Mathf.Clamp01((0.5f * (1f - y) - Mathf.Abs(x - 0.5f)) * 256f)));

    static Sprite BuildSprite(int size, System.Func<float, float, float> alpha)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, new Color(1, 1, 1, alpha((x + 0.5f) / size, (y + 0.5f) / size)));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    /// <summary>A plain sprite (no collider). `order` controls draw order: higher = in front.</summary>
    public static SpriteRenderer Sprite2D(Transform parent, Vector2 pos, Vector2 size, Color color, int order, Sprite sprite = null, string name = "Sprite")
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite != null ? sprite : Square;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    public static GameObject Box2D(Transform parent, Vector2 pos, Vector2 size, Color color, string name, bool collider = true, int order = 0)
    {
        var sr = Sprite2D(parent, pos, size, color, order, Square, name);
        if (collider) sr.gameObject.AddComponent<BoxCollider2D>();
        return sr.gameObject;
    }
}

/// <summary>Unity 6 renamed velocity -> linearVelocity. These keep the code working on both.</summary>
public static class PhysicsCompat
{
    public static Vector2 Vel(this Rigidbody2D rb)
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }

    public static void SetVel(this Rigidbody2D rb, Vector2 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }

    public static Vector3 Vel(this Rigidbody rb)
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }

    public static void SetVel(this Rigidbody rb, Vector3 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }
}
