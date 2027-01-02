using UnityEngine;

/// <summary>Something in the Crown Climb tower that hurts to touch. CrownClimb checks it against both players.</summary>
public abstract class Hazard : MonoBehaviour
{
    /// <summary>Is a player centred at `p` touching it? `knock` is how they get flung.</summary>
    public abstract bool Hits(Vector2 p, out Vector2 knock);
}

/// <summary>Spikes that poke out of a ledge on a timer: hidden, tips showing (warning), then fully out.</summary>
public class Spikes : Hazard
{
    const float Hidden = 1.5f, Warning = 0.55f, Out = 0.95f, Height = 0.62f;

    Ledge ledge;
    float offset, width, phase;
    Transform teeth;

    float Clock => Mathf.Repeat(Time.time + phase, Hidden + Warning + Out);
    /// <summary>Out, or about to be.</summary>
    public bool Dangerous => Clock > Hidden;

    public void Init(Ledge on, float offsetX, float w)
    {
        ledge = on; offset = offsetX; width = w;
        phase = Random.value * 3f;
        const int o = CrownClimb.OrderLevel;
        Make.Sprite2D(on.Art, new Vector2(offset, 0.15f), new Vector2(w + 0.2f, 0.18f), new Color(0.16f, 0.15f, 0.2f), o + 3, null, "Slot");
        teeth = new GameObject("Teeth").transform;
        teeth.SetParent(on.Art, false);
        teeth.localPosition = new Vector2(offset, 0.2f);
        int n = Mathf.RoundToInt(w / 0.34f);
        for (int i = 0; i < n; i++)
        {
            float x = (i + 0.5f) / n * w - w / 2f;
            Make.Sprite2D(teeth, new Vector2(x, 0.5f), new Vector2(0.34f, 1f), new Color(0.82f, 0.85f, 0.92f), o - 1, Make.Triangle, "Tooth");
            Make.Sprite2D(teeth, new Vector2(x, 0.86f), new Vector2(0.1f, 0.28f), new Color(1f, 0.35f, 0.3f), o - 1, Make.Triangle, "Tip");
        }
    }

    void Update()
    {
        float c = Clock;
        float want = c < Hidden ? 0f : c < Hidden + Warning ? 0.16f + 0.05f * Mathf.Sin(c * 60f) : Height;
        float h = Mathf.MoveTowards(teeth.localScale.y, want, Time.deltaTime * 9f);
        teeth.localScale = new Vector3(1f, h, 1f);
    }

    public override bool Hits(Vector2 p, out Vector2 knock)
    {
        float dx = p.x - (ledge.X + offset), feet = p.y - 0.45f;
        knock = new Vector2(dx < 0f ? -6f : 6f, 9f);
        return ledge.Solid && Clock > Hidden + Warning && Mathf.Abs(dx) < width / 2f + 0.3f && feet > ledge.Top - 0.1f && feet < ledge.Top + Height - 0.12f;
    }
}

/// <summary>A spiked iron ball swinging on a chain across a ledge.</summary>
public class Mace : Hazard
{
    public const float Chain = 2.4f;
    const float Swing = 62f, Radius = 0.5f;

    float rate, phase;

    float Angle => Mathf.Sin(Time.time * rate + phase) * Swing;
    Vector2 Head => (Vector2)transform.position + new Vector2(Mathf.Sin(Angle * Mathf.Deg2Rad), -Mathf.Cos(Angle * Mathf.Deg2Rad)) * Chain;

