using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// First-person, split-screen, at night in a foggy lot lit by street lamps. Zombies crawl out of
/// the ground and swarm both players. No friendly fire: bullets pass through players.
/// Last one standing wins. On time-out: most kills, then most health.
/// </summary>
public class ZombieSurvival : Scenario
{
    public override string Title => "Zombie Survival";
    public override string Instructions => "First person, split screen. Survive the endless horde — it only gets worse until nobody can. No friendly fire. Last one standing wins.";
    public override string ControlsHint => "P1: Mouse look, W A S D move, Space jump, Click shoot      P2: Gamepad — or Arrows move, I J K L look, R-Shift jump, Enter shoot";
    public override bool UsesMouse => true;
    public override float TimeLimit => 100000f; // effectively unlimited; see Endless
    public override bool Endless => true;
    const int MaxZombies = 160;

    // Difficulty climbs forever with survival time: faster spawns, bigger groups, faster and
    // harder-biting zombies, more brutes. By ~3 minutes zombies outrun you.
    float SpawnInterval => Mathf.Max(0.12f, 2.0f * Mathf.Exp(-Elapsed / 45f));
    int SpawnGroup => 1 + Mathf.FloorToInt(Elapsed / 35f);
    float SpeedScale => 1f + Elapsed / 90f;
    float BiteScale => 1f + Elapsed / 100f;
    float BruteChance => Elapsed < 20f ? 0f : Mathf.Min(0.5f, 0.1f + Elapsed / 400f);

    const float ArenaHalf = 25f;
    static readonly Color Fog = new Color(0.12f, 0.13f, 0.19f);
    static readonly Color LampWarm = new Color(1f, 0.78f, 0.48f);
    static readonly Color Concrete = new Color(0.4f, 0.39f, 0.37f);

    readonly FpsPlayer[] players = new FpsPlayer[2];
    readonly List<Zombie> zombies = new List<Zombie>();
    readonly List<Vector3> occupied = new List<Vector3>(); // x, z = position; y = radius
    float spawnTimer = 1f;

    public override void BuildWorld()
    {
        Make.Atmosphere(new Color(0.32f, 0.34f, 0.48f), new Color(0.2f, 0.19f, 0.23f), new Color(0.08f, 0.08f, 0.08f), Fog, 0.035f);
        Make.Sun(transform, new Color(0.66f, 0.72f, 1f), 0.45f, new Vector3(38, -60, 0)); // moonlight
        BuildGround();
        BuildWalls();
        BuildProps();
        BuildPlayers();
    }

    // ---------------------------------------------------------------- world

    GameObject Flat(Vector3 pos, Vector3 scale, Color c, string name) =>
        Make.NoShadow(Make.Prim(PrimitiveType.Cube, transform, pos, scale, c, name, collider: false));

