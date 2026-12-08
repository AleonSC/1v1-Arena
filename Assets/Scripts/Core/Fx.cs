using UnityEngine;

/// <summary>
/// Cheap juice built from primitives/sprites (so it replicates online): debris bursts, tracers,
/// shockwaves, camera shake. Always parent effects under the scenario so they're cleaned up.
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
            var go = glow
                ? Make.Glow(PrimitiveType.Cube, parent, pos, scale, color, "Fx")
                : Make.NoShadow(Make.Prim(PrimitiveType.Cube, parent, pos, scale, Make.Vary(color, 0.15f), "Fx", collider: false));
            go.transform.rotation = Random.rotation;
            var dir = Random.onUnitSphere; dir.y = Mathf.Abs(dir.y);
            var p = go.AddComponent<FxParticle>();
            p.Velocity = (dir + bias).normalized * speed * Random.Range(0.4f, 1f);
            p.Gravity = gravity;
            p.Drag = 1.5f;
            p.Spin = Random.insideUnitSphere * 720f;
            p.Life = p.MaxLife = life * Random.Range(0.6f, 1f);
            p.StartScale = scale;
            p.EndScale = Vector3.zero;
        }
    }

    /// <summary>2D puffs: circle sprites that drift out and fade.</summary>
    public static void Burst2D(Transform parent, Vector2 pos, Color color, int count, float speed, float size,
                               float life = 0.5f, float gravity = 0f, int order = 20, Vector2 bias = default)
    {
        for (int i = 0; i < count; i++)
        {
            float s = size * Random.Range(0.6f, 1.2f);
            var sr = Make.Sprite2D(parent, pos, new Vector2(s, s), color, order, Make.Circle, "Fx");
            var p = sr.gameObject.AddComponent<FxParticle>();
            var dir = (Random.insideUnitCircle.normalized + bias).normalized;
            p.Velocity = dir * speed * Random.Range(0.4f, 1f);
            p.Gravity = gravity;
            p.Drag = 3f;
            p.Life = p.MaxLife = life * Random.Range(0.6f, 1f);
            p.StartScale = sr.transform.localScale;
            p.EndScale = Vector3.zero;
        }
    }

    /// <summary>A bright streak from `from` to `to` that thins out quickly.</summary>
    public static void Tracer(Transform parent, Vector3 from, Vector3 to, Color color, float width = 0.05f, float life = 0.08f)
    {
        var d = to - from;
        if (d.sqrMagnitude < 0.0001f) return;
        var scale = new Vector3(width, width, d.magnitude);
        var go = Make.Glow(PrimitiveType.Cube, parent, from + d * 0.5f, scale, color, "Tracer");
        go.transform.rotation = Quaternion.LookRotation(d);
        var p = go.AddComponent<FxParticle>();
        p.Life = p.MaxLife = life;
        p.StartScale = scale;
        p.EndScale = new Vector3(0, 0, d.magnitude);
    }

    /// <summary>A flat translucent ring that expands and fades (impacts, landings).</summary>
    public static void Shockwave(Transform parent, Vector3 pos, Color color, float startRadius, float endRadius, float life = 0.35f)
    {
        var start = new Vector3(startRadius * 2, 0.02f, startRadius * 2);
        var go = Make.Glow(PrimitiveType.Cylinder, parent, pos, start, color, "Shockwave");
        var p = go.AddComponent<FxParticle>();
        p.Life = p.MaxLife = life;
        p.StartScale = start;
        p.EndScale = new Vector3(endRadius * 2, 0.02f, endRadius * 2);
        p.FadeAlpha = true;
    }

    public static void Shake(Component camera, float amount)
    {
        if (camera == null) return;
        var s = camera.GetComponent<CameraShake>();
        if (s == null) s = camera.gameObject.AddComponent<CameraShake>();
        s.Add(amount);
    }
}

public class FxParticle : MonoBehaviour
{
    public Vector3 Velocity, Spin, StartScale, EndScale;
    public float Gravity, Drag, Life, MaxLife;
    public bool FadeAlpha;

    Renderer rend;
    SpriteRenderer sprite;
    Color baseColor;

    void Start()
    {
        rend = GetComponent<Renderer>();
        sprite = GetComponent<SpriteRenderer>();
        baseColor = sprite != null ? sprite.color : rend.material.color;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        Life -= dt;
        if (Life <= 0f) { Destroy(gameObject); return; }

        Velocity.y -= Gravity * dt;
        Velocity *= 1f / (1f + Drag * dt);
        transform.position += Velocity * dt;
        if (Spin != Vector3.zero) transform.Rotate(Spin * dt, Space.World);

        float t = 1f - Life / MaxLife; // 0 → 1
        transform.localScale = Vector3.Lerp(StartScale, EndScale, t * t);
        if (FadeAlpha || sprite != null)
        {
            var c = baseColor; c.a *= 1f - t;
            if (sprite != null) sprite.color = c; else rend.material.color = c;
        }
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
        trauma = Mathf.Max(0f, trauma - Time.deltaTime * 1.8f);
        float s = trauma * trauma * Magnitude, t = Time.time * 25f;
        applied = new Vector3(Mathf.PerlinNoise(seed, t) - 0.5f, Mathf.PerlinNoise(seed + 10, t) - 0.5f, 0) * 2f * s;
        applied = transform.localRotation * applied;
        transform.localPosition += applied;
        lastWritten = transform.localPosition;
    }
}
