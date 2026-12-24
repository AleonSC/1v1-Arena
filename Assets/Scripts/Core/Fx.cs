using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cheap juice built from primitives/sprites (so it replicates online): debris bursts, tracers,
/// shockwaves, light flashes, camera shake, slow motion. Always parent effects under the scenario so
/// they're cleaned up. Particles are pooled: big fights spawn hundreds per second.
/// </summary>
public static class Fx
{
    /// <summary>3D debris: little cubes that fly out, tumble, fall and shrink away.</summary>
    public static void Burst(Transform parent, Vector3 pos, Color color, int count, float speed, float size,
                             float life = 0.6f, float gravity = 15f, bool glow = false, Vector3 bias = default)
    {
        for (int i = 0; i < count; i++)
        {
            var scale = Vector3.one * size * Random.Range(0.6f, 1.2f);
            var p = FxParticle.Get(glow ? FxParticle.Look.GlowCube : FxParticle.Look.LitCube, parent, pos, scale, glow ? color : Make.Vary(color, 0.15f));
            p.transform.rotation = Random.rotation;
            var dir = Random.onUnitSphere; dir.y = Mathf.Abs(dir.y);
            p.Velocity = (dir + bias).normalized * speed * Random.Range(0.4f, 1f);
            p.Gravity = gravity;
            p.Drag = 1.5f;
            p.Spin = Random.insideUnitSphere * 720f;
            p.Life = p.MaxLife = life * Random.Range(0.6f, 1f);
        }
    }

    /// <summary>2D puffs: circle sprites that drift out and fade.</summary>
    public static void Burst2D(Transform parent, Vector2 pos, Color color, int count, float speed, float size,
                               float life = 0.5f, float gravity = 0f, int order = 20, Vector2 bias = default)
    {
        for (int i = 0; i < count; i++)
        {
            float s = size * Random.Range(0.6f, 1.2f);
            var p = FxParticle.Get(FxParticle.Look.Puff, parent, pos, new Vector3(s, s, 1f), color);
            p.SetOrder(order);
            var dir = (Random.insideUnitCircle.normalized + bias).normalized;
            p.Velocity = dir * speed * Random.Range(0.4f, 1f);
            p.Gravity = gravity;
            p.Drag = 3f;
            p.Life = p.MaxLife = life * Random.Range(0.6f, 1f);
        }
    }

    /// <summary>A bright streak from `from` to `to` that thins out quickly.</summary>
    public static void Tracer(Transform parent, Vector3 from, Vector3 to, Color color, float width = 0.05f, float life = 0.08f)
    {
        var d = to - from;
        if (d.sqrMagnitude < 0.0001f) return;
        var p = FxParticle.Get(FxParticle.Look.GlowCube, parent, from + d * 0.5f, new Vector3(width, width, d.magnitude), color);
        p.transform.rotation = Quaternion.LookRotation(d);
        p.Life = p.MaxLife = life;
        p.EndScale = new Vector3(0, 0, d.magnitude);
    }

    /// <summary>A flat translucent disc that expands and fades (impacts, landings).</summary>
    public static void Shockwave(Transform parent, Vector3 pos, Color color, float startRadius, float endRadius, float life = 0.35f)
    {
        var p = FxParticle.Get(FxParticle.Look.GlowDisc, parent, pos, new Vector3(startRadius * 2, 0.02f, startRadius * 2), color);
        p.Life = p.MaxLife = life;
        p.EndScale = new Vector3(endRadius * 2, 0.02f, endRadius * 2);
        p.FadeAlpha = true;
    }

    /// <summary>A glowing ball that swells and fades (explosions).</summary>
    public static void Fireball(Transform parent, Vector3 pos, Color color, float startRadius, float endRadius, float life = 0.3f)
    {
        var p = FxParticle.Get(FxParticle.Look.GlowBall, parent, pos, Vector3.one * startRadius * 2f, color);
        p.Life = p.MaxLife = life;
        p.EndScale = Vector3.one * endRadius * 2f;
        p.FadeAlpha = true;
    }

