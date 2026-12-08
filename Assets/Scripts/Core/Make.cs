using UnityEngine;

/// <summary>
/// Helpers for building scenario worlds from code (no prefabs or art needed).
/// Swap these for real assets whenever you like.
/// </summary>
public static class Make
{
    public static readonly Color[] PlayerColors =
    {
        new Color(0.95f, 0.35f, 0.30f), // Player 1: red
        new Color(0.30f, 0.60f, 1.00f), // Player 2: blue
    };

    public static string PlayerName(int p) => p == 0 ? "Player 1" : Bot.Active ? "Bot" : "Player 2";

    public static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color, string name = null)
    {
        var go = GameObject.CreatePrimitive(type);
        if (name != null) go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material.color = color;
        return go;
    }

    /// <summary>Removes the auto-added collider immediately (use when you want a different collider).</summary>
    public static void StripCollider(GameObject go)
    {
        var col = go.GetComponent<Collider>();
        if (col) Object.DestroyImmediate(col);
    }

    public static Light Sun(Transform parent)
    {
        var go = new GameObject("Sun");
        go.transform.SetParent(parent, false);
        go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        var light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        light.shadows = LightShadows.Soft;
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
        return cam;
    }

    // ---------- 2D ----------

    static Sprite _square;
    /// <summary>A 1x1 world-unit white square sprite. Tint with SpriteRenderer.color, size with scale.</summary>
    public static Sprite Square
    {
        get
        {
            if (_square == null)
            {
                var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
                tex.SetPixel(0, 0, Color.white);
                tex.Apply();
                _square = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            }
            return _square;
        }
    }

    public static GameObject Box2D(Transform parent, Vector2 pos, Vector2 size, Color color, string name, bool collider = true)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Square;
        sr.color = color;
        if (collider) go.AddComponent<BoxCollider2D>();
        return go;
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
}
