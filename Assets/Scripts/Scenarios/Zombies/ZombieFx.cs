using System.Collections.Generic;
using UnityEngine;

/// <summary>Blood, smoke, sparks and flying bits for Zombie Survival. Made of pooled Models, so the joiner sees them too.</summary>
public static class ZombieFx
{
    public static readonly Color Blood = new Color(0.24f, 0.012f, 0.01f), Ooze = new Color(0.4f, 1f, 0.22f);
    static readonly Color Dirt = new Color(0.17f, 0.13f, 0.09f), Brass = new Color(1f, 0.72f, 0.3f);

    static Vector3 Cone(Vector3 dir, float spread) => (dir.normalized + Random.insideUnitSphere * spread).normalized;

    /// <summary>A puff of smoke, dust or blood mist that swells and thins out.</summary>
    static ModelParticle Puff(Transform parent, Vector3 at, Color c, float size, float grow, float life, Vector3 velocity)
    {
        var p = ModelParticle.Get(Shape.Smoke, 0, parent, at, size, c, life);
        p.To = p.From * grow;
        p.Fade = true;
        p.Velocity = velocity;
        p.Drag = 2f;
        p.Model.Seed = Random.value;
        return p;
    }

    static void Bits(Transform parent, Vector3 at, int variant, Color c, int count, float size, float speed, Vector3 dir, float spread, float life)
    {
        for (int i = 0; i < count; i++)
        {
            var p = ModelParticle.Get(Shape.Gib, variant, parent, at, size * Random.Range(0.6f, 1.3f), Make.Vary(c, 0.2f), life * Random.Range(0.6f, 1f));
            p.transform.rotation = Random.rotation;
            p.Velocity = Cone(dir, spread) * speed * Random.Range(0.4f, 1f);
            p.Spin = Random.insideUnitSphere * 720f;
            p.Gravity = 16f; p.Bounce = true;
        }
    }

    static void Sparks(Transform parent, Vector3 at, Color c, int count, float speed, Vector3 dir, float spread, float size = 1f, float life = 0.4f)
    {
        for (int i = 0; i < count; i++)
        {
            var p = ModelParticle.Get(Shape.Spark, 0, parent, at, size * Random.Range(0.6f, 1.3f), c, life * Random.Range(0.5f, 1f));
            p.Velocity = Cone(dir, spread) * speed * Random.Range(0.35f, 1f);
            p.Gravity = 13f; p.Bounce = true; p.Point = true;
            p.Turn();
        }
    }

    static void Glow(Transform parent, Vector3 at, Color c, float size, float life)
    {
        var p = ModelParticle.Get(Shape.Halo, 0, parent, at, size, c, life);
        p.To = p.From * 1.25f; p.Fade = true;
    }

    // ---------------------------------------------------------------- gore

    /// <summary>A bullet goes through: mist, and drops flung out the far side.</summary>
    public static void Bleed(Transform parent, Vector3 at, Vector3 dir, float amount)
    {
        for (int i = 0; i < 2 + amount; i++) Puff(parent, at, new Color(0.2f, 0.012f, 0.01f, 0.55f), 0.12f + 0.035f * amount, 3f, Random.Range(0.25f, 0.45f), Cone(dir, 0.6f) * Random.Range(0.5f, 3f));
        Bits(parent, at, 4, Blood, Mathf.RoundToInt(5 + amount * 5), 0.8f, 5f + amount, dir + Vector3.up * 0.45f, 0.7f, 0.8f);
    }

    /// <summary>Pieces of zombie.</summary>
    public static void Gore(Transform parent, Vector3 at, Vector3 dir, int count, float speed)
    {
        for (int i = 0; i < count; i++) Bits(parent, at, Random.Range(0, 3), Color.white, 1, 1f, speed, dir + Vector3.up * 0.8f, 0.9f, 2.2f);
    }

    const int MaxStains = 40;
    static readonly Queue<ModelParticle> stains = new Queue<ModelParticle>(); // oldest first