    void BuildGround()
    {
        Make.Look(Make.Prim(PrimitiveType.Cube, transform, new Vector3(0, -0.5f, 0), new Vector3(ArenaHalf * 2, 1, ArenaHalf * 2), new Color(0.17f, 0.22f, 0.15f), "Ground"), 0.05f);
        for (int i = 0; i < 40; i++)
        {
            float s = Random.Range(2f, 5f);
            Flat(new Vector3(Random.Range(-23f, 23f), 0.003f, Random.Range(-23f, 23f)), new Vector3(s, 0.01f, s * Random.Range(0.6f, 1.4f)),
                 Make.Vary(new Color(0.2f, 0.27f, 0.16f), 0.2f), "Patch").transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 90f), 0);
        }

        var asphalt = new Color(0.15f, 0.15f, 0.17f);
        Make.Look(Flat(new Vector3(0, 0.006f, 0), new Vector3(ArenaHalf * 2, 0.012f, 7f), asphalt, "Road"), 0.3f);
        Make.Look(Flat(new Vector3(0, 0.007f, 0), new Vector3(7f, 0.012f, ArenaHalf * 2), asphalt, "Road"), 0.3f);
        var paint = new Color(0.85f, 0.72f, 0.25f);
        for (float t = -23f; t <= 23f; t += 3f)
        {
            if (Mathf.Abs(t) < 5f) continue;
            Flat(new Vector3(t, 0.014f, 0), new Vector3(1.4f, 0.01f, 0.15f), paint, "Dash");
            Flat(new Vector3(0, 0.014f, t), new Vector3(0.15f, 0.01f, 1.4f), paint, "Dash");
        }
    }

    void BuildWalls()
    {
        for (int i = 0; i < 4; i++)
        {
            bool alongZ = i < 2;
            float s = i % 2 == 0 ? 1 : -1;
            var centre = alongZ ? new Vector3(s * ArenaHalf, 0, 0) : new Vector3(0, 0, s * ArenaHalf);
            var len = alongZ ? new Vector3(1, 1, ArenaHalf * 2) : new Vector3(ArenaHalf * 2, 1, 1);
            Make.Look(Make.Prim(PrimitiveType.Cube, transform, centre + Vector3.up * 1.6f, Vector3.Scale(len, new Vector3(1, 3.2f, 1)), Concrete, "Wall"), 0.1f);
            Make.Prim(PrimitiveType.Cube, transform, centre + Vector3.up * 3.3f, alongZ ? new Vector3(1.3f, 0.25f, ArenaHalf * 2 + 1) : new Vector3(ArenaHalf * 2 + 1, 0.25f, 1.3f), Make.Shade(Concrete, 0.75f), "Cap", collider: false);
            for (float t = -ArenaHalf; t <= ArenaHalf; t += 5f)
            {
                var p = alongZ ? new Vector3(centre.x, 1.8f, t) : new Vector3(t, 1.8f, centre.z);
                Make.Prim(PrimitiveType.Cube, transform, p, new Vector3(1.4f, 3.6f, 1.4f), Make.Shade(Concrete, 0.85f), "Post", collider: false);
            }
        }
    }

    Vector3 FreeSpot(float radius)
    {
        var p = Vector3.zero;
        for (int attempt = 0; attempt < 40; attempt++)
        {
            p = new Vector3(Random.Range(-21f, 21f), 0, Random.Range(-21f, 21f));
            if (Mathf.Abs(p.x) < 9f && Mathf.Abs(p.z) < 6f) continue; // keep the start area clear
            bool clear = true;
            foreach (var o in occupied)
                if (new Vector2(o.x - p.x, o.z - p.z).magnitude < o.y + radius + 1.5f) { clear = false; break; }
            if (clear) break;
        }
        occupied.Add(new Vector3(p.x, radius, p.z));
        return p;
    }

    void BuildProps()
    {
        // Street lamps beside the roads.
        // Position, and which way the arm reaches (toward the road).
        var lampSpots = new[] { new Vector3(4.6f, 0, -14), new Vector3(-4.6f, 0, 11), new Vector3(4.6f, 0, 19), new Vector3(14, 0, 4.6f), new Vector3(-16, 0, -4.6f), new Vector3(-21, 0, 4.6f) };
        var lampArms = new[] { Vector3.left, Vector3.right, Vector3.left, Vector3.back, Vector3.forward, Vector3.back };
        for (int i = 0; i < lampSpots.Length; i++)
        {
            occupied.Add(new Vector3(lampSpots[i].x, 1f, lampSpots[i].z));
            StreetLamp(lampSpots[i], lampArms[i]);
        }

        for (int i = 0; i < 3; i++) Car(FreeSpot(2.4f));
        for (int i = 0; i < 9; i++) Crate(FreeSpot(1.1f));
        for (int i = 0; i < 8; i++) Barrel(FreeSpot(0.6f), i < 2);
        for (int i = 0; i < 4; i++) Barrier(FreeSpot(1.6f));
        for (int i = 0; i < 6; i++) DeadTree(FreeSpot(0.6f));
    }

    void StreetLamp(Vector3 p, Vector3 armDir)
    {
        var metal = new Color(0.2f, 0.2f, 0.23f);
        Make.Look(Make.Prim(PrimitiveType.Cylinder, transform, p + Vector3.up * 2.6f, new Vector3(0.18f, 2.6f, 0.18f), metal, "Pole"), 0.5f, 0.6f);
        var arm = Make.Prim(PrimitiveType.Cube, transform, p + Vector3.up * 5.15f + armDir * 0.6f, new Vector3(0.1f, 0.1f, 1.2f), metal, "Arm", collider: false);
        arm.transform.localRotation = Quaternion.LookRotation(armDir);
        var bulb = p + Vector3.up * 5f + armDir * 1.15f;
        Make.Prim(PrimitiveType.Cube, transform, bulb + Vector3.up * 0.12f, new Vector3(0.5f, 0.12f, 0.5f), metal, "Shade", collider: false);
        Make.Glow(PrimitiveType.Sphere, transform, bulb, Vector3.one * 0.32f, LampWarm, "Bulb");
        Make.Glow(PrimitiveType.Sphere, transform, bulb, Vector3.one * 1.3f, UI.Alpha(LampWarm, 0.14f), "Halo");
        Make.Glow(PrimitiveType.Cylinder, transform, new Vector3(bulb.x, 0.02f, bulb.z), new Vector3(7f, 0.004f, 7f), UI.Alpha(LampWarm, 0.06f), "LightPool");
        Make.Lamp(transform, bulb + Vector3.down * 0.2f, LampWarm, 15f, 1.8f);
    }

    void Car(Vector3 p)
    {
        var car = new GameObject("Car").transform;
        car.SetParent(transform, false);
        car.localPosition = p;
        car.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        var colors = new[] { new Color(0.45f, 0.14f, 0.12f), new Color(0.15f, 0.35f, 0.38f), new Color(0.6f, 0.55f, 0.45f), new Color(0.25f, 0.27f, 0.32f) };
        Make.Look(Make.Prim(PrimitiveType.Cube, car, new Vector3(0, 0.75f, 0), new Vector3(4f, 0.9f, 1.9f), colors[Random.Range(0, colors.Length)], "Body"), 0.55f, 0.25f);
        Make.Look(Make.Prim(PrimitiveType.Cube, car, new Vector3(-0.25f, 1.48f, 0), new Vector3(2.2f, 0.6f, 1.7f), new Color(0.08f, 0.1f, 0.13f), "Cabin"), 0.92f);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Make.Prim(PrimitiveType.Cylinder, car, new Vector3(x * 1.3f, 0.38f, z * 0.95f), new Vector3(0.75f, 0.12f, 0.75f), new Color(0.06f, 0.06f, 0.07f), "Wheel", collider: false)
                    .transform.localRotation = Quaternion.Euler(90, 0, 0);
        Make.Glow(PrimitiveType.Cube, car, new Vector3(2.01f, 0.85f, 0.6f), new Vector3(0.04f, 0.16f, 0.35f), new Color(1f, 0.95f, 0.75f), "Headlight");
        Make.Glow(PrimitiveType.Cube, car, new Vector3(-2.01f, 0.85f, 0.65f), new Vector3(0.04f, 0.14f, 0.3f), new Color(0.9f, 0.1f, 0.1f), "Taillight");
        Make.Glow(PrimitiveType.Cube, car, new Vector3(-2.01f, 0.85f, -0.65f), new Vector3(0.04f, 0.14f, 0.3f), new Color(0.9f, 0.1f, 0.1f), "Taillight");
    }

    void Crate(Vector3 p)
    {
        var wood = Make.Vary(new Color(0.5f, 0.36f, 0.22f), 0.1f);
        int stack = Random.value < 0.35f ? 2 : 1;
        for (int i = 0; i < stack; i++)
        {
            float s = i == 0 ? 1.5f : 1.1f;
            var pos = new Vector3(p.x, i == 0 ? 0.75f : 2.05f, p.z);
            var c = Make.Look(Make.Prim(PrimitiveType.Cube, transform, pos, Vector3.one * s, wood, "Crate"), 0.1f);
            c.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 90f), 0);
            var band = Make.Shade(wood, 0.6f);
            Make.Prim(PrimitiveType.Cube, c.transform, new Vector3(0, 0.36f, 0), new Vector3(1.03f, 0.1f, 1.03f), band, "Band", collider: false);
            Make.Prim(PrimitiveType.Cube, c.transform, new Vector3(0, -0.36f, 0), new Vector3(1.03f, 0.1f, 1.03f), band, "Band", collider: false);
        }
    }

    void Barrel(Vector3 p, bool toxic)
    {
        var c = toxic ? new Color(0.85f, 0.65f, 0.1f) : Make.Vary(new Color(0.5f, 0.2f, 0.12f), 0.15f);
        Make.Look(Make.Prim(PrimitiveType.Cylinder, transform, new Vector3(p.x, 0.6f, p.z), new Vector3(0.9f, 0.6f, 0.9f), c, "Barrel"), 0.4f, 0.3f);
        foreach (float y in new[] { 0.3f, 0.9f })
            Make.Prim(PrimitiveType.Cylinder, transform, new Vector3(p.x, y, p.z), new Vector3(0.94f, 0.03f, 0.94f), Make.Shade(c, 0.6f), "Ring", collider: false);
        if (!toxic) return;
        var ooze = new Color(0.4f, 1f, 0.3f);
        Make.Glow(PrimitiveType.Cylinder, transform, new Vector3(p.x, 1.21f, p.z), new Vector3(0.78f, 0.01f, 0.78f), ooze, "Ooze");
        Make.Glow(PrimitiveType.Cylinder, transform, new Vector3(p.x, 0.02f, p.z + 0.2f), new Vector3(2.2f, 0.004f, 1.6f), UI.Alpha(ooze, 0.35f), "Puddle");
        Make.Lamp(transform, new Vector3(p.x, 1.6f, p.z), ooze, 6f, 1.4f);
    }

    void Barrier(Vector3 p)
    {
        var b = Make.Look(Make.Prim(PrimitiveType.Cube, transform, new Vector3(p.x, 0.45f, p.z), new Vector3(3f, 0.9f, 0.55f), Make.Shade(Concrete, 1.15f), "Barrier"), 0.1f);
        b.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 180f), 0);
        Make.Prim(PrimitiveType.Cube, b.transform, new Vector3(0, 0.25f, 0), new Vector3(1.005f, 0.14f, 1.02f), new Color(0.85f, 0.35f, 0.12f), "Stripe", collider: false);
    }

    void DeadTree(Vector3 p)
    {
        var bark = new Color(0.2f, 0.16f, 0.12f);
        float h = Random.Range(1.6f, 2.4f);
        Make.Prim(PrimitiveType.Cylinder, transform, new Vector3(p.x, h, p.z), new Vector3(0.4f, h, 0.4f), bark, "Trunk");
        int branches = Random.Range(3, 6);
        for (int i = 0; i < branches; i++)
        {
            var rot = Quaternion.Euler(Random.Range(35f, 65f), Random.Range(0f, 360f), 0);
            float len = Random.Range(0.6f, 1.1f);
            var basePos = new Vector3(p.x, h * Random.Range(1.2f, 1.9f), p.z);
            var b = Make.Prim(PrimitiveType.Cylinder, transform, basePos + rot * Vector3.up * len, new Vector3(0.14f, len, 0.14f), bark, "Branch", collider: false);
            b.transform.localRotation = rot;
        }
    }

    void BuildPlayers()
    {
        for (int p = 0; p < 2; p++)
        {
            var c = Make.PlayerColors[p];
            var go = new GameObject(Make.PlayerName(p));
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(p == 0 ? -3 : 3, 1, 0);
            var cc = go.AddComponent<CharacterController>();
            cc.height = 2f; cc.radius = 0.4f;

            // Body, pivoting at the feet so it can fall over.
            var body = new GameObject("Body").transform;
            body.SetParent(go.transform, false);
            body.localPosition = new Vector3(0, -1, 0);
            Make.Prim(PrimitiveType.Capsule, body, new Vector3(0, 0.55f, 0), new Vector3(0.5f, 0.55f, 0.5f), new Color(0.18f, 0.2f, 0.24f), "Legs", collider: false);
            Make.Look(Make.Prim(PrimitiveType.Capsule, body, new Vector3(0, 1.2f, 0), new Vector3(0.78f, 0.5f, 0.6f), c, "Torso", collider: false), 0.3f);
            Make.Prim(PrimitiveType.Cube, body, new Vector3(0, 1.25f, 0.26f), new Vector3(0.5f, 0.3f, 0.1f), Make.Shade(c, 0.55f), "Vest", collider: false);
            Make.Prim(PrimitiveType.Sphere, body, new Vector3(0, 1.72f, 0), Vector3.one * 0.5f, new Color(0.85f, 0.68f, 0.55f), "Head", collider: false);
            Make.Look(Make.Prim(PrimitiveType.Sphere, body, new Vector3(0, 1.8f, -0.02f), new Vector3(0.56f, 0.4f, 0.56f), Make.Shade(c, 0.55f), "Helmet", collider: false), 0.5f);
            Make.Glow(PrimitiveType.Cube, body, new Vector3(0, 1.74f, 0.23f), new Vector3(0.42f, 0.1f, 0.08f), Color.Lerp(c, Color.white, 0.35f), "Visor");

            var cam = Make.Cam(go.transform, "Eyes", Fog);
            cam.transform.localPosition = new Vector3(0, 0.72f, 0);
            cam.gameObject.AddComponent<PlayerView>().Player = p; // split screen / full screen as the mode requires
            cam.fieldOfView = 72;
            cam.nearClipPlane = 0.32f; // hides our own head and visor

            // Gun held in view.
            var gun = new GameObject("Gun").transform;
            gun.SetParent(cam.transform, false);
            gun.localPosition = new Vector3(0.24f, -0.22f, 0.62f);
            var metal = new Color(0.12f, 0.12f, 0.14f);
            Make.NoShadow(Make.Look(Make.Prim(PrimitiveType.Cube, gun, Vector3.zero, new Vector3(0.12f, 0.15f, 0.5f), metal, "Receiver", collider: false), 0.6f, 0.6f));
            Make.NoShadow(Make.Look(Make.Prim(PrimitiveType.Cube, gun, new Vector3(0, 0.03f, 0.35f), new Vector3(0.06f, 0.06f, 0.3f), metal, "Barrel", collider: false), 0.7f, 0.8f));
            Make.NoShadow(Make.Prim(PrimitiveType.Cube, gun, new Vector3(0, -0.13f, -0.08f), new Vector3(0.1f, 0.18f, 0.1f), metal, "Grip", collider: false));
            Make.Glow(PrimitiveType.Cube, gun, new Vector3(0.065f, 0.02f, 0), new Vector3(0.01f, 0.03f, 0.4f), c, "Stripe");
            var muzzle = Make.Glow(PrimitiveType.Sphere, gun, new Vector3(0, 0.03f, 0.55f), Vector3.zero, new Color(1f, 0.85f, 0.45f), "MuzzleFlash").transform;
            var flash = Make.Lamp(gun, new Vector3(0, 0.03f, 0.6f), new Color(1f, 0.8f, 0.45f), 8f, 0f);

            players[p] = go.AddComponent<FpsPlayer>();
            players[p].Init(this, p, cam, body, gun, muzzle, flash);
        }
    }

    // ---------------------------------------------------------------- round logic

    protected override void Tick()
    {
        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            spawnTimer = SpawnInterval;
            for (int i = 0; i < SpawnGroup && zombies.Count < MaxZombies; i++) SpawnZombie();
        }

        zombies.RemoveAll(z => z == null);
        foreach (var z in zombies)
        {
            if (!z.Active) continue;
            bool biting = false;
            foreach (var p in players)
            {
                if (!p.Alive) continue;
                var d = p.transform.position - z.transform.position; d.y = 0;
                if (d.sqrMagnitude < 1.3f * 1.3f) { p.Damage(30f * BiteScale * Time.deltaTime); biting = true; }
            }
            z.Attacking = biting;
        }

        bool a0 = players[0].Alive, a1 = players[1].Alive;
        if (!a0 && !a1) DeclareWinner(-1);
        else if (!a0) DeclareWinner(1);
        else if (!a1) DeclareWinner(0);
    }

    protected override int DecideOnTimeout()
    {
        if (players[0].Kills != players[1].Kills) return players[0].Kills > players[1].Kills ? 0 : 1;
        if (Mathf.Abs(players[0].Health - players[1].Health) > 1f) return players[0].Health > players[1].Health ? 0 : 1;
        return -1;
    }

    void SpawnZombie()
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            float edge = ArenaHalf - 2.5f;
            var pos = Random.value < 0.5f
                ? new Vector3(Random.Range(-edge, edge), 1, Random.value < 0.5f ? -edge : edge)
                : new Vector3(Random.value < 0.5f ? -edge : edge, 1, Random.Range(-edge, edge));
            bool tooClose = false;
            foreach (var p in players) if ((p.transform.position - pos).sqrMagnitude < 64f) tooClose = true;
            if (tooClose) continue;

            var go = new GameObject("Zombie");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            var cc = go.AddComponent<CharacterController>();
            bool brute = Random.value < BruteChance;
            cc.height = 2f; cc.radius = brute ? 0.55f : 0.4f;
            var z = go.AddComponent<Zombie>();
            z.Init(this, (brute ? 1.9f : Random.Range(2.2f, 3.6f)) * SpeedScale, brute);
            zombies.Add(z);
            Fx.Burst(transform, new Vector3(pos.x, 0.1f, pos.z), new Color(0.3f, 0.22f, 0.14f), 10, 5f, 0.18f, 0.7f, 14f);
            Sfx.Play(Sound.Spawn, 0.3f);
            return;
        }
    }

    public FpsPlayer NearestLivingPlayer(Vector3 from)
    {
        FpsPlayer best = null; float bestD = float.MaxValue;
        foreach (var p in players)
        {
            if (!p.Alive) continue;
            float d = (p.transform.position - from).sqrMagnitude;
            if (d < bestD) { bestD = d; best = p; }
        }
        return best;
    }

    /// <summary>Keyboard turning is coarse, so bend shots toward a target within a few degrees.</summary>
    public Vector3 AimAssist(FpsPlayer shooter, Vector3 origin, Vector3 forward)
    {
        var best = forward;
        float bestAngle = 1.5f; // gentle: helps gamepads and look keys, barely noticeable with a mouse
        foreach (var z in zombies) if (z != null && z.Active) Consider(origin, forward, z.transform.position + Vector3.up * 0.25f, ref best, ref bestAngle);
        return best;
    }

    static void Consider(Vector3 origin, Vector3 forward, Vector3 target, ref Vector3 best, ref float bestAngle)
    {
        var d = target - origin;
        float dist = d.magnitude;
        if (dist < 0.5f || dist > 50f) return;
        float a = Vector3.Angle(forward, d);
        if (a < bestAngle) { bestAngle = a; best = d / dist; }
    }

    // ---------------------------------------------------------------- Bot

    Transform botTarget;
    float botRethink, botAimError;

    float botStrafe, botStrafeTimer;

    public override FpsInput BotFps(int p)
    {
        var me = players[p];
        var input = new FpsInput();
        if (!me.Alive) return input;

        botRethink -= Time.deltaTime;
        if (botRethink <= 0f || botTarget == null)
        {
            botRethink = Bot.BySkill(0.8f, 0.15f);
            botAimError = Random.Range(-1f, 1f) * Bot.BySkill(8f, 0.8f);
            var zombie = NearestZombie(me.transform.position, out float zd); // no PvP: zombies only
            botTarget = zombie != null ? zombie.transform : null;
        }
        if (botTarget == null) return input;

        // Turn toward the target at a limited speed (like a human with a mouse), then fire when on target.
        var to = botTarget.position + Vector3.up * 0.3f - me.EyePosition;
        var flat = new Vector3(to.x, 0, to.z);
        float yawErr = Vector3.SignedAngle(me.transform.forward, flat, Vector3.up) + botAimError;
        float pitchErr = Mathf.Atan2(to.y, flat.magnitude) * Mathf.Rad2Deg - me.Pitch;
        float turn = Bot.BySkill(140f, 420f) * Time.deltaTime;
        input.Look = new Vector2(Mathf.Clamp(yawErr, -turn, turn), Mathf.Clamp(pitchErr, -turn, turn));
        float tolerance = Bot.BySkill(9f, 2.5f);
        input.Fire = Mathf.Abs(yawErr) < tolerance && Mathf.Abs(pitchErr) < tolerance * 1.5f && flat.magnitude < 35f
                     && Random.value < Bot.BySkill(0.35f, 1f);

        // Back off from nearby zombies, close in on distant ones, strafe now and then.
        NearestZombie(me.transform.position, out float closest);
        if (closest < 5f) input.Move.y = -1f;
        else if (flat.magnitude > 18f) input.Move.y = 1f;
        botStrafeTimer -= Time.deltaTime;
        if (botStrafeTimer <= 0f)
        {
            botStrafeTimer = Random.Range(0.6f, 1.6f);
            botStrafe = Random.value < Bot.BySkill(0.2f, 0.7f) ? (Random.value < 0.5f ? -1f : 1f) : 0f;
        }
        input.Move.x = botStrafe;
        input.Move = Vector2.ClampMagnitude(input.Move, 1f);
        input.Jump = closest < 2.5f && Random.value < Bot.BySkill(0f, 0.05f);
        return input;
    }

    Zombie NearestZombie(Vector3 from, out float distance)
    {
        Zombie best = null; distance = float.MaxValue;
        foreach (var z in zombies)
        {
            if (z == null || !z.Active) continue;
            float d = Vector3.Distance(z.transform.position, from);
            if (d < distance) { distance = d; best = z; }
        }
        return best;
    }

    // ---------------------------------------------------------------- HUD
    // Per player: health, kills, hurt flash, muzzle flash, hit marker.
    const int HudStride = 5;

    public override float[] HudData()
    {
        var d = new float[HudStride * 2];
        for (int i = 0; i < 2; i++)
        {
            var p = players[i];
            d[i * HudStride + 0] = p.Health;
            d[i * HudStride + 1] = p.Kills;
            d[i * HudStride + 2] = p.HurtFlash;
            d[i * HudStride + 3] = p.MuzzleFlash;
            d[i * HudStride + 4] = p.HitMark;
        }
        return d;
    }

    public override void DrawHud(float[] d)
    {
        if (d == null || d.Length < HudStride * 2) return;
        float h = UI.H;
        int shown = 0;

        for (int i = 0; i < 2; i++)
        {
            var view = GameManager.ViewportFor(i);
            if (!view.HasValue) continue; // the bot's / remote player's view isn't on this screen
            shown++;
            float health = d[i * HudStride], kills = d[i * HudStride + 1], hurt = d[i * HudStride + 2], muzzle = d[i * HudStride + 3], hit = d[i * HudStride + 4];
            var half = new Rect(view.Value.x * UI.W, 0, view.Value.width * UI.W, h);
            float hw = half.width;
            var c = Make.PlayerColors[i];
            var danger = new Color(1f, 0.32f, 0.27f);

            UI.Text(new Rect(half.x + 30, 22, 400, 44), Make.PlayerName(i).ToUpper(), 28, c, TextAnchor.MiddleLeft, true, 2);
            if (health <= 0f)
            {
                UI.Fill(half, new Color(0.15f, 0f, 0f, 0.65f));
                UI.Text(new Rect(half.x, h / 2 - 70, hw, 100), "ELIMINATED", 70, danger, TextAnchor.MiddleCenter, true, 3);
                UI.Text(new Rect(half.x, h / 2 + 20, hw, 50), $"{(int)kills} kills", 30, UI.Muted, TextAnchor.MiddleCenter, false, 2);
                continue;
            }
            if (hurt > 0f) UI.Vignette(half, new Color(0.85f, 0f, 0f, Mathf.Clamp01(hurt) * 0.9f));
            if (health < 30f) UI.Vignette(half, new Color(0.6f, 0f, 0f, 0.3f + 0.25f * UI.Pulse(6)));

            // Crosshair: four ticks that kick out when firing, plus a hit marker ring.
            var ctr = new Vector2(half.center.x, h / 2);
            float gap = 9f + (muzzle > 0f ? 9f : 0f), len = 14f;
            var xc = new Color(1, 1, 1, 0.9f);
            UI.Fill(new Rect(ctr.x - gap - len, ctr.y - 1.5f, len, 3), xc);
            UI.Fill(new Rect(ctr.x + gap, ctr.y - 1.5f, len, 3), xc);
            UI.Fill(new Rect(ctr.x - 1.5f, ctr.y - gap - len, 3, len), xc);
            UI.Fill(new Rect(ctr.x - 1.5f, ctr.y + gap, 3, len), xc);
            UI.Circle(ctr, 2.5f, xc);
            if (hit > 0f) UI.Circle(ctr, 12f, new Color(1f, 0.35f, 0.3f, Mathf.Clamp01(hit / 0.15f) * 0.7f));

            var hp = new Rect(half.x + 30, h - 120, 400, 90);
            UI.Panel(hp, UI.Dark);
            UI.Text(new Rect(hp.x + 22, hp.y + 8, 200, 30), "HEALTH", 18, UI.Muted, TextAnchor.MiddleLeft, true, 0);
            UI.Text(new Rect(hp.xMax - 130, hp.y + 4, 110, 40), Mathf.CeilToInt(health).ToString(), 30, health < 30f ? danger : Color.white, TextAnchor.MiddleRight, true, 0);
            UI.Bar(new Rect(hp.x + 20, hp.y + 46, hp.width - 40, 28), health / 100f, health < 30f ? danger : c);

            var kp = new Rect(half.xMax - 200, h - 120, 170, 90);
            UI.Panel(kp, UI.Dark);
            UI.Text(new Rect(kp.x, kp.y + 6, kp.width, 26), "KILLS", 18, UI.Muted, TextAnchor.MiddleCenter, true, 0);
            UI.Text(new Rect(kp.x, kp.y + 30, kp.width, 56), ((int)kills).ToString(), 44, c, TextAnchor.MiddleCenter, true, 0);
        }
        if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3, 0, 6, h), new Color(0.02f, 0.02f, 0.03f, 1f));
    }
}