    /// <summary>One slow floating mote (petals, ash, fireflies). Fades in size at both ends of its life.</summary>
    public static void Mote(Transform parent, Vector3 pos, Color color, Vector3 size, Vector3 velocity, float life, float spin = 90f)
    {
        var p = FxParticle.Get(FxParticle.Look.GlowCube, parent, pos, size, color);
        p.transform.rotation = Random.rotation;
        p.Velocity = velocity;
        p.Spin = Random.insideUnitSphere * spin;
        p.Life = p.MaxLife = life;
        p.Swell = true;
    }

    /// <summary>A soft cloud that spreads and thins out: smoke, dust, breath. `layer`: who can see it (see Make.PrivateLayer).</summary>
    public static void Smoke(Transform parent, Vector3 pos, Color color, float startSize, float endSize, float life, Vector3 velocity, float drag = 1f, int layer = 0)
    {
        var p = FxParticle.Get(FxParticle.Look.Smoke, parent, pos, Vector3.one * startSize, color);
        p.gameObject.layer = layer;
        p.transform.rotation = Random.rotation; // ragged in its own way
        p.Velocity = velocity;
        p.Drag = drag;
        p.EndScale = Vector3.one * endSize;
        p.FadeAlpha = true;
        p.Life = p.MaxLife = life * Random.Range(0.8f, 1.2f);
    }

    /// <summary>A soft point of light that shrinks away: embers, sparks, glints. Negative gravity rises.</summary>
    public static void Ember(Transform parent, Vector3 pos, Color color, float size, float life, Vector3 velocity, float gravity = 0f, int layer = 0)
    {
        var p = FxParticle.Get(FxParticle.Look.Glow, parent, pos, Vector3.one * size, color);
        p.gameObject.layer = layer;
        p.Velocity = velocity;
        p.Gravity = gravity;
        p.Drag = 1.2f;
        p.Life = p.MaxLife = life * Random.Range(0.7f, 1.2f);
    }

    /// <summary>A spray of embers.</summary>
    public static void Sparks(Transform parent, Vector3 pos, Color color, int count, float speed, float size, float life = 0.5f, float gravity = 9f)
    {
        for (int i = 0; i < count; i++)
        {
            var dir = Random.onUnitSphere; dir.y = Mathf.Abs(dir.y);
            Ember(parent, pos, color, size * Random.Range(0.5f, 1.2f), life, dir * speed * Random.Range(0.3f, 1f), gravity);
        }
    }

    const int MaxStains = 40;
    static readonly Queue<FxParticle> stains = new Queue<FxParticle>(); // oldest first

    /// <summary>A flat stain left on the ground. Only the newest few dozen are kept.</summary>
    public static void Stain(Transform parent, Vector3 pos, Color color, float radius, float life = 12f)
    {
        while (stains.Count > 0 && (stains.Peek() == null || !stains.Peek().gameObject.activeSelf)) stains.Dequeue();
        if (stains.Count >= MaxStains) stains.Dequeue().Recycle();
        var scale = new Vector3(radius * 2f, 0.004f, radius * 2f * Random.Range(0.6f, 1f));
        var p = FxParticle.Get(FxParticle.Look.LitDisc, parent, pos, scale, Make.Vary(color, 0.2f));
        p.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        p.Life = p.MaxLife = life;
        p.HoldScale = true;
        stains.Enqueue(p);
    }

    /// <summary>A point light that flares and dies (explosions, big hits).</summary>
    public static void Flash(Transform parent, Vector3 pos, Color color, float range, float intensity, float life = 0.25f)
    {
        var light = Make.Lamp(parent, pos, color, range, intensity);
        light.transform.position = pos;
        light.gameObject.AddComponent<FxFlash>().Life = life;
    }

    public static void Shake(Component camera, float amount)
    {
        if (camera == null) return;
        var s = camera.GetComponent<CameraShake>();
        if (s == null) s = camera.gameObject.AddComponent<CameraShake>();
        s.Add(amount);
    }
}

/// <summary>Hit-stop and slow motion. GameManager applies the result to Time.timeScale every frame.</summary>
public static class SlowMo
{
    static float left, scale = 1f;

    /// <summary>Run at `timeScale` for `seconds` of real time. The strongest slowdown wins.</summary>
    public static void Play(float timeScale, float seconds)
    {
        if (left > 0f && scale < timeScale) return;
        scale = timeScale;
        left = seconds;
    }

    public static float Step(float realDt)
    {
        left -= realDt;
        return left > 0f ? scale : 1f;
    }