    public void Init()
    {
        rate = Random.Range(1.9f, 2.5f);
        phase = Random.value * 6f;
        const int o = CrownClimb.OrderPlayer + 6;
        var iron = new Color(0.27f, 0.28f, 0.34f);
        for (int i = 0; i < 6; i++)
            Make.Sprite2D(transform, new Vector2(0, -0.2f - i * 0.32f), new Vector2(0.17f, 0.25f), Make.Shade(iron, i % 2 == 0 ? 1.5f : 1.15f), o, Make.Circle, "Link");
        Make.Sprite2D(transform, Vector2.zero, new Vector2(0.42f, 0.42f), new Color(0.5f, 0.42f, 0.3f), o + 1, Make.Circle, "Bolt");
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f;
            var dir = Quaternion.Euler(0, 0, a) * Vector3.up;
            Make.Sprite2D(transform, new Vector3(0, -Chain) + dir * 0.52f, new Vector2(0.28f, 0.36f), new Color(0.82f, 0.85f, 0.92f), o, Make.Triangle, "Spike").transform.localRotation = Quaternion.Euler(0, 0, a);
        }
        Make.Sprite2D(transform, new Vector2(0, -Chain), Vector2.one * Radius * 2f, iron, o + 1, Make.Circle, "Ball");
        Make.Sprite2D(transform, new Vector2(-0.15f, -Chain + 0.16f), new Vector2(0.3f, 0.24f), Make.Shade(iron, 1.9f), o + 2, Make.Circle, "Shine");
    }

    void Update() => transform.localRotation = Quaternion.Euler(0, 0, Angle);

    public override bool Hits(Vector2 p, out Vector2 knock)
    {
        // Nearest point of the player's box to the ball.
        var head = Head;
        var near = new Vector2(Mathf.Clamp(head.x, p.x - 0.45f, p.x + 0.45f), Mathf.Clamp(head.y, p.y - 0.45f, p.y + 0.45f));
        float going = Mathf.Cos(Time.time * rate + phase); // which way it's swinging
        knock = new Vector2(going < 0f ? -10f : 10f, 7f);
        return (near - head).magnitude < Radius;
    }
}

/// <summary>
/// Lava flooding the whole world. Creeps up, faster and faster, and never lets the leader get more than
/// `Leash` above it, so falling far behind is deadly (and both players always fit on screen).
/// </summary>
public class Lava : MonoBehaviour
{
    const float StartLevel = -4f, Grace = 4f, Leash = 21f, Creep = 0.5f, FinalCreep = 1.4f, Chase = 2.2f;
    const float WaveStep = 2.6f;
    const int Waves = 24;

    public float Level { get; private set; } = StartLevel;

    readonly Transform[] waves = new Transform[Waves];
    float speed, emberTimer;

    public void Init()
    {
        const int o = CrownClimb.OrderLava;
        Color deep = new Color(0.72f, 0.14f, 0.05f), mid = new Color(0.93f, 0.33f, 0.06f), hot = new Color(1f, 0.62f, 0.12f), crest = new Color(1f, 0.87f, 0.4f);
        for (int i = 0; i < 4; i++) // heat haze
            Make.Sprite2D(transform, new Vector2(0, 0.4f + i * 0.45f), new Vector2(64, 0.8f + i * 0.9f), new Color(1f, 0.45f, 0.1f, 0.1f), o, null, "Glow");
        for (int i = 0; i < Waves; i++)
        {
            waves[i] = new GameObject("Wave").transform;
            waves[i].SetParent(transform, false);
            Make.Sprite2D(waves[i], Vector2.zero, new Vector2(3.6f, 0.95f), crest, o + 1, Make.Circle, "Crest");
            Make.Sprite2D(waves[i], new Vector2(0, -0.14f), new Vector2(3.6f, 0.95f), hot, o + 2, Make.Circle, "Wave");
        }
        Make.Sprite2D(transform, new Vector2(0, -0.75f), new Vector2(64, 1.1f), hot, o + 2, null, "Hot");
        Make.Sprite2D(transform, new Vector2(0, -2.1f), new Vector2(64, 1.8f), mid, o + 3, null, "Mid");
        Make.Sprite2D(transform, new Vector2(0, -17.7f), new Vector2(64, 30f), deep, o + 3, null, "Deep");
        for (int i = 0; i < 12; i++) // cooling crust
            Make.Sprite2D(transform, new Vector2(Random.Range(-20f, 20f), Random.Range(-5.5f, -1.4f)), new Vector2(Random.Range(1.2f, 3.4f), Random.Range(0.2f, 0.45f)), Color.Lerp(deep, Color.black, 0.35f), o + 4, Make.Circle, "Crust");
        transform.localPosition = new Vector2(0, StartLevel);
    }

    /// <summary>Called every frame while the round is live.</summary>
    public void Rise(float elapsed, float progress, float leaderY)
    {
        float want = elapsed < Grace ? 0f : Mathf.Lerp(Creep, FinalCreep, progress);
        float behind = leaderY - Leash - Level;
        if (behind > 0f) want = Mathf.Max(want, Chase + behind * 0.35f);
        speed = Mathf.MoveTowards(speed, want, Time.deltaTime * 4f);
        Level += speed * Time.deltaTime;
    }