/// <summary>
/// Standard first-person controller: yaw on the body, pitch on the camera, strafing movement with
/// acceleration, jumping with a little coyote time, automatic fire. Input comes from Controls.Fps
/// (mouse/keyboard, gamepad, bot, or the online joiner).
/// </summary>
public class FpsPlayer : MonoBehaviour
{
    const float WalkSpeed = 6.5f, GroundAccel = 70f, AirAccel = 18f, Gravity = 22f, JumpSpeed = 7.5f, FireInterval = 0.11f, MaxPitch = 85f;

    public int Index { get; private set; }
    public float Health { get; private set; } = 100f;
    public int Kills { get; set; }
    public bool Alive => Health > 0f;
    public float HurtFlash { get; private set; }
    public float MuzzleFlash { get; private set; }
    public float HitMark { get; private set; }
    /// <summary>Degrees, positive = looking up.</summary>
    public float Pitch { get; private set; }
    public Vector3 EyePosition => cam.transform.position;

    ZombieSurvival scenario;
    Camera cam;
    CharacterController cc;
    Transform body, gun, muzzle;
    Light flash;
    Vector3 gunRest, planar;
    float cooldown, vy, coyote, bobPhase, recoil, kick, deathT, hurtSoundTimer, landTimer;
    bool wasGrounded = true;