    /// <summary>A puddle that spreads and later dries up. Only the newest few dozen are kept.</summary>
    public static void Stain(Transform parent, Vector3 at, Color c, float radius, float life = 14f, float spread = 1.4f)
    {
        while (stains.Count > 0 && (stains.Peek() == null || !stains.Peek().gameObject.activeSelf)) stains.Dequeue();
        if (stains.Count >= MaxStains) stains.Dequeue().Recycle();
        var p = ModelParticle.Get(Shape.Splat, Random.Range(0, StreetModels.Splats), parent, new Vector3(at.x, 0.012f + Random.Range(0f, 0.008f), at.z), radius, Make.Vary(c, 0.15f), life);
        p.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        p.Grow = spread; p.Melt = true;
        stains.Enqueue(p);
    }

    // ---------------------------------------------------------------- guns

    public static void Casing(Transform parent, Vector3 at, Vector3 right)
    {
        var p = ModelParticle.Get(Shape.Casing, 0, parent, at, 1f, Color.white, 1.4f);
        p.transform.rotation = Random.rotation;
        p.Velocity = right * Random.Range(1.6f, 2.6f) + Vector3.up * Random.Range(1.4f, 2.2f) + Random.insideUnitSphere * 0.4f;
        p.Spin = Random.insideUnitSphere * 1400f;
        p.Gravity = 13f; p.Bounce = true;
    }

    public static void GunSmoke(Transform parent, Vector3 at, Vector3 forward) => Puff(parent, at, new Color(0.5f, 0.5f, 0.55f, 0.16f), 0.12f, 4.5f, 0.7f, forward * 1.6f + Vector3.up * 0.4f);

    /// <summary>A bullet hits something that isn't alive. `what` is the name of the thing.</summary>
    public static void Impact(Transform parent, Vector3 at, Vector3 normal, string what)
    {
        bool metal = what == "Car" || what == "Drum" || what == "Pole", wood = what == "Crate" || what == "Trunk", ground = what == "Ground";
        bool earth = ground && Mathf.Abs(at.x) > 3.7f && Mathf.Abs(at.z) > 3.7f;
        if (!wood && !earth) Sparks(parent, at, Brass, metal ? 8 : 4, metal ? 7f : 5f, normal, 0.8f);
        if (metal) Glow(parent, at + normal * 0.05f, UI.Alpha(Brass, 0.7f), 0.5f, 0.08f);
        else Bits(parent, at, 3, wood ? new Color(0.45f, 0.32f, 0.2f) : earth ? Dirt : new Color(0.4f, 0.39f, 0.37f), 4, 0.7f, 3.5f, normal, 0.7f, 0.7f);
        var dust = wood ? new Color(0.35f, 0.28f, 0.2f, 0.3f) : earth ? new Color(0.24f, 0.19f, 0.14f, 0.5f) : new Color(0.42f, 0.41f, 0.4f, metal ? 0.14f : 0.4f);
        Puff(parent, at + normal * 0.08f, dust, 0.22f, 4f, 0.7f, normal * 1.6f + Vector3.up * 0.3f);
    }

    // ---------------------------------------------------------------- set pieces

    /// <summary>Something claws its way up: earth flies and leaves a mound that settles later.</summary>
    public static void Unearth(Transform parent, Vector3 at, float size)
    {
        at.y = 0f;
        var mound = ModelParticle.Get(Shape.Mound, 0, parent, at, size, Color.white, 9f);
        mound.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        mound.Grow = 0.3f; mound.Sink = true;
        Bits(parent, at + Vector3.up * 0.1f, 3, Dirt, 12, 1.6f, 5f, Vector3.up, 0.7f, 1f);
        for (int i = 0; i < 3; i++) Puff(parent, at + Vector3.up * 0.25f, new Color(0.2f, 0.16f, 0.12f, 0.5f), 0.6f, 2.8f, Random.Range(0.8f, 1.3f), Random.insideUnitSphere * 0.8f + Vector3.up * 0.7f);
    }