    void Update()
    {
        transform.localPosition = new Vector2(0, Level);
        for (int i = 0; i < Waves; i++)
            waves[i].localPosition = new Vector2((i - (Waves - 1) / 2f) * WaveStep + Mathf.Sin(Time.time * 0.7f + i) * 0.5f, -0.42f + Mathf.Sin(Time.time * 2.2f + i * 1.7f) * 0.13f);

        emberTimer -= Time.deltaTime;
        if (emberTimer > 0f) return;
        emberTimer = 0.09f;
        var at = (Vector2)transform.position + new Vector2(Random.Range(-14f, 14f), 0f);
        Fx.Burst2D(transform.parent, at, new Color(1f, 0.7f, 0.25f), 1, 5f, 0.2f, 1.3f, -2f, CrownClimb.OrderFx, Vector2.up * 2f);
    }

    /// <summary>Someone fell in.</summary>
    public void Splash(float x, Color color)
    {
        var at = new Vector2(x, transform.position.y);
        Fx.Burst2D(transform.parent, at, new Color(1f, 0.75f, 0.25f), 30, 12f, 0.5f, 1f, 20f, CrownClimb.OrderFx, Vector2.up);
        Fx.Burst2D(transform.parent, at, color, 18, 9f, 0.4f, 0.9f, 16f, CrownClimb.OrderFx, Vector2.up * 1.5f);
        Fx.Burst2D(transform.parent, at, new Color(0.25f, 0.2f, 0.2f, 0.8f), 10, 3f, 0.9f, 1.4f, -3f, CrownClimb.OrderFx, Vector2.up);
    }
}

/// <summary>
/// Weather above the tower walls: gusts that shove you sideways, and lightning that strikes wherever the
/// leader was standing when the warning beam appeared. Both announce themselves first.
/// </summary>
public class Storm : MonoBehaviour
{
    const float CalmTime = 2.2f, GustWarn = 0.8f, GustTime = 2f, GustPush = 4.5f;
    const float BeamTime = 0.95f, BoltTime = 0.22f, BoltHalfWidth = 0.75f, Tall = 34f;
    const int Bends = 12, Streaks = 16;

    enum State { Calm, GustComing, Gust, Beam, Bolt }
    State state;
    float timer = CalmTime, wind, side = 1f, strikeX;
    bool boltNext;

    /// <summary>Gust direction and strength, -1..1. Faint while it's only announced.</summary>
    public float Gustiness => state == State.GustComing ? side * 0.25f : wind / GustPush;

    PlatformerPlayer[] players;
    Camera cam;
    Transform beam, bolt;
    SpriteRenderer beamLook, flash;
    readonly Transform[] segments = new Transform[Bends];
    readonly SpriteRenderer[] streaks = new SpriteRenderer[Streaks];

    /// <summary>Sideways push at a height: only above the walls.</summary>
    public float WindAt(float y) => y > CrownClimb.WallTop ? wind : 0f;

    public void Init(PlatformerPlayer[] who, Camera camera)
    {
        players = who; cam = camera;
        side = Random.value < 0.5f ? -1f : 1f;
        const int o = CrownClimb.OrderFx;
        beamLook = Make.Sprite2D(transform, Vector2.zero, new Vector2(BoltHalfWidth * 2f, Tall), Color.clear, CrownClimb.OrderPlayer - 4, null, "Beam");
        beam = beamLook.transform;
        beam.gameObject.SetActive(false);
        bolt = new GameObject("Bolt").transform;
        bolt.SetParent(transform, false);
        for (int i = 0; i < Bends; i++)
        {
            segments[i] = new GameObject("Bend").transform;
            segments[i].SetParent(bolt, false);
            Make.Sprite2D(segments[i], Vector2.zero, new Vector2(0.62f, 1.06f), new Color(0.6f, 0.75f, 1f, 0.55f), o, null, "Glow");
            Make.Sprite2D(segments[i], Vector2.zero, new Vector2(0.24f, 1.04f), Color.white, o + 1, null, "Core");
        }
        bolt.gameObject.SetActive(false);
        flash = Make.Sprite2D(transform, Vector2.zero, new Vector2(64, 40), Color.clear, o - 1, null, "Flash");
        flash.gameObject.SetActive(false);
        for (int i = 0; i < Streaks; i++)
        {
            streaks[i] = Make.Sprite2D(transform, new Vector2(Random.Range(-20f, 20f), Random.Range(-12f, 12f)), new Vector2(Random.Range(1.6f, 3.4f), 0.07f), Color.clear, o - 2, null, "Streak");
            streaks[i].gameObject.SetActive(false);
        }
    }