    public void Init(ZombieSurvival s, int index, Camera camera, Transform bodyRig, Transform gunT, Transform muzzleT, Light flashLight)
    {
        scenario = s; Index = index; cam = camera; body = bodyRig; gun = gunT; muzzle = muzzleT; flash = flashLight;
        cc = GetComponent<CharacterController>();
        gunRest = gun.localPosition;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        HurtFlash = Mathf.Max(0, HurtFlash - dt * 2f);
        MuzzleFlash -= dt;
        HitMark -= dt;
        hurtSoundTimer -= dt;
        recoil = Mathf.Lerp(recoil, 0f, 1f - Mathf.Exp(-14f * dt));
        kick = Mathf.Lerp(kick, 0f, 1f - Mathf.Exp(-10f * dt));
        muzzle.localScale = Vector3.one * (MuzzleFlash > 0f ? Random.Range(0.2f, 0.32f) : 0f);
        flash.intensity = MuzzleFlash > 0f ? 4f : 0f;

        if (!Alive)
        {
            // Fall over; the camera drops to the ground and rolls.
            deathT = Mathf.Min(1f, deathT + dt * 2.5f);
            float e = 1f - (1f - deathT) * (1f - deathT);
            body.localRotation = Quaternion.Euler(-90f * e, 0, 0);
            cam.transform.localPosition = Vector3.Lerp(new Vector3(0, 0.72f, 0), new Vector3(0, -0.7f, 0), e);
            cam.transform.localRotation = Quaternion.Euler(Mathf.Lerp(-Pitch, -10f, e), 0, 25f * e);
            gun.localScale = Vector3.zero;
            return;
        }

        var input = scenario.IsPlaying ? Controls.Fps(Index) : default(FpsInput);

        // Look.
        transform.Rotate(0f, input.Look.x, 0f);
        Pitch = Mathf.Clamp(Pitch + input.Look.y, -MaxPitch, MaxPitch);

        // Move: accelerate toward the wished velocity, slower control in the air.
        bool grounded = cc.isGrounded;
        var wish = transform.right * input.Move.x + transform.forward * input.Move.y;
        planar = Vector3.MoveTowards(planar, Vector3.ClampMagnitude(wish, 1f) * WalkSpeed, (grounded ? GroundAccel : AirAccel) * dt);
        coyote = grounded ? 0.12f : coyote - dt;
        if (input.Jump && coyote > 0f)
        {
            vy = JumpSpeed;
            coyote = 0f;
            Sfx.Play(Sound.Jump, 0.35f, 0.7f);
        }
        else if (grounded && vy < 0f) vy = -2f; // stick to the ground
        else vy -= Gravity * dt;
        cc.Move((planar + Vector3.up * vy) * dt);
        if (cc.isGrounded && !wasGrounded && landTimer <= 0f) { Sfx.Play(Sound.Land, 0.4f); landTimer = 0.3f; }
        wasGrounded = cc.isGrounded;
        landTimer -= dt;
        if ((cc.collisionFlags & CollisionFlags.Above) != 0 && vy > 0f) vy = 0f;

        // Fire.
        cooldown -= dt;
        if (input.Fire && cooldown <= 0f) { cooldown = FireInterval; Shoot(); }

        // Camera: pitch + recoil kick + head bob. Gun: sway + recoil.
        float speed01 = grounded ? Mathf.Clamp01(planar.magnitude / WalkSpeed) : 0f;
        bobPhase += dt * 11f * speed01;
        float bob = Mathf.Sin(bobPhase) * 0.045f * speed01;
        cam.transform.localPosition = new Vector3(0, 0.72f + bob, 0);
        cam.transform.localRotation = Quaternion.Euler(-(Pitch + kick), 0, 0);
        gun.localPosition = gunRest + new Vector3(Mathf.Cos(bobPhase * 0.5f) * 0.015f * speed01 - input.Look.x * 0.0015f, bob * 0.4f - input.Look.y * 0.0015f, -recoil * 0.09f);
        gun.localRotation = Quaternion.Euler(-recoil * 6f, 0, 0);
    }