    /// <summary>A toxic barrel goes up in a green fireball.</summary>
    public static void Explosion(Transform parent, Vector3 at, float radius)
    {
        Glow(parent, at + Vector3.up * 0.6f, new Color(0.85f, 1f, 0.6f, 1f), radius * 2.4f, 0.32f);
        var burst = ModelParticle.Get(Shape.Burst, 0, parent, at + Vector3.up * 0.7f, radius * 1.5f, new Color(0.75f, 1f, 0.55f, 1f), 0.13f);
        burst.Model.Seed = Random.value; burst.Fade = true; burst.To = burst.From * 1.3f;
        for (int i = 0; i < 12; i++) // fire that cools into smoke
        {
            var out_ = Random.insideUnitSphere; out_.y = Mathf.Abs(out_.y);
            var p = Puff(parent, at + out_ * 0.5f, i % 3 == 0 ? new Color(0.4f, 1f, 0.2f, 0.95f) : new Color(1f, 0.48f, 0.13f, 0.95f), 1.3f, 2.6f, Random.Range(0.7f, 1.2f), out_ * 6f + Vector3.up * 1.5f);
            p.Cool = new Color(0.06f, 0.065f, 0.06f, 0.8f); p.Model.Flash = 0.5f; p.Drag = 3f;
        }
        for (int i = 0; i < 9; i++) Puff(parent, at + Random.insideUnitSphere * 0.8f, new Color(0.07f, 0.085f, 0.07f, 0.6f), 1.6f, 2.8f, Random.Range(1.8f, 3f), new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(1.5f, 3.4f), Random.Range(-0.8f, 0.8f))).Drag = 0.6f;
        for (int i = 0; i < 16; i++) // dust racing out along the ground
        {
            float a = i * Mathf.PI / 8f;
            var dir = new Vector3(Mathf.Sin(a), 0.05f, Mathf.Cos(a));
            Puff(parent, new Vector3(at.x, 0.25f, at.z) + dir * 0.6f, new Color(0.24f, 0.28f, 0.2f, 0.4f), 0.8f, 2.6f, Random.Range(0.6f, 0.9f), dir * radius * 2.6f);
        }
        Sparks(parent, at, new Color(1f, 0.6f, 0.2f), 22, 15f, Vector3.up, 1.3f, 1.8f, 0.9f);
        Sparks(parent, at, Ooze, 20, 11f, Vector3.up, 1.3f, 2.2f, 1f);
        Bits(parent, at, 3, new Color(0.55f, 0.4f, 0.08f), 12, 2.6f, 11f, Vector3.up, 1.2f, 2f);
        Stain(parent, at, new Color(0.02f, 0.025f, 0.02f), 2.3f, 14f, 0.15f);
        for (int i = 0; i < 4; i++) Stain(parent, at + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * Random.Range(1.5f, 3.4f), new Color(0.12f, 0.3f, 0.06f), Random.Range(0.3f, 0.7f), 14f, 0.3f);
        Fx.Flash(parent, at + Vector3.up, new Color(0.8f, 1f, 0.5f), 20f, 3.6f, 0.55f);
    }

    public static void Heal(Transform parent, Vector3 at)
    {
        for (int i = 0; i < 14; i++)
        {
            var p = ModelParticle.Get(Shape.Halo, 0, parent, at + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-0.7f, 0.5f), Random.Range(-0.6f, 0.6f)), Random.Range(0.12f, 0.28f), new Color(0.35f, 1f, 0.5f, 0.9f), Random.Range(0.5f, 1f));
            p.Velocity = Vector3.up * Random.Range(0.8f, 2.2f); p.Fade = true; p.To = p.From * 0.4f;
        }
    }

    /// <summary>A lick of smoke from a fire, or a bubble's worth of fumes.</summary>
    public static void Rise(Transform parent, Vector3 at, Color c, float size, float life) =>
        Puff(parent, at, c, size, 3.2f, life, new Vector3(Random.Range(0.1f, 0.4f), Random.Range(0.8f, 1.3f), Random.Range(-0.1f, 0.2f))).Drag = 0.2f;

    public static void Ember(Transform parent, Vector3 at)
    {
        var p = ModelParticle.Get(Shape.Halo, 0, parent, at, Random.Range(0.03f, 0.07f), new Color(1f, 0.5f, 0.12f, 1f), Random.Range(0.8f, 2f));
        p.Velocity = new Vector3(Random.Range(-0.4f, 0.6f), Random.Range(1f, 2.4f), Random.Range(-0.4f, 0.4f));
        p.To = p.From * 0.3f;
    }
}