    /// <summary>Called every frame while the round is live.</summary>
    public void Tick(Vector2 leader)
    {
        float dt = Time.deltaTime;
        wind = Mathf.MoveTowards(wind, state == State.Gust ? side * GustPush : 0f, dt * 14f);
        if (state == State.Calm && leader.y < CrownClimb.WallTop + 1f) return; // nobody up here yet
        timer -= dt;
        if (timer > 0f) return;
        switch (state)
        {
            case State.Calm:
                if (boltNext) { Enter(State.Beam, BeamTime); strikeX = leader.x; Sfx.Play(Sound.Power, 0.45f, 1.5f); }
                else { Enter(State.GustComing, GustWarn); side = Random.value < 0.7f ? -side : side; Sfx.Play(Sound.Dash, 0.5f, 0.5f); }
                boltNext = !boltNext;
                break;
            case State.GustComing:
                Enter(State.Gust, GustTime);
                Sfx.Play(Sound.Spawn, 0.9f, 0.6f);
                break;
            case State.Beam:
                Enter(State.Bolt, BoltTime);
                Strike();
                break;
            default:
                Enter(State.Calm, CalmTime);
                break;
        }
    }

    void Enter(State next, float seconds) { state = next; timer = seconds; }

    void Strike()
    {
        // A fresh zigzag each time.
        float step = Tall / Bends, x = 0f;
        for (int i = 0; i < Bends; i++)
        {
            float next = i == Bends - 1 ? 0f : Random.Range(-0.55f, 0.55f);
            var from = new Vector2(x, Tall / 2f - i * step);
            var to = new Vector2(next, from.y - step);
            segments[i].localPosition = (from + to) * 0.5f;
            segments[i].localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(to.x - from.x, from.y - to.y) * Mathf.Rad2Deg);
            segments[i].localScale = new Vector3(1f, (to - from).magnitude, 1f);
            x = next;
        }
        Sfx.Play(Sound.Explode, 0.8f, 1.5f);
        Fx.Shake(cam, 0.45f);
        foreach (var p in players)
        {
            if (!p.InPlay || p.transform.position.y < CrownClimb.WallTop) continue;
            float dx = p.transform.position.x - strikeX;
            if (Mathf.Abs(dx) < BoltHalfWidth + 0.3f) p.Hurt(new Vector2(dx < 0f ? -5f : 5f, 8f));
        }
    }

    void Update()
    {
        // Everything here floats along with the camera.
        var c = cam.transform.localPosition;
        bool warning = state == State.Beam, striking = state == State.Bolt;
        Show(beam, warning);
        Show(bolt, striking);
        Show(flash.transform, striking);
        if (warning)
        {
            beam.localPosition = new Vector2(strikeX, c.y);
            float near = 1f - timer / BeamTime; // narrows and brightens as the strike gets close
            beam.localScale = new Vector3(BoltHalfWidth * 2f * Mathf.Lerp(1f, 0.6f, near), Tall, 1f);
            beamLook.color = new Color(0.75f, 0.87f, 1f, Mathf.Lerp(0.12f, 0.42f, near) + 0.08f * Mathf.Sin(Time.time * 45f));
        }
        if (striking)
        {
            bolt.localPosition = new Vector2(strikeX, c.y);
            flash.transform.localPosition = new Vector2(0, c.y);
            flash.color = new Color(0.85f, 0.9f, 1f, 0.3f * Mathf.Clamp01(timer / BoltTime));
        }

        float gust = Gustiness;
        for (int i = 0; i < Streaks; i++)
        {
            var t = streaks[i].transform;
            Show(t, gust != 0f);
            if (gust == 0f) continue;
            var p = t.localPosition;
            p.x += (gust * 34f + Mathf.Sign(gust) * 5f) * (0.7f + i % 4 * 0.15f) * Time.deltaTime;
            if (Mathf.Abs(p.x) > 21f || Mathf.Abs(p.y - c.y) > 14f) p = new Vector2(-Mathf.Sign(gust) * Random.Range(18f, 21f), c.y + Random.Range(-12f, 12f));
            t.localPosition = p;
            streaks[i].color = p.y < CrownClimb.WallTop ? Color.clear : new Color(1f, 1f, 1f, Mathf.Abs(gust) * 0.6f);
        }
    }

    static void Show(Transform t, bool on) { if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
}