    void Shoot()
    {
        MuzzleFlash = 0.05f;
        recoil = 1f;
        kick = Mathf.Min(kick + 0.8f, 3f); // visual kick that settles back
        Sfx.Play(Sound.Shoot, 0.55f);

        var origin = cam.transform.position;
        var forward = cam.transform.forward;
        // A little spread while moving or airborne.
        float spread = (planar.magnitude / WalkSpeed) * 1.2f + (cc.isGrounded ? 0f : 2f);
        forward = Quaternion.Euler(Random.Range(-spread, spread), Random.Range(-spread, spread), 0) * forward;
        var dir = scenario.AimAssist(this, origin, forward);
        var end = origin + dir * 60f;
        // No friendly fire: take the first hit that isn't a player.
        var hits = Physics.RaycastAll(origin, dir, 60f);
        int first = -1;
        for (int i = 0; i < hits.Length; i++)
            if (hits[i].collider.GetComponentInParent<FpsPlayer>() == null && (first < 0 || hits[i].distance < hits[first].distance)) first = i;
        if (first >= 0)
        {
            var hit = hits[first];
            end = hit.point;
            var z = hit.collider.GetComponent<Zombie>();
            if (z != null && !z.Dead) { z.Hit(this, dir); HitMark = 0.15f; }
            else Fx.Burst(scenario.transform, hit.point, new Color(1f, 0.85f, 0.5f), 4, 3f, 0.06f, 0.25f, 8f, glow: true);
        }
        Fx.Tracer(scenario.transform, muzzle.position, end, new Color(1f, 0.9f, 0.6f, 0.9f), 0.035f, 0.06f);
    }

