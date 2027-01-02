using UnityEngine;

public class Zombie : MonoBehaviour
{
    /// <summary>Brutes are big, slow and tough; runners are thin, fast and frail.</summary>
    public enum Kind { Walker, Runner, Brute }

    public bool Dead { get; private set; }
    /// <summary>Fully risen and alive: can bite and be shot.</summary>
    public bool Active => !Dead && rise >= 1f;
    public bool Attacking { get; set; }

    ZombieSurvival owner;
    CharacterController cc;
    Kind kind;
    float speed, size, detourTimer, feelTimer, rise;
    int health, fullHealth;
    Vector3 detour, knock;

    public void Init(ZombieSurvival o, Kind k, float spd)
    {
        owner = o; speed = spd; kind = k;
        health = fullHealth = k == Kind.Brute ? 9 : k == Kind.Runner ? 2 : 3;
        size = k == Kind.Brute ? 1.35f : k == Kind.Runner ? 0.95f : Random.Range(0.96f, 1.06f);
        cc = GetComponent<CharacterController>();
        cc.radius = k == Kind.Brute ? 0.55f : 0.4f;
        cc.height = 2f * size; // tall enough that a brute's head can be shot
        cc.center = new Vector3(0, size - 1f, 0);
        cc.enabled = false; // until it has climbed out of the ground
        Build();
        Pose(0f);
        transform.rotation = Quaternion.LookRotation(-new Vector3(transform.position.x, 0, transform.position.z)); // face the middle
    }

    public bool IsHead(Vector3 point) => point.y - (transform.position.y - 1f) > 1.52f * size;

    // ---------------------------------------------------------------- body

    const float Hip = 0.95f, Thigh = 0.47f, Shin = 0.475f; // hip height and leg lengths, in metres before `size`

    static readonly Color[] Shirts = { new Color(0.4f, 0.34f, 0.5f), new Color(0.52f, 0.24f, 0.2f), new Color(0.27f, 0.4f, 0.3f), new Color(0.6f, 0.56f, 0.46f), new Color(0.24f, 0.32f, 0.45f), new Color(0.3f, 0.29f, 0.29f) };
    static readonly Color[] Trousers = { new Color(0.22f, 0.26f, 0.36f), new Color(0.3f, 0.26f, 0.2f), new Color(0.2f, 0.2f, 0.21f), new Color(0.33f, 0.33f, 0.28f) };

    Transform rig, torso, head;
    readonly Transform[] thighs = new Transform[2], shins = new Transform[2], arms = new Transform[2], hands = new Transform[2]; // left, right
    readonly Model[] models = new Model[10];
    int modelCount;

    // What makes each one move differently.
    float phase, limp, lean, headTilt, reach, slash;
    readonly float[] armPitch = new float[2], armYaw = new float[2], elbow = new float[2];

