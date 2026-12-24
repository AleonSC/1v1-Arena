using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Smoke, dust, splinters and flashes for the art-directed scenarios. Like Fx, but sculpted and softly lit.
/// Always parent effects under the scenario, so they're cleaned up.
/// </summary>
public static class ArtFx
{
    /// <summary>A puff that drifts, swells and thins out. The colour's alpha is how thick it starts.</summary>
    public static void Smoke(Transform parent, Vector3 pos, Vector3 velocity, float from, float to, float life, Color color)
    {
        var b = ArtBit.Get(Art.Smoke, Random.Range(0, 6), parent, pos, from, to, life);
        b.Color = color;
        b.Velocity = velocity;
        b.Drag = 3f;
    }

    /// <summary>What a rifle leaves in the air.</summary>
    public static void Muzzle(Transform parent, Vector3 pos, Vector3 dir)
    {
        for (int i = 0; i < 7; i++)
        {
            var side = Vector3.ProjectOnPlane(Random.insideUnitSphere, dir);
            Smoke(parent, pos + dir * i * 0.06f, dir * Random.Range(0.6f, 3.4f) + side * 0.9f + Vector3.up * 0.25f, 0.14f, Random.Range(0.55f, 1.1f), Random.Range(0.6f, 1.2f), new Color(0.86f, 0.86f, 0.88f, 0.5f));
        }
    }

    /// <summary>Something hard hit something solid: dust, chips, a few sparks. `wood` splinters instead.</summary>
    public static void Impact(Transform parent, Vector3 pos, Vector3 normal, Color dust, bool wood, float size = 1f)
    {
        for (int i = 0; i < 6; i++)
            Smoke(parent, pos + normal * 0.05f, normal * Random.Range(0.5f, 2.6f) * size + Random.insideUnitSphere * 0.7f, 0.2f * size, Random.Range(0.7f, 1.4f) * size, Random.Range(0.6f, 1.3f), new Color(dust.r, dust.g, dust.b, 0.7f));
        for (int i = 0; i < 9; i++)
        {
            var b = ArtBit.Get(Art.Chip, wood ? 1 : 0, parent, pos + normal * 0.03f, Random.Range(0.03f, 0.075f) * size, 0f, Random.Range(0.5f, 0.9f));
            Throw(b, (normal + Random.insideUnitSphere * 0.8f) * Random.Range(1.5f, 4.5f), 12f);
        }
    }

    /// <summary>One splinter of glass, sailing off.</summary>
    public static void Shard(Transform parent, Vector3 pos, Vector3 velocity, float size, float life)
    {
        var b = ArtBit.Get(Art.Shard, Random.Range(0, 6), parent, pos, size, size * 0.6f, life);
        b.Fades = false;
        Throw(b, velocity, 11f);
    }

    /// <summary>A lump of stone or a length of wood, tumbling away.</summary>
    public static void Scrap(Transform parent, Vector3 pos, Vector3 velocity, float size, float life, bool wood)
    {
        Throw(ArtBit.Get(Art.Chip, wood ? 1 : 0, parent, pos, size, 0f, life), velocity, 14f);
    }

    static void Throw(ArtBit b, Vector3 velocity, float gravity)
    {
        b.Velocity = velocity;
        b.Gravity = gravity;
        b.Drag = 0.6f;
        b.Spin = Random.insideUnitSphere * 900f;
        b.transform.rotation = Random.rotation;
    }

    const int MaxHoles = 24;
    static readonly Queue<ArtBit> holes = new Queue<ArtBit>(); // oldest first

    /// <summary>A bullet hole that stays. Only the newest two dozen are kept.</summary>
    public static void Hole(Transform parent, Vector3 pos, Vector3 normal)
    {
        while (holes.Count > 0 && (holes.Peek() == null || !holes.Peek().gameObject.activeSelf)) holes.Dequeue();
        if (holes.Count >= MaxHoles) holes.Dequeue().Recycle();
        var b = ArtBit.Get(Art.Hole, 0, parent, pos + normal * 0.004f, 1f, 1f, 60f);
        b.transform.rotation = Quaternion.LookRotation(normal, Random.onUnitSphere);
        holes.Enqueue(b);
    }

    /// <summary>A soft light that flares up and goes out.</summary>
    public static void Glow(Transform parent, Vector3 pos, Color color, float size, float life)
    {
        var b = ArtBit.Get(Art.Glow, 0, parent, pos, size, size * 1.3f, life);
        b.Color = color;
    }
}

/// <summary>One moving scrap of an effect. Reused: a fight makes a lot of them.</summary>
public class ArtBit : MonoBehaviour
{
    public Vector3 Velocity, Spin;
    public float Gravity, Drag;
    public Color Color = Color.white;
    /// <summary>Puffs thin out as they age. Solid scraps keep their colour and shrink.</summary>
    public bool Fades;

    static readonly Dictionary<int, Stack<ArtBit>> pools = new Dictionary<int, Stack<ArtBit>>();

    ArtModel model;
    int key;
    float from, to, life, age;

    public static ArtBit Get(Art art, int which, Transform parent, Vector3 pos, float from, float to, float life)
    {
        int key = (int)art << 8 | which;
        if (!pools.TryGetValue(key, out var pool)) pools[key] = pool = new Stack<ArtBit>();
        ArtBit b = null;
        while (b == null && pool.Count > 0) b = pool.Pop(); // skips ones destroyed with their round
        if (b == null)
        {
            var m = ArtModel.Add(parent, art, which).NoShadow();
            b = m.gameObject.AddComponent<ArtBit>();
            b.model = m;
            b.key = key;
        }
        else
        {
            b.transform.SetParent(parent, false);
            Mirror.Renew(b.gameObject); // online: a new scrap, not the old one gliding across the map
            b.gameObject.SetActive(true);
        }
        b.from = from; b.to = to; b.life = life; b.age = 0f;
        b.Velocity = b.Spin = Vector3.zero;
        b.Gravity = b.Drag = 0f;
        b.Color = Color.white;
        b.Fades = art == Art.Smoke || art == Art.Glow || art == Art.Flash;
        b.transform.SetPositionAndRotation(pos, Quaternion.identity);
        b.transform.localScale = Vector3.one * from;
        if (b.Fades) b.model.Tint = Color.clear; // its colour comes with the first step
        return b;
    }

    public void Recycle()
    {
        if (!gameObject.activeSelf) return;
        gameObject.SetActive(false);
        pools[key].Push(this);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        if (age >= life) { Recycle(); return; }
        Velocity.y -= Gravity * dt;
        Velocity *= 1f / (1f + Drag * dt);
        transform.position += Velocity * dt;
        if (Spin != Vector3.zero) transform.Rotate(Spin * dt, Space.World);
        float t = age / life;
        transform.localScale = Vector3.one * Mathf.Lerp(from, to, Fades ? 1f - (1f - t) * (1f - t) : t * t * t);
        if (Fades) { var c = Color; c.a *= (1f - t) * (1f - t); model.Tint = c; }
    }
}