    public void Damage(float amount)
    {
        if (!Alive) return;
        Health = Mathf.Max(0f, Health - amount);
        HurtFlash = Mathf.Min(1f, HurtFlash + amount / 15f);
        Fx.Shake(cam, Mathf.Clamp(amount / 30f, 0.03f, 0.3f));
        if (hurtSoundTimer <= 0f) { hurtSoundTimer = 0.35f; Sfx.Play(Sound.Hurt, 0.7f); }
        if (!Alive)
        {
            Sfx.Play(Sound.PlayerDie);
            Fx.Burst(scenario.transform, transform.position, Make.PlayerColors[Index], 16, 5f, 0.14f, 0.8f, 12f);
        }
    }
}

public class Zombie : MonoBehaviour
{
    public bool Dead { get; private set; }
    /// <summary>Fully risen and alive: can bite and be shot.</summary>
    public bool Active => !Dead && rise >= 1f;
    public bool Attacking { get; set; }

    ZombieSurvival owner;
    CharacterController cc;
    float speed;
    int health;
    Transform rig, legL, legR, armL, armR;
    readonly List<Renderer> parts = new List<Renderer>();
    readonly List<Color> partColors = new List<Color>();
    float phase, rise, flash, deathT;
    Vector3 knock;

    static readonly Color[] Skins = { new Color(0.48f, 0.6f, 0.42f), new Color(0.55f, 0.58f, 0.5f), new Color(0.42f, 0.52f, 0.45f) };
    static readonly Color[] Shirts = { new Color(0.35f, 0.3f, 0.45f), new Color(0.5f, 0.25f, 0.22f), new Color(0.3f, 0.4f, 0.32f), new Color(0.55f, 0.52f, 0.45f) };

