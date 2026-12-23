using UnityEngine;

/// <summary>
/// Someone in the player's colours who wanders the player's building, so the rival has to look twice before
/// shooting. A hit only knocks them over for a while. Subclasses dress them up and react to being hit.
/// </summary>
public abstract class WalkingDecoy : MonoBehaviour
{
    const float WalkSpeed = 1.9f, DownTime = 7f;

    public bool Down => down > 0f;
    /// <summary>Chest height, for anyone fooled into aiming at it.</summary>
    public Vector3 Chest => transform.position + Vector3.up * 1.2f;
    /// <summary>The body, which topples over when hit.</summary>
    public Transform Rig { get; private set; }

    WalkGraph.Node from, to;
    Transform legL, legR;
    Collider target;
    float along, pause, down, phase, fall;

    public void Init(WalkGraph.Node start, Color shirt)
    {
        from = to = start;
        transform.localPosition = start.Pos;
        var trigger = gameObject.AddComponent<CapsuleCollider>();
        trigger.isTrigger = true; // can be shot, but never blocks anyone's way
        target = trigger;
        trigger.height = 1.95f; trigger.radius = 0.36f; trigger.center = new Vector3(0, 0.98f, 0);

        Rig = new GameObject("Rig").transform;
        Rig.SetParent(transform, false);
        var dark = new Color(0.18f, 0.2f, 0.24f);
        legL = Leg(-0.14f, dark);
        legR = Leg(0.14f, dark);
        Dress(shirt);
    }

    /// <summary>Build everything above the legs, under Rig.</summary>
    protected abstract void Dress(Color shirt);

    /// <summary>Sparks and noise for a hit.</summary>
    protected abstract void Struck(Vector3 at, Vector3 dir);

    Transform Leg(float x, Color c)
    {
        var hip = new GameObject("Hip").transform;
        hip.SetParent(Rig, false);
        hip.localPosition = new Vector3(x, 0.85f, 0);
        Make.Prim(PrimitiveType.Cube, hip, new Vector3(0, -0.42f, 0), new Vector3(0.2f, 0.85f, 0.24f), c, "Leg", false);
        return hip;
    }

    public void Shot(Vector3 at, Vector3 dir)
    {
        Struck(at, dir);
        down = DownTime;
        target.enabled = false; // later shots fly over it
    }

    void Update()
    {
        float dt = Time.deltaTime;
        down -= dt;
        fall = Mathf.MoveTowards(fall, Down ? 1f : 0f, dt * (Down ? 3.5f : 1.2f));
        Rig.localRotation = Quaternion.Euler(-88f * fall * fall, 0, 0);
        if (fall > 0f) return;
        target.enabled = true;

        pause -= dt;
        bool walking = pause <= 0f;
        if (walking)
        {
            along += WalkSpeed * dt;
            float length = Vector3.Distance(from.Pos, to.Pos);
            if (along >= length) Next();
            else
            {
                transform.localPosition = Vector3.Lerp(from.Pos, to.Pos, along / length);
                var d = to.Pos - from.Pos; d.y = 0f;
                transform.localRotation = Quaternion.RotateTowards(transform.localRotation, Quaternion.LookRotation(d), 300f * dt);
            }
        }
        phase += dt * 7f;
        float swing = walking ? Mathf.Sin(phase) * 28f : 0f;
        legL.localRotation = Quaternion.Euler(swing, 0, 0);
        legR.localRotation = Quaternion.Euler(-swing, 0, 0);
    }

    void Next()
    {
        var previous = from;
        from = to;
        transform.localPosition = from.Pos;
        along = 0f;
        // Wander, turning back only at dead ends. Decoys take the stairs, never the elevator.
        int options = 0;
        foreach (var n in from.Links)
            if (!n.Lift && n != previous && Random.Range(0, ++options) == 0) to = n;
        if (options == 0) to = previous;
        if (Random.value < 0.3f) pause = Random.Range(0.6f, 3f);
    }
}