    void Build()
    {
        int skin = Random.Range(0, ZombieModels.Skins), outfit = kind == Kind.Walker ? Random.Range(0, ZombieModels.Outfits) : 0;
        int look = ZombieModels.Variant((int)kind, skin, outfit);
        Color flesh = Make.Vary(ZombieModels.SkinTones[skin], 0.12f), shirt = Make.Vary(Shirts[Random.Range(0, Shirts.Length)], 0.2f), trousers = Make.Vary(Trousers[Random.Range(0, Trousers.Length)], 0.2f);
        if (outfit == 1) shirt = trousers = Make.Vary(new Color(0.2f, 0.2f, 0.23f), 0.35f); // a suit
        if (outfit == 5) shirt = Make.Vary(new Color(0.55f, 0.64f, 0.62f), 0.1f);            // a hospital gown

        float seed = Random.value, wide = size * (kind == Kind.Walker ? Random.Range(0.94f, 1.1f) : 1f);
        rig = new GameObject("Rig").transform;
        rig.SetParent(transform, false);
        rig.localPosition = Vector3.down; // feet
        rig.localScale = new Vector3(wide, size, wide);

        Transform Part(Shape shape, Transform parent, Vector3 pos, Color tint)
        {
            var m = models[modelCount++] = Model.Add(shape, parent, pos, look, tint, seed);
            m.Blood = bloodied;
            return m.transform;
        }

        bloodied = Random.Range(0f, 0.45f);
        torso = Part(Shape.ZombieTorso, rig, new Vector3(0, Hip, 0), shirt);
        head = Part(Shape.ZombieHead, torso, new Vector3(0, 0.95f, 0.05f), flesh);
        head.localScale = Vector3.one * (kind == Kind.Brute ? 0.95f : 0.88f);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f, hip = kind == Kind.Brute ? 0.155f : kind == Kind.Runner ? 0.095f : 0.115f, shoulder = kind == Kind.Brute ? 0.4f : kind == Kind.Runner ? 0.18f : 0.215f;
            thighs[i] = Part(Shape.ZombieThigh, rig, new Vector3(side * hip, Hip, 0), trousers);
            shins[i] = Part(Shape.ZombieShin, thighs[i], new Vector3(0, -Thigh, 0), trousers);
            arms[i] = Part(Shape.ZombieArm, torso, new Vector3(side * shoulder, kind == Kind.Brute ? 0.66f : 0.6f, 0), shirt);
            hands[i] = Part(Shape.ZombieHand, arms[i], new Vector3(0, 0, 0.31f), shirt);
            armPitch[i] = kind == Kind.Runner ? Random.Range(-34f, -8f) : kind == Kind.Brute ? Random.Range(6f, 22f) : Random.Range(-30f, 10f);
            armYaw[i] = side * (kind == Kind.Walker ? Random.Range(-10f, 6f) : Random.Range(4f, 16f));
            elbow[i] = kind == Kind.Runner ? Random.Range(-60f, -30f) : Random.Range(-32f, 4f);
        }
        phase = Random.Range(0f, 6.283f);
        limp = kind == Kind.Walker ? Random.Range(0f, 0.75f) : 0f;
        lean = kind == Kind.Runner ? 16f : kind == Kind.Brute ? -4f : Random.Range(-6f, 9f);
        headTilt = Random.Range(-22f, 22f);
    }

    float flash, flinch, flinchTurn, bloodied;

    void Paint()
    {
        for (int i = 0; i < modelCount; i++)
        {
            models[i].Flash = Mathf.Clamp01(flash / 0.09f);
            models[i].Blood = bloodied;
        }
    }

    /// <summary>pace: 0 = standing about, 1 = coming at full speed.</summary>
    void Pose(float pace)
    {
        float dt = Time.deltaTime;
        // Long steps when fast, and feet that keep up with the ground.
        float swing = Mathf.Lerp(20f, kind == Kind.Runner ? 52f : 42f, Mathf.Clamp01((speed / size - 1.5f) / 6f)) * pace;
        float strideLength = 2f * (Thigh + Shin) * size * Mathf.Sin(Mathf.Max(swing, 12f) * Mathf.Deg2Rad);
        phase += dt * Mathf.Lerp(1.2f, Mathf.Min(speed * Mathf.PI / strideLength, 17f), pace);
        flinch = Mathf.Lerp(flinch, 0f, 1f - Mathf.Exp(-9f * dt));
        slash = Mathf.MoveTowards(slash, Attacking ? 1f : 0f, dt * 5f);

        float sway = Mathf.Sin(phase), down = 0f;
        for (int i = 0; i < 2; i++)
        {
            float p = phase + i * Mathf.PI, lame = i == 0 ? limp : 0f; // one leg may drag, stiff
            float thigh = -Mathf.Sin(p) * swing * (1f - lame * 0.5f) - 5f, knee = 9f + Mathf.Max(0f, Mathf.Cos(p)) * (18f + swing * 1.15f) * pace * (1f - lame);
            thighs[i].localRotation = Quaternion.Euler(thigh, (i == 0 ? -1f : 1f) * (6f + lame * 16f), 0);
            shins[i].localRotation = Quaternion.Euler(knee, 0, 0);
            down = Mathf.Max(down, Thigh * Mathf.Cos(thigh * Mathf.Deg2Rad) + Shin * Mathf.Cos((thigh + knee) * Mathf.Deg2Rad));

            // Arms: grasping ahead when close, dangling when far; clawing at whoever is in reach.
            float idle = Mathf.Sin(phase * 0.5f + i * 2.4f) * 9f, hang = kind == Kind.Runner ? 34f : 52f;
            float pitch = Mathf.Lerp(hang + Mathf.Sin(p) * swing * 0.5f, armPitch[i] + idle, reach);
            float claw = Mathf.Sin(Time.time * 9f + (kind == Kind.Brute ? 0f : i * Mathf.PI));
            pitch = Mathf.Lerp(pitch, -38f + claw * 48f, slash);
            arms[i].localRotation = Quaternion.Euler(pitch - flinch * 25f, armYaw[i] * (1f - slash) + (i == 0 ? 7f : -7f) * reach, 0);
            hands[i].localRotation = Quaternion.Euler(Mathf.Lerp(elbow[i] * (0.35f + 0.65f * reach) - idle, -20f - claw * 24f, slash), 0, 0);
        }

        rig.localPosition = new Vector3(0, -1f - (Hip - down) * size, 0); // the lower foot touches the ground
        rig.localRotation = Quaternion.Euler(0, 0, sway * (2f + limp * 5f) * pace);
        torso.localRotation = Quaternion.Euler(18f + lean * pace + Mathf.Sin(phase * 2f) * 2.5f * pace + slash * (6f + 8f * Mathf.Sin(Time.time * 9f)) - flinch * 26f, -sway * 9f * pace + flinch * flinchTurn, -sway * 6f);
        head.localRotation = Quaternion.Euler(-16f - lean * 0.8f * pace - flinch * 22f, sway * 6f - flinch * flinchTurn * 0.6f, headTilt + Mathf.Sin(phase * 0.5f) * 7f);
    }

    // ---------------------------------------------------------------- death

    enum Fall { Backwards, Forwards, Thrown }
    Fall fall;
    float deathT, bleed, spin, twist;
    Vector3 thrown;
    bool headless, landed;

    void Die()
    {
        float dt = Time.deltaTime;
        deathT += dt;
        float flat = fall == Fall.Forwards ? 0.16f : 0.15f; // half the thickness of a body lying down
        if (fall == Fall.Thrown)
        {
            // Off its feet, tumbling, and down on its back.
            thrown.y -= 20f * dt;
            var at = transform.position + thrown * dt;
            float edge = Street.Half - 1.2f;
            at.x = Mathf.Clamp(at.x, -edge, edge); at.z = Mathf.Clamp(at.z, -edge, edge);
            if (at.y <= 1f && thrown.y < 0f) { at.y = 1f; thrown = new Vector3(thrown.x * 0.3f, landed || thrown.y > -2f ? 0f : -thrown.y * 0.25f, thrown.z * 0.3f); landed = true; }
            transform.position = at;
            spin = landed ? Mathf.MoveTowards(spin, -90f, dt * 420f) : spin - dt * 300f;
            if (spin < -90f && landed) spin = -90f;
            float down = Mathf.Clamp01(-spin / 90f);
            rig.localRotation = Quaternion.Euler(spin, 0, 0);
            rig.localPosition = new Vector3(0, -1f + flat * size * down, 0);
            Limp(down);
        }
        else if (fall == Fall.Backwards)
        {
            float t = Mathf.Clamp01(deathT / 0.45f), f = t * t;
            if (t >= 1f) f = 1f - 0.05f * Mathf.Abs(Mathf.Sin((deathT - 0.45f) * 16f)) * Mathf.Exp(-(deathT - 0.45f) * 9f); // hits the ground and settles
            rig.localRotation = Quaternion.Euler(-90f * f, twist * f, 0);
            rig.localPosition = new Vector3(0, -1f + flat * size * f, 0);
            Limp(f);
        }
        else
        {
            // Down on its knees, then onto its face.
            float kneel = Mathf.SmoothStep(0f, 1f, deathT / 0.3f), topple = Mathf.Clamp01((deathT - 0.28f) / 0.4f);
            topple *= topple;
            for (int i = 0; i < 2; i++)
            {
                thighs[i].localRotation = Quaternion.Euler(Mathf.Lerp(-18f, 0f, kneel) + topple * 4f, (i == 0 ? -10f : 10f), 0);
                shins[i].localRotation = Quaternion.Euler(Mathf.Lerp(12f, 88f, kneel) * (1f - topple * 0.9f), 0, 0);
            }
            rig.localRotation = Quaternion.Euler(88f * topple, 0, twist * topple * 0.4f);
            rig.localPosition = new Vector3(0, Mathf.Lerp(-1f - (Thigh - 0.02f) * size * kneel, -1f + flat * size, topple), 0);
            torso.localRotation = Quaternion.Euler(Mathf.Lerp(24f, 4f, topple), 0, 0);
            head.localRotation = Quaternion.Euler(Mathf.Lerp(20f, -10f, topple), twist * topple, 0);
            for (int i = 0; i < 2; i++) { arms[i].localRotation = Quaternion.Euler(Mathf.Lerp(70f, -70f, topple), (i == 0 ? -28f : 28f) * topple, 0); hands[i].localRotation = Quaternion.Euler(Mathf.Lerp(0f, -12f, topple), 0, 0); }
        }

        if (headless && deathT < 1.1f)
        {
            bleed += dt * 26f * (1.1f - deathT);
            for (; bleed >= 1f; bleed -= 1f) ZombieFx.Bleed(owner.transform, torso.TransformPoint(new Vector3(0, 0.84f, 0.03f)), torso.up, 0f);
        }
        // Rot away to nothing.
        float rot = Mathf.Clamp01((deathT - 1.7f) / 1.7f);
        if (rot > 0f) for (int i = 0; i < modelCount; i++) models[i].Rot = rot;
        if (deathT > 3.5f) Destroy(gameObject);
    }

    /// <summary>Limbs go slack as it falls on its back.</summary>
    void Limp(float t)
    {
        float k = 1f - Mathf.Exp(-14f * Time.deltaTime);
        void To(Transform part, float pitch, float yaw, float roll) => part.localRotation = Quaternion.Slerp(part.localRotation, Quaternion.Euler(pitch, yaw, roll), k);
        To(torso, 4f, twist * 0.2f, 0);
        To(head, -12f, twist, headTilt);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            To(thighs[i], -10f * (1f - t) - (i == 0 ? 14f : 2f), side * (12f + Mathf.Abs(twist) * 0.3f), 0);
            To(shins[i], i == 0 ? 34f : 8f, 0, 0);
            To(arms[i], Mathf.Lerp(-20f, 0f, t), side * (62f + headTilt * 0.7f), 0); // flung wide
            To(hands[i], -14f, side * 22f, 0);
        }
    }

    // ---------------------------------------------------------------- life

    void Update()
    {
        float dt = Time.deltaTime;
        if (flash > 0f) { flash -= dt; Paint(); }

        if (Dead) { Die(); return; }

        if (rise < 1f)
        {
            // Claw out of the ground.
            rise = Mathf.Min(1f, rise + dt * 1.3f);
            reach = 1f;
            Pose(0f);
            float under = 1f - rise;
            rig.localPosition += Vector3.down * 2.05f * size * under * (0.75f + 0.25f * under);
            rig.localRotation = Quaternion.Euler(-14f * under, 0, Mathf.Sin(rise * 26f) * 9f * under);
            for (int i = 0; i < 2; i++) arms[i].localRotation *= Quaternion.Euler((-70f + Mathf.Sin(rise * 22f + i * Mathf.PI) * 30f) * under, 0, 0);
            if (rise >= 1f) cc.enabled = true;
            return;
        }

        float pace = 0f;
        if (owner.IsPlaying)
        {
            var target = owner.NearestLivingPlayer(transform.position);
            if (target != null)
            {
                var d = target.transform.position - transform.position; d.y = 0;
                reach = Mathf.MoveTowards(reach, d.magnitude < 9f || kind == Kind.Runner ? 1f : 0.25f, dt * 1.5f);
                d = Steer(d);
                if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), (kind == Kind.Runner ? 420f : 240f) * dt);
                cc.SimpleMove(transform.forward * speed + knock);
                pace = 1f;
            }
            knock = Vector3.Lerp(knock, Vector3.zero, 1f - Mathf.Exp(-8f * dt));
        }
        Pose(pace);
    }

    /// <summary>Head straight for the target, but slide around cars, crates and trees instead of walking into them.</summary>
    Vector3 Steer(Vector3 toTarget)
    {
        detourTimer -= Time.deltaTime;
        feelTimer -= Time.deltaTime;
        if (feelTimer <= 0f && toTarget.magnitude > 1.5f)
        {
            feelTimer = Random.Range(0.12f, 0.2f);
            var ahead = toTarget.normalized;
            if (Physics.Raycast(transform.position + Vector3.down * 0.5f, ahead, out var hit, Mathf.Min(2.2f, toTarget.magnitude)) && !(hit.collider is CharacterController))
            {
                var along = Vector3.Cross(Vector3.up, hit.normal); along.y = 0f;
                // Keep going the same way round; otherwise take the side that loses least ground.
                float side = Vector3.Dot(along, detourTimer > 0f ? detour : ahead + transform.right * 0.05f);
                detour = (along * (side >= 0f ? 1f : -1f) + new Vector3(hit.normal.x, 0, hit.normal.z) * 0.25f).normalized;
                detourTimer = 0.45f;
            }
        }
        return detourTimer > 0f ? detour : toTarget;
    }

    /// <summary>point: where the bullet went in. blast: caught in an explosion.</summary>
    public void Hit(FpsPlayer shooter, Vector3 dir, int damage, bool headshot, Vector3? point = null, bool blast = false)
    {
        if (!Active) return;
        var flatDir = new Vector3(dir.x, 0, dir.z).normalized;
        knock = flatDir * (kind == Kind.Brute ? 1.2f : 3f);
        var world = owner.transform;
        var at = headshot ? head.position : point.HasValue ? point.Value + dir * 0.2f : transform.position + Vector3.up * 0.3f;
        Sfx.Play(headshot ? Sound.Headshot : Sound.Hit, 0.6f);
        health -= damage;
        flash = 0.09f;
        flinch = kind == Kind.Brute ? 0.4f : 1f;
        flinchTurn = Vector3.Dot(at - transform.position, transform.right) > 0f ? 40f : -40f;
        bloodied = Mathf.Min(bloodied + 0.4f * damage / fullHealth, 0.75f);
        Paint();
        ZombieFx.Bleed(world, at, flatDir, health > 0 ? 1f : 2f);
        if (health > 0) return;

        Dead = true;
        cc.enabled = false;
        shooter.Kills++;
        twist = Random.Range(-35f, 35f);
        fall = blast ? Fall.Thrown : headshot || kind == Kind.Runner || Random.value < 0.55f ? Fall.Backwards : Fall.Forwards;
        if (flatDir != Vector3.zero) transform.rotation = Quaternion.LookRotation(-flatDir); // fall away from the shooter
        if (blast)
        {
            thrown = flatDir * Random.Range(3f, 6f) * (kind == Kind.Brute ? 0.5f : 1f) + Vector3.up * Random.Range(4f, 7f) * (kind == Kind.Brute ? 0.6f : 1f);
            ZombieFx.Gore(world, transform.position + Vector3.up * 0.2f, flatDir, 4, 7f);
        }
        float reachOut = blast ? 0f : (fall == Fall.Forwards ? -1f : 1f) * 1.1f * size; // where the chest lands
        ZombieFx.Stain(world, transform.position + flatDir * reachOut, ZombieFx.Blood, (kind == Kind.Brute ? 1.1f : 0.8f) * Random.Range(0.85f, 1.15f), 14f, 2.2f);
        if (headshot)
        {
            headless = true;
            head.gameObject.SetActive(false);
            Model.Add(Shape.Gib, torso, new Vector3(0, 0.845f, 0.03f), 0).transform.localScale = new Vector3(0.75f, 0.9f, 0.95f) * (kind == Kind.Brute ? 1.7f : 1f); // stump
            ZombieFx.Bleed(world, at, flatDir, 4f);
            ZombieFx.Gore(world, at, flatDir, 6, 6f);
        }
        Sfx.Play(Sound.ZombieDie, 0.7f, kind == Kind.Brute ? 0.7f : kind == Kind.Runner ? 1.3f : 1f);
        owner.DropLoot(transform.position, kind == Kind.Brute);
    }
}