    public void Init(ZombieSurvival o, float spd, bool brute)
    {
        owner = o; speed = spd;
        health = brute ? 8 : 3;
        cc = GetComponent<CharacterController>();
        cc.enabled = false; // until it has climbed out of the ground
        Build(brute);
        transform.rotation = Quaternion.LookRotation(-new Vector3(transform.position.x, 0, transform.position.z)); // face the middle
    }

    void Build(bool brute)
    {
        var skin = Make.Vary(Skins[Random.Range(0, Skins.Length)], 0.08f);
        var shirt = brute ? new Color(0.25f, 0.22f, 0.2f) : Make.Vary(Shirts[Random.Range(0, Shirts.Length)], 0.1f);
        var pants = Make.Vary(new Color(0.22f, 0.24f, 0.3f), 0.15f);

        rig = Pivot(transform, new Vector3(0, -1, 0)); // feet
        rig.localScale = Vector3.one * (brute ? 1.3f : 1f);
        legL = Pivot(rig, new Vector3(-0.15f, 0.95f, 0));
        legR = Pivot(rig, new Vector3(0.15f, 0.95f, 0));
        Part(PrimitiveType.Cube, legL, new Vector3(0, -0.47f, 0), new Vector3(0.22f, 0.9f, 0.24f), pants);
        Part(PrimitiveType.Cube, legR, new Vector3(0, -0.47f, 0), new Vector3(0.22f, 0.9f, 0.24f), pants);

        var torso = Pivot(rig, new Vector3(0, 0.95f, 0));
        torso.localRotation = Quaternion.Euler(18, 0, 0); // hunched
        Part(PrimitiveType.Cube, torso, new Vector3(0, 0.38f, 0), new Vector3(0.62f, 0.78f, 0.36f), shirt);
        Part(PrimitiveType.Sphere, torso, new Vector3(0, 0.95f, 0.05f), new Vector3(0.46f, 0.5f, 0.46f), skin);
        for (int s = -1; s <= 1; s += 2)
            Make.Glow(PrimitiveType.Sphere, torso, new Vector3(s * 0.1f, 1f, 0.24f), Vector3.one * 0.08f, new Color(1f, 0.15f, 0.1f), "Eye");
        armL = Pivot(torso, new Vector3(-0.4f, 0.68f, 0));
        armR = Pivot(torso, new Vector3(0.4f, 0.68f, 0));
        Part(PrimitiveType.Cube, armL, new Vector3(0, 0, 0.32f), new Vector3(0.17f, 0.17f, 0.68f), skin);
        Part(PrimitiveType.Cube, armR, new Vector3(0, 0, 0.32f), new Vector3(0.17f, 0.17f, 0.68f), skin);
    }