    public static void Clear() { left = 0f; scale = 1f; }
}

public class FxParticle : MonoBehaviour
{
    public enum Look { LitCube, GlowCube, GlowDisc, GlowBall, LitDisc, Puff, Glow, Smoke }

    public Vector3 Velocity, Spin, StartScale, EndScale;
    public float Gravity, Drag, Life, MaxLife;
    /// <summary>FadeAlpha: fade out. Swell: grow in and shrink out. HoldScale: stay full size until the very end.</summary>
    public bool FadeAlpha, Swell, HoldScale;
    public Look Shape { get; private set; }

    static readonly Stack<FxParticle>[] pools = NewPools();
    static Stack<FxParticle>[] NewPools()
    {
        var p = new Stack<FxParticle>[8];
        for (int i = 0; i < p.Length; i++) p[i] = new Stack<FxParticle>();
        return p;
    }

    Renderer rend;
    SpriteRenderer sprite;
    Color baseColor;

    /// <summary>A reset particle at `pos` that shrinks to nothing; the caller sets motion and Life.</summary>
    public static FxParticle Get(Look shape, Transform parent, Vector3 pos, Vector3 scale, Color color)
    {
        FxParticle p = null;
        var pool = pools[(int)shape];
        while (p == null && pool.Count > 0) p = pool.Pop(); // skips ones destroyed with their round
        if (p == null) p = Create(shape, parent);
        else
        {
            p.transform.SetParent(parent, false);
            Mirror.Renew(p.gameObject); // online: a new particle, not the old one gliding across the map
            p.gameObject.SetActive(true);
            p.gameObject.layer = 0;
        }

        var t = p.transform;
        t.position = pos;
        t.rotation = Quaternion.identity;
        t.localScale = p.StartScale = scale;
        p.EndScale = Vector3.zero;
        p.Velocity = p.Spin = Vector3.zero;
        p.Gravity = p.Drag = 0f;
        p.Life = p.MaxLife = 0.5f;
        p.FadeAlpha = p.Swell = p.HoldScale = false;
        p.baseColor = color;
        p.SetColor(color);
        return p;
    }

    static FxParticle Create(Look shape, Transform parent)
    {
        GameObject go;
        switch (shape)
        {
            case Look.LitCube: go = Make.NoShadow(Make.Prim(PrimitiveType.Cube, parent, Vector3.zero, Vector3.one, Color.white, "Fx", collider: false)); break;
            case Look.LitDisc: go = Make.Look(Make.NoShadow(Make.Prim(PrimitiveType.Cylinder, parent, Vector3.zero, Vector3.one, Color.white, "Fx", collider: false)), 0.75f); break;
            case Look.GlowCube: go = Make.Glow(PrimitiveType.Cube, parent, Vector3.zero, Vector3.one, Color.white, "Fx"); break;
            case Look.GlowDisc: go = Make.Glow(PrimitiveType.Cylinder, parent, Vector3.zero, Vector3.one, Color.white, "Fx"); break;
            case Look.Glow: go = Looks.Glow(parent, Vector3.zero, 1f, Color.white, "Fx"); break;
            case Look.Smoke: go = Looks.Effect(Looks.Kind.Smoke, parent, Vector3.zero, Vector3.one, Color.white, "Fx"); break;
            case Look.GlowBall: go = Make.Glow(PrimitiveType.Sphere, parent, Vector3.zero, Vector3.one, Color.white, "Fx"); break;
            default: go = Make.Sprite2D(parent, Vector2.zero, Vector2.one, Color.white, 20, Make.Circle, "Fx").gameObject; break;
        }
        var p = go.AddComponent<FxParticle>();
        p.Shape = shape;
        p.sprite = go.GetComponent<SpriteRenderer>();
        p.rend = go.GetComponent<Renderer>();
        return p;
    }

    public void SetOrder(int order) { if (sprite != null) sprite.sortingOrder = order; }

    void SetColor(Color c)
    {
        if (sprite != null) sprite.color = c; else rend.material.color = c;
    }