/// <summary>A pooled model that flies, falls, fades or dries up. See ZombieFx.</summary>
public class ModelParticle : MonoBehaviour
{
    public Model Model { get; private set; }
    /// <summary>Size at the start and end of its life.</summary>
    public Vector3 From, To, Velocity, Spin;
    public float Gravity, Drag, MaxLife;
    /// <summary>Seconds to reach full size.</summary>
    public float Grow;
    /// <summary>Bounce: off the ground. Point: along the way it's going. Fade: thin out. Melt: rot away at the end. Sink: into the ground at the end.</summary>
    public bool Bounce, Point, Fade, Melt, Sink;
    /// <summary>With Fade: the colour it turns into, for fire that becomes smoke.</summary>
    public Color? Cool;

    static readonly Stack<ModelParticle> pool = new Stack<ModelParticle>();
    Color colour;
    float age;

    /// <summary>A reset particle; the caller sets how it moves.</summary>
    public static ModelParticle Get(Shape shape, int variant, Transform parent, Vector3 at, float size, Color colour, float life)
    {
        ModelParticle p = null;
        while (p == null && pool.Count > 0) p = pool.Pop(); // skips ones destroyed with their round
        if (p == null)
        {
            var model = Model.Add(shape, parent, at, variant, colour);
            model.gameObject.name = "Particle";
            p = model.gameObject.AddComponent<ModelParticle>();
            p.Model = model;
        }
        else
        {
            p.transform.SetParent(parent, false);
            Mirror.Renew(p.gameObject); // online: a new particle, not the old one gliding across the map
            p.gameObject.SetActive(true);
            p.Model.Reset(shape, variant, colour);
        }
        p.transform.position = at;
        p.transform.rotation = Quaternion.identity;
        p.From = p.To = Vector3.one * size;
        p.Velocity = p.Spin = Vector3.zero;
        p.Gravity = p.Drag = p.Grow = p.age = 0f;
        p.Bounce = p.Point = p.Fade = p.Melt = p.Sink = false;
        p.Cool = null;
        p.colour = colour;
        p.MaxLife = life;
        p.transform.localScale = p.From;
        return p;
    }

    public void Recycle()
    {
        if (!gameObject.activeSelf) return;
        gameObject.SetActive(false);
        pool.Push(this);
    }

    /// <summary>Point along the direction of travel.</summary>
    public void Turn() { if (Velocity.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(Velocity); }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        if (age >= MaxLife) { Recycle(); return; }

        Velocity.y -= Gravity * dt;
        Velocity *= 1f / (1f + Drag * dt);
        var at = transform.position + Velocity * dt;
        if (Bounce && at.y < 0.03f && Velocity.y < 0f)
        {
            at.y = 0.03f;
            Velocity = new Vector3(Velocity.x * 0.45f, Velocity.y < -1f ? Velocity.y * -0.32f : 0f, Velocity.z * 0.45f);
            Spin *= Velocity.y > 0f ? 0.5f : 0f;
        }
        transform.position = at;
        if (Point) Turn();
        else if (Spin != Vector3.zero) transform.Rotate(Spin * dt, Space.World);

        float t = age / MaxLife, ease = 1f - (1f - t) * (1f - t);
        var size = Vector3.Lerp(From, To, ease);
        if (Grow > 0f && age < Grow) { float g = 1f - age / Grow; size *= 1f - 0.8f * g * g; }
        if (Sink) size.y *= Mathf.Clamp01((1f - t) * 4f);
        else if (!Fade && !Melt) size *= Mathf.Clamp01((1f - t) * 6f);
        transform.localScale = size;

        if (Melt) Model.Rot = Mathf.Clamp01((t - 0.8f) * 5f);
        if (!Fade) return;
        var c = colour;
        if (Cool.HasValue)
        {
            float cooled = Mathf.Clamp01(t * 2.4f);
            c = Color.Lerp(colour, Cool.Value, cooled);
            Model.Flash = 0.5f * (1f - cooled);
        }
        c.a *= 1f - ease;
        Model.Tint = c;
    }
}