    static Transform Pivot(Transform parent, Vector3 pos)
    {
        var t = new GameObject("Pivot").transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    void Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color c)
    {
        var go = Make.Look(Make.Prim(type, parent, pos, scale, c, "Part", collider: false), 0.15f);
        parts.Add(go.GetComponent<Renderer>());
        partColors.Add(c);
    }

    void SetColor(bool white)
    {
        for (int i = 0; i < parts.Count; i++) parts[i].material.color = white ? Color.white : partColors[i];
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (flash > 0f) { flash -= dt; if (flash <= 0f) SetColor(false); }

        if (Dead)
        {
            deathT += dt;
            float f = Mathf.Clamp01(deathT / 0.4f);
            rig.localRotation = Quaternion.Euler(-90f * f * f, 0, 0);
            if (deathT > 1.5f) rig.localPosition += Vector3.down * dt * 0.6f; // sink away
            if (deathT > 3.5f) Destroy(gameObject);
            return;
        }

        if (rise < 1f)
        {
            // Claw out of the ground.
            rise = Mathf.Min(1f, rise + dt * 1.3f);
            rig.localPosition = new Vector3(0, -1f - 2f * (1f - rise), 0);
            rig.localRotation = Quaternion.Euler(-25f * (1f - rise), 0, Mathf.Sin(rise * 30f) * 8f * (1f - rise));
            armL.localRotation = Quaternion.Euler(-60f * (1f - rise), 0, 0);
            armR.localRotation = Quaternion.Euler(-60f * (1f - rise), 0, 0);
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
                if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 240f * dt);
                cc.SimpleMove(transform.forward * speed + knock);
                pace = 1f;
            }
            knock = Vector3.Lerp(knock, Vector3.zero, 1f - Mathf.Exp(-8f * dt));
        }

        // Shambling walk.
        phase += dt * (1f + speed * 2.4f * pace);
        float swing = Mathf.Sin(phase) * 30f * pace;
        legL.localRotation = Quaternion.Euler(swing, 0, 0);
        legR.localRotation = Quaternion.Euler(-swing, 0, 0);
        float reach = Attacking ? Mathf.Sin(Time.time * 14f) * 28f : Mathf.Sin(phase * 0.5f) * 8f;
        armL.localRotation = Quaternion.Euler(-12f + reach, 0, 0);
        armR.localRotation = Quaternion.Euler(-12f - reach, 0, 0);
        rig.localPosition = new Vector3(0, -1f + Mathf.Abs(Mathf.Sin(phase)) * 0.06f * pace, 0);
        rig.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(phase) * 6f);
    }

    public void Hit(FpsPlayer shooter, Vector3 dir)
    {
        if (!Active) return;
        flash = 0.07f;
        SetColor(true);
        var flatDir = new Vector3(dir.x, 0, dir.z).normalized;
        knock = flatDir * 3f;
        var at = transform.position + Vector3.up * 0.3f;
        Fx.Burst(owner.transform, at, new Color(0.45f, 0.04f, 0.04f), 6, 4f, 0.09f, 0.45f, 14f, bias: flatDir * 0.6f);
        Sfx.Play(Sound.Hit, 0.6f);
        if (--health > 0) return;

        Dead = true;
        cc.enabled = false;
        shooter.Kills++;
        transform.rotation = Quaternion.LookRotation(-flatDir); // fall away from the shooter
        Fx.Burst(owner.transform, at, new Color(0.4f, 0.04f, 0.04f), 14, 6f, 0.12f, 0.7f, 14f, bias: flatDir);
        Sfx.Play(Sound.ZombieDie, 0.7f);
    }
}