    public void Recycle()
    {
        if (!gameObject.activeSelf) return;
        gameObject.SetActive(false);
        pools[(int)Shape].Push(this);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        Life -= dt;
        if (Life <= 0f) { Recycle(); return; }

        Velocity.y -= Gravity * dt;
        Velocity *= 1f / (1f + Drag * dt);
        transform.position += Velocity * dt;
        if (Spin != Vector3.zero) transform.Rotate(Spin * dt, Space.World);

        float t = 1f - Life / MaxLife; // 0 → 1
        if (Swell) transform.localScale = StartScale * Mathf.Clamp01(Mathf.Min(t, 1f - t) * 5f);
        else if (HoldScale) transform.localScale = StartScale * Mathf.Clamp01(Mathf.Min(t * 60f, (1f - t) * 8f));
        else transform.localScale = Vector3.Lerp(StartScale, EndScale, FadeAlpha ? 1f - (1f - t) * (1f - t) : t * t);
        if (FadeAlpha || sprite != null)
        {
            var c = baseColor; c.a *= Shape == Look.Smoke ? (1f - t) * Mathf.Min(1f, t * 7f) : 1f - t;
            SetColor(c);
        }
    }

    void OnDestroy() { if (rend != null && sprite == null) Destroy(rend.sharedMaterial); }
}

/// <summary>Fades a light out, then removes it.</summary>
public class FxFlash : MonoBehaviour
{
    public float Life = 0.25f;
    float t, full;
    Light lamp;

    void Start() { lamp = GetComponent<Light>(); full = lamp.intensity; }

    void Update()
    {
        t += Time.deltaTime / Life;
        if (t >= 1f) { Destroy(gameObject); return; }
        lamp.intensity = full * (1f - t) * (1f - t);
    }
}

/// <summary>Keeps a box around this object filled with drifting motes.</summary>
public class MoteEmitter : MonoBehaviour
{
    public Vector3 Area = new Vector3(20, 6, 20), Size = Vector3.one * 0.05f, Wind = new Vector3(0.4f, -0.3f, 0.2f);
    public Color Color = UnityEngine.Color.white;
    public float PerSecond = 6f, Life = 6f, Wander = 0.3f;
    float due;

    void Update()
    {
        due += PerSecond * Time.deltaTime;
        for (; due >= 1f; due -= 1f)
        {
            var at = transform.position + new Vector3(Random.Range(-Area.x, Area.x), Random.Range(-Area.y, Area.y), Random.Range(-Area.z, Area.z)) * 0.5f;
            Fx.Mote(transform.parent, at, Color, Size * Random.Range(0.6f, 1.3f), Wind + Random.insideUnitSphere * Wander, Life * Random.Range(0.7f, 1.2f));
        }
    }
}

/// <summary>Makes a lamp and its bulb stutter now and then, like a failing street light.</summary>
public class Flicker : MonoBehaviour
{
    public Light Lamp;
    public GameObject[] Glows;
    float full, timer = 2f;
    bool dark;

    void Start() => full = Lamp.intensity;

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        dark = !dark;
        timer = dark ? Random.Range(0.03f, 0.12f) : Random.value < 0.6f ? Random.Range(0.04f, 0.15f) : Random.Range(1.5f, 5f);
        Lamp.intensity = dark ? full * 0.12f : full;
        foreach (var g in Glows) g.SetActive(!dark);
    }
}

/// <summary>Trauma-based shake. Works alongside anything else that moves the camera.</summary>
public class CameraShake : MonoBehaviour
{
    public float Magnitude = 0.35f;
    float trauma;
    Vector3 applied, lastWritten;
    float seed;

    void Awake() => seed = Random.value * 100f;

    public void Add(float amount) => trauma = Mathf.Min(1f, trauma + amount);

    void LateUpdate()
    {
        // Remove last frame's offset, unless another script already reset the position this frame.
        if (transform.localPosition == lastWritten) transform.localPosition -= applied;
        trauma = Mathf.Max(0f, trauma - Time.unscaledDeltaTime * 1.8f * Mathf.Max(Time.timeScale, 0.3f));
        float s = trauma * trauma * Magnitude, t = Time.time * 25f;
        applied = new Vector3(Mathf.PerlinNoise(seed, t) - 0.5f, Mathf.PerlinNoise(seed + 10, t) - 0.5f, 0) * 2f * s;
        applied = transform.localRotation * applied;
        transform.localPosition += applied;
        lastWritten = transform.localPosition;
    }
}
