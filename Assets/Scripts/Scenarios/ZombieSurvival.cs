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
    public override string Instructions => "First person, split screen. Survive the endless horde — it only gets worse. Aim for the head, shoot the glowing barrels, grab medkits. No friendly fire. Last one standing wins.";
    public override string ControlsHint => "P1: Mouse look, W A S D move, Space jump, Click shoot, R reload      P2: Gamepad — or Arrows move, I J K L look, R-Shift jump, Enter shoot, U reload";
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
    float RunnerChance => Elapsed < 35f ? 0f : Mathf.Min(0.35f, 0.12f + Elapsed / 600f);

    const float ArenaHalf = 25f;
    static readonly Color Fog = new Color(0.12f, 0.13f, 0.19f);
    static readonly Color LampWarm = new Color(1f, 0.78f, 0.48f);
    static readonly Color Concrete = new Color(0.4f, 0.39f, 0.37f);

    readonly FpsPlayer[] players = new FpsPlayer[2];
    readonly List<Zombie> zombies = new List<Zombie>();
    readonly List<Vector3> occupied = new List<Vector3>(); // x, z = position; y = radius
    readonly List<Medkit> medkits = new List<Medkit>();
    float spawnTimer = 1f;

    public override void BuildWorld()
    {
        Make.Atmosphere(new Color(0.32f, 0.34f, 0.48f), new Color(0.2f, 0.19f, 0.23f), new Color(0.08f, 0.08f, 0.08f), Fog, 0.035f);
        Make.Sun(transform, new Color(0.66f, 0.72f, 1f), 0.45f, new Vector3(38, -60, 0)); // moonlight
        BuildSky();
        BuildGround();
        BuildWalls();
        BuildProps();
        BuildPlayers();
    }

    // ---------------------------------------------------------------- world

    GameObject Flat(Vector3 pos, Vector3 scale, Color c, string name) =>
        Make.NoShadow(Make.Prim(PrimitiveType.Cube, transform, pos, scale, c, name, collider: false));

    /// <summary>Moon, stars and a dead city skyline beyond the walls, plus ash on the wind.</summary>
    void BuildSky()
    {
        Make.Stars(transform, 70, 160f);
        Make.Moon(transform, new Vector3(75f, 62f, -45f), 13f, new Color(0.86f, 0.9f, 1f));

        for (int i = 0; i < 26; i++)
        {
            float a = (i + Random.Range(-0.3f, 0.3f)) * Mathf.PI * 2f / 26f, d = Random.Range(62f, 85f);
            float w = Random.Range(9f, 17f), h = Random.Range(12f, 34f);
            var tower = new GameObject("Building").transform;
            tower.SetParent(transform, false);
            tower.localPosition = new Vector3(Mathf.Cos(a) * d, h / 2f, Mathf.Sin(a) * d);
            tower.localRotation = Quaternion.LookRotation(-new Vector3(tower.localPosition.x, 0, tower.localPosition.z)); // face the arena
            Make.Glow(PrimitiveType.Cube, tower, Vector3.zero, new Vector3(w, h, 4f), Make.Shade(Fog, Random.Range(0.5f, 0.72f)), "Block");
            for (int j = Random.Range(0, 4); j > 0; j--) // a few lights still on
                Make.Glow(PrimitiveType.Cube, tower, new Vector3(Random.Range(-w, w) * 0.38f, Random.Range(-0.1f, 0.42f) * h, 2.3f), new Vector3(0.7f, 0.9f, 0.1f), Make.Shade(LampWarm, Random.Range(0.35f, 0.7f)), "Window");
        }

        var ash = new GameObject("Ash").AddComponent<MoteEmitter>();
        ash.transform.SetParent(transform, false);
        ash.transform.localPosition = new Vector3(0, 3f, 0);
        ash.Area = new Vector3(40f, 5f, 40f);
        ash.Size = Vector3.one * 0.035f;
        ash.Color = new Color(1f, 0.72f, 0.45f);
        ash.Wind = new Vector3(0.5f, 0.12f, 0.25f);
        ash.PerSecond = 14f; ash.Life = 7f;
    }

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
            StreetLamp(lampSpots[i], lampArms[i], i == 1);
        }

        for (int i = 0; i < 3; i++) Car(FreeSpot(2.4f));
        for (int i = 0; i < 9; i++) Crate(FreeSpot(1.1f));
        for (int i = 0; i < 9; i++) Barrel(FreeSpot(0.6f), i < 4);
        for (int i = 0; i < 4; i++) Barrier(FreeSpot(1.6f));
        for (int i = 0; i < 6; i++) DeadTree(FreeSpot(0.6f));
    }

    void StreetLamp(Vector3 p, Vector3 armDir, bool failing)
    {
        var metal = new Color(0.2f, 0.2f, 0.23f);
        Make.Look(Make.Prim(PrimitiveType.Cylinder, transform, p + Vector3.up * 2.6f, new Vector3(0.18f, 2.6f, 0.18f), metal, "Pole"), 0.5f, 0.6f);
        var arm = Make.Prim(PrimitiveType.Cube, transform, p + Vector3.up * 5.15f + armDir * 0.6f, new Vector3(0.1f, 0.1f, 1.2f), metal, "Arm", collider: false);
        arm.transform.localRotation = Quaternion.LookRotation(armDir);
        var bulb = p + Vector3.up * 5f + armDir * 1.15f;
        Make.Prim(PrimitiveType.Cube, transform, bulb + Vector3.up * 0.12f, new Vector3(0.5f, 0.12f, 0.5f), metal, "Shade", collider: false);
        var globe = Make.Glow(PrimitiveType.Sphere, transform, bulb, Vector3.one * 0.32f, LampWarm, "Bulb");
        var halo = Make.Glow(PrimitiveType.Sphere, transform, bulb, Vector3.one * 1.3f, UI.Alpha(LampWarm, 0.14f), "Halo");
        var pool = Make.Glow(PrimitiveType.Cylinder, transform, new Vector3(bulb.x, 0.02f, bulb.z), new Vector3(7f, 0.004f, 7f), UI.Alpha(LampWarm, 0.06f), "LightPool");
        var lamp = Make.Lamp(transform, bulb + Vector3.down * 0.2f, LampWarm, 15f, 1.8f);
        if (!failing) return;
        var flicker = lamp.gameObject.AddComponent<Flicker>();
        flicker.Lamp = lamp;
        flicker.Glows = new[] { globe, halo, pool };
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

    /// <summary>Toxic barrels glow, and blow up when shot.</summary>
    void Barrel(Vector3 p, bool toxic)
    {
        var root = new GameObject("Barrel").transform;
        root.SetParent(transform, false);
        root.localPosition = p;
        var c = toxic ? new Color(0.85f, 0.65f, 0.1f) : Make.Vary(new Color(0.5f, 0.2f, 0.12f), 0.15f);
        var drum = Make.Look(Make.Prim(PrimitiveType.Cylinder, root, new Vector3(0, 0.6f, 0), new Vector3(0.9f, 0.6f, 0.9f), c, "Drum"), 0.4f, 0.3f);
        foreach (float y in new[] { 0.3f, 0.9f })
            Make.Prim(PrimitiveType.Cylinder, root, new Vector3(0, y, 0), new Vector3(0.94f, 0.03f, 0.94f), Make.Shade(c, 0.6f), "Ring", collider: false);
        if (!toxic) return;
        var ooze = new Color(0.4f, 1f, 0.3f);
        Make.Glow(PrimitiveType.Cylinder, root, new Vector3(0, 1.21f, 0), new Vector3(0.78f, 0.01f, 0.78f), ooze, "Ooze");
        Make.Glow(PrimitiveType.Cylinder, root, new Vector3(0, 0.6f, 0), new Vector3(0.92f, 0.09f, 0.92f), ooze, "Band");
        Make.Glow(PrimitiveType.Cylinder, root, new Vector3(0, 0.02f, 0.2f), new Vector3(2.2f, 0.004f, 1.6f), UI.Alpha(ooze, 0.35f), "Puddle");
        Make.Lamp(root, new Vector3(0, 1.6f, 0), ooze, 6f, 1.4f);
        drum.AddComponent<ToxicBarrel>().Owner = this;
    }

    /// <summary>Hurts every zombie nearby (credited to the shooter), sets off other barrels, spares players.</summary>
    public void Explode(Vector3 at, FpsPlayer shooter)
    {
        const float radius = 6f;
        var ooze = new Color(0.55f, 1f, 0.35f);
        Fx.Fireball(transform, at, new Color(1f, 0.95f, 0.6f, 0.95f), 0.6f, 2.6f, 0.28f);
        Fx.Fireball(transform, at, UI.Alpha(ooze, 0.5f), 1f, 4.4f, 0.45f);
        Fx.Shockwave(transform, new Vector3(at.x, 0.06f, at.z), UI.Alpha(ooze, 0.6f), 0.5f, radius, 0.45f);
        Fx.Burst(transform, at, ooze, 26, 14f, 0.2f, 0.9f, 14f, glow: true);
        Fx.Burst(transform, at, new Color(1f, 0.7f, 0.3f), 18, 10f, 0.24f, 0.6f, 6f, glow: true);
        Fx.Burst(transform, at, new Color(0.2f, 0.18f, 0.16f), 14, 9f, 0.3f, 1.2f, 16f);
        Fx.Stain(transform, new Vector3(at.x, 0.02f, at.z), new Color(0.05f, 0.06f, 0.05f), 2.4f, 12f);
        Fx.Flash(transform, at + Vector3.up, ooze, 20f, 7f, 0.5f);
        Sfx.Play(Sound.Explode);
        foreach (var p in players) p.Shake(Mathf.Clamp01(1.1f - Vector3.Distance(p.transform.position, at) / 22f));

        foreach (var z in zombies.ToArray())
        {
            if (z == null || !z.Active) continue;
            var d = z.transform.position - at; d.y = 0;
            if (d.magnitude < radius) z.Hit(shooter, d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward, 12, false);
        }
        foreach (var other in GetComponentsInChildren<ToxicBarrel>())
            if ((other.transform.position - at).magnitude < radius) other.Ignite(shooter);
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
            cam.GetComponent<PostFx>().Set(0.9f, 0.84f, 0.45f, 1.08f, 0.3f);
            Make.Spot(cam.transform, new Vector3(0.2f, -0.1f, 0.5f), new Color(0.9f, 0.95f, 1f), 60f, 66f, 1.25f); // flashlight; the long range keeps near things from washing out
            cam.nearClipPlane = 0.32f; // hides our own head and visor

            // Gun held in view.
            var gun = new GameObject("Gun").transform;
            gun.SetParent(cam.transform, false);
            gun.localPosition = new Vector3(0.25f, -0.23f, 0.72f);
            var metal = new Color(0.2f, 0.2f, 0.24f);
            Make.NoShadow(Make.Look(Make.Prim(PrimitiveType.Cube, gun, Vector3.zero, new Vector3(0.09f, 0.12f, 0.46f), metal, "Receiver", collider: false), 0.6f, 0.6f));
            Make.NoShadow(Make.Look(Make.Prim(PrimitiveType.Cube, gun, new Vector3(0, 0.03f, 0.35f), new Vector3(0.06f, 0.06f, 0.3f), metal, "Barrel", collider: false), 0.7f, 0.8f));
            Make.NoShadow(Make.Prim(PrimitiveType.Cube, gun, new Vector3(0, -0.13f, -0.08f), new Vector3(0.1f, 0.18f, 0.1f), metal, "Grip", collider: false));
            Make.Glow(PrimitiveType.Cube, gun, new Vector3(-0.047f, 0.02f, 0), new Vector3(0.006f, 0.02f, 0.36f), c, "Stripe");
            Make.NoShadow(Make.Look(Make.Prim(PrimitiveType.Cube, gun, new Vector3(0, 0.075f, 0.1f), new Vector3(0.03f, 0.035f, 0.05f), metal, "Sight", collider: false), 0.6f, 0.6f));
            Make.Glow(PrimitiveType.Cube, gun, new Vector3(0, 0.082f, 0.072f), new Vector3(0.012f, 0.012f, 0.01f), new Color(0.4f, 1f, 0.5f), "SightDot");
            var mag = Make.NoShadow(Make.Look(Make.Prim(PrimitiveType.Cube, gun, new Vector3(0, -0.15f, 0.1f), new Vector3(0.07f, 0.2f, 0.12f), new Color(0.2f, 0.2f, 0.23f), "Magazine", collider: false), 0.5f, 0.5f)).transform;
            Make.NoShadow(Make.Prim(PrimitiveType.Sphere, gun, new Vector3(0.01f, -0.12f, -0.1f), new Vector3(0.15f, 0.14f, 0.16f), new Color(0.2f, 0.19f, 0.18f), "HandR", collider: false));
            Make.NoShadow(Make.Prim(PrimitiveType.Sphere, gun, new Vector3(-0.02f, -0.06f, 0.26f), new Vector3(0.15f, 0.12f, 0.17f), new Color(0.2f, 0.19f, 0.18f), "HandL", collider: false));
            var sleeve = Make.NoShadow(Make.Prim(PrimitiveType.Cube, gun, new Vector3(-0.13f, -0.17f, 0.12f), new Vector3(0.1f, 0.1f, 0.3f), Make.Shade(c, 0.6f), "Sleeve", collider: false));
            sleeve.transform.localRotation = Quaternion.LookRotation(new Vector3(0.12f, 0.11f, 0.24f));
            var muzzle = Make.Glow(PrimitiveType.Sphere, gun, new Vector3(0, 0.03f, 0.55f), Vector3.zero, new Color(1f, 0.85f, 0.45f), "MuzzleFlash").transform;
            var flash = Make.Lamp(gun, new Vector3(0, 0.03f, 0.6f), new Color(1f, 0.8f, 0.45f), 8f, 0f);

            foreach (var r in gun.GetComponentsInChildren<Renderer>()) r.gameObject.layer = Make.HeldLayer; // not washed out by our own flashlight

            players[p] = go.AddComponent<FpsPlayer>();
            players[p].Init(this, p, cam, body, gun, muzzle, mag, flash);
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
                if (d.sqrMagnitude < 1.3f * 1.3f) { p.Damage(30f * BiteScale * Time.deltaTime, z.transform.position); biting = true; }
            }
            z.Attacking = biting;
        }

        for (int i = medkits.Count - 1; i >= 0; i--)
        {
            var kit = medkits[i];
            if (kit == null) { medkits.RemoveAt(i); continue; }
            foreach (var p in players)
            {
                var d = p.transform.position - kit.transform.position; d.y = 0;
                if (!p.Alive || p.Health >= 100f || d.sqrMagnitude > 1.4f * 1.4f) continue;
                p.Heal(Medkit.Amount);
                Destroy(kit.gameObject);
                medkits.RemoveAt(i);
                break;
            }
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
            go.AddComponent<CharacterController>();
            var kind = Random.value < BruteChance ? Zombie.Kind.Brute : Random.value < RunnerChance ? Zombie.Kind.Runner : Zombie.Kind.Walker;
            var z = go.AddComponent<Zombie>();
            z.Init(this, kind, (kind == Zombie.Kind.Brute ? 1.9f : kind == Zombie.Kind.Runner ? 4.6f : Random.Range(2.2f, 3.6f)) * SpeedScale);
            zombies.Add(z);
            Fx.Burst(transform, new Vector3(pos.x, 0.1f, pos.z), new Color(0.3f, 0.22f, 0.14f), 10, 5f, 0.18f, 0.7f, 14f);
            Sfx.Play(Sound.Spawn, 0.3f);
            return;
        }
    }

    /// <summary>Called when a zombie dies: sometimes it leaves a medkit.</summary>
    public void DropLoot(Vector3 at, bool brute)
    {
        if (medkits.Count >= 4 || Random.value > (brute ? 0.3f : 0.05f)) return;
        var go = new GameObject("Medkit");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(at.x, 0.55f, at.z);
        medkits.Add(go.AddComponent<Medkit>());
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
        var kit = me.Health < 70f ? NearestMedkit(me.transform.position) : null;
        if (closest < 5f) input.Move.y = -1f;
        else if (flat.magnitude > 18f) input.Move.y = 1f;
        botStrafeTimer -= Time.deltaTime;
        if (botStrafeTimer <= 0f)
        {
            botStrafeTimer = Random.Range(0.6f, 1.6f);
            botStrafe = Random.value < Bot.BySkill(0.2f, 0.7f) ? (Random.value < 0.5f ? -1f : 1f) : 0f;
        }
        input.Move.x = botStrafe;

        // Fetch a medkit when hurt, and don't back into walls: both are world directions.
        var here = me.transform.position;
        var steer = Vector3.zero;
        if (kit != null) steer = (kit.transform.position - here).normalized * Bot.BySkill(0.8f, 1.8f);
        if (Mathf.Abs(here.x) > 20f) steer.x -= Mathf.Sign(here.x) * 1.5f;
        if (Mathf.Abs(here.z) > 20f) steer.z -= Mathf.Sign(here.z) * 1.5f;
        steer = me.transform.InverseTransformDirection(steer);
        input.Move += new Vector2(steer.x, steer.z);
        input.Move = Vector2.ClampMagnitude(input.Move, 1f);
        input.Jump = closest < 2.5f && Random.value < Bot.BySkill(0f, 0.05f);
        return input;
    }

    Medkit NearestMedkit(Vector3 from)
    {
        Medkit best = null; float bestD = 15f;
        foreach (var k in medkits)
        {
            if (k == null) continue;
            float d = Vector3.Distance(k.transform.position, from);
            if (d < bestD) { bestD = d; best = k; }
        }
        return best;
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
    // Per player: health, kills, hurt flash, muzzle flash, hit marker, ammo, reload 0..1 (-1 = no),
    // hit marker kind (0 body, 1 head, 2 kill), direction of the last bite (degrees, 0 = ahead), its strength, heal flash.
    const int HudStride = 11;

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
            d[i * HudStride + 5] = p.Ammo;
            d[i * HudStride + 6] = p.ReloadProgress;
            d[i * HudStride + 7] = p.HitKind;
            d[i * HudStride + 8] = p.BiteAngle;
            d[i * HudStride + 9] = p.BiteMark;
            d[i * HudStride + 10] = p.HealFlash;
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
            float ammo = d[i * HudStride + 5], reload = d[i * HudStride + 6], hitKind = d[i * HudStride + 7];
            float biteAngle = d[i * HudStride + 8], bite = d[i * HudStride + 9], heal = d[i * HudStride + 10];
            var half = new Rect(view.Value.x * UI.W, 0, view.Value.width * UI.W, h);
            float hw = half.width;
            var c = Make.PlayerColors[i];
            var danger = new Color(1f, 0.32f, 0.27f);

            // Outer top corner, clear of the scoreboard in split screen.
            UI.Text(new Rect(i == 1 && view.Value.x > 0f ? half.xMax - 430 : half.x + 30, 22, 400, 44), Make.PlayerName(i).ToUpper(), 28, c, i == 1 && view.Value.x > 0f ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, true, 2);
            if (health <= 0f)
            {
                UI.Fill(half, new Color(0.15f, 0f, 0f, 0.65f));
                UI.Text(new Rect(half.x, h / 2 - 70, hw, 100), "ELIMINATED", 70, danger, TextAnchor.MiddleCenter, true, 3);
                UI.Text(new Rect(half.x, h / 2 + 20, hw, 50), $"{(int)kills} kills", 30, UI.Muted, TextAnchor.MiddleCenter, false, 2);
                continue;
            }
            if (hurt > 0f) UI.Vignette(half, new Color(0.85f, 0f, 0f, Mathf.Clamp01(hurt) * 0.9f));
            if (health < 30f) UI.Vignette(half, new Color(0.6f, 0f, 0f, 0.3f + 0.25f * UI.Pulse(6)));

            if (heal > 0f) UI.Vignette(half, new Color(0.3f, 1f, 0.45f, Mathf.Clamp01(heal) * 0.6f));

            // Crosshair: four ticks that kick out when firing, plus a hit marker (gold = head, red = kill).
            var ctr = new Vector2(half.center.x, h / 2);
            float gap = 9f + (muzzle > 0f ? 9f : 0f), len = 14f;
            var xc = new Color(1, 1, 1, 0.9f);
            UI.Fill(new Rect(ctr.x - gap - len, ctr.y - 1.5f, len, 3), xc);
            UI.Fill(new Rect(ctr.x + gap, ctr.y - 1.5f, len, 3), xc);
            UI.Fill(new Rect(ctr.x - 1.5f, ctr.y - gap - len, 3, len), xc);
            UI.Fill(new Rect(ctr.x - 1.5f, ctr.y + gap, 3, len), xc);
            UI.Circle(ctr, 2.5f, xc);
            if (hit > 0f)
            {
                var mc = UI.Alpha(hitKind >= 2f ? danger : hitKind >= 1f ? UI.Accent : Color.white, Mathf.Clamp01(hit / 0.12f));
                float dot = hitKind >= 1f ? 3.4f : 2.4f;
                for (int k = 0; k < 4; k++)
                    for (int step = 0; step < 5; step++)
                    {
                        float reach = 12f + step * 3.5f;
                        UI.Circle(ctr + new Vector2(k % 2 == 0 ? reach : -reach, k < 2 ? reach : -reach), dot, mc);
                    }
            }

            // Red arc on the side the last bite came from.
            if (bite > 0f)
                for (int k = -9; k <= 9; k++)
                {
                    float a = (biteAngle + k * 2.6f) * Mathf.Deg2Rad;
                    UI.Circle(ctr + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 150f, 7f - Mathf.Abs(k) * 0.55f, UI.Alpha(danger, Mathf.Clamp01(bite) * 0.75f));
                }

            if (reload >= 0f)
            {
                UI.Bar(new Rect(ctr.x - 70, ctr.y + 46, 140, 14), reload, Color.white);
                UI.Text(new Rect(ctr.x - 100, ctr.y + 62, 200, 30), "RELOADING", 18, UI.Muted, TextAnchor.MiddleCenter, true, 1);
            }

            var hp = new Rect(half.x + 30, h - 120, 400, 90);
            UI.Panel(hp, UI.Dark);
            UI.Text(new Rect(hp.x + 22, hp.y + 8, 200, 30), "HEALTH", 18, UI.Muted, TextAnchor.MiddleLeft, true, 0);
            UI.Text(new Rect(hp.xMax - 130, hp.y + 4, 110, 40), Mathf.CeilToInt(health).ToString(), 30, health < 30f ? danger : Color.white, TextAnchor.MiddleRight, true, 0);
            UI.Bar(new Rect(hp.x + 20, hp.y + 46, hp.width - 40, 28), health / 100f, health < 30f ? danger : c);

            var ap = new Rect(half.xMax - 390, h - 120, 180, 90);
            bool lowAmmo = ammo <= 8f && reload < 0f;
            UI.Panel(ap, UI.Dark);
            UI.Text(new Rect(ap.x, ap.y + 6, ap.width, 26), "AMMO", 18, UI.Muted, TextAnchor.MiddleCenter, true, 0);
            UI.Text(new Rect(ap.x, ap.y + 30, ap.width, 56), $"{(int)ammo}<size=24> / {FpsPlayer.Magazine}</size>", 44, lowAmmo ? Color.Lerp(danger, Color.white, UI.Pulse(10) * 0.5f) : Color.white, TextAnchor.MiddleCenter, true, 0);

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
    const float WalkSpeed = 6.5f, GroundAccel = 70f, AirAccel = 18f, Gravity = 22f, JumpSpeed = 7.5f, FireInterval = 0.11f, MaxPitch = 85f, ReloadTime = 1.25f;
    public const int Magazine = 30;

    public int Index { get; private set; }
    public float Health { get; private set; } = 100f;
    public int Kills { get; set; }
    public bool Alive => Health > 0f;
    public float HurtFlash { get; private set; }
    public float MuzzleFlash { get; private set; }
    public float HitMark { get; private set; }
    /// <summary>What the hit marker shows: 0 body, 1 head, 2 kill.</summary>
    public int HitKind { get; private set; }
    public int Ammo { get; private set; } = Magazine;
    /// <summary>0..1 while reloading, otherwise -1.</summary>
    public float ReloadProgress => reloadLeft > 0f ? 1f - reloadLeft / ReloadTime : -1f;
    /// <summary>Where the last bite came from: degrees clockwise from straight ahead.</summary>
    public float BiteAngle { get; private set; }
    public float BiteMark { get; private set; }
    public float HealFlash { get; private set; }
    /// <summary>Degrees, positive = looking up.</summary>
    public float Pitch { get; private set; }
    public Vector3 EyePosition => cam.transform.position;

    ZombieSurvival scenario;
    Camera cam;
    CharacterController cc;
    Transform body, gun, muzzle, magazine;
    Light flash;
    Vector3 gunRest, magRest, planar;
    float cooldown, vy, coyote, bobPhase, recoil, kick, deathT, hurtSoundTimer, landTimer, reloadLeft, landDip;
    bool wasGrounded = true;

    public void Init(ZombieSurvival s, int index, Camera camera, Transform bodyRig, Transform gunT, Transform muzzleT, Transform magT, Light flashLight)
    {
        scenario = s; Index = index; cam = camera; body = bodyRig; gun = gunT; muzzle = muzzleT; magazine = magT; flash = flashLight;
        cc = GetComponent<CharacterController>();
        gunRest = gun.localPosition;
        magRest = magazine.localPosition;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        HurtFlash = Mathf.Max(0, HurtFlash - dt * 2f);
        MuzzleFlash -= dt;
        HitMark -= dt;
        BiteMark = Mathf.Max(0f, BiteMark - dt * 1.5f);
        HealFlash = Mathf.Max(0f, HealFlash - dt * 1.6f);
        landDip = Mathf.Lerp(landDip, 0f, 1f - Mathf.Exp(-9f * dt));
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
        if (cc.isGrounded && !wasGrounded && landTimer <= 0f) { Sfx.Play(Sound.Land, 0.4f); landTimer = 0.3f; landDip = 0.12f; }
        wasGrounded = cc.isGrounded;
        landTimer -= dt;
        if ((cc.collisionFlags & CollisionFlags.Above) != 0 && vy > 0f) vy = 0f;

        // Fire.
        cooldown -= dt;
        if (reloadLeft > 0f)
        {
            reloadLeft -= dt;
            if (reloadLeft <= 0f) Ammo = Magazine;
        }
        else if (Ammo == 0 || (input.Reload && Ammo < Magazine))
        {
            reloadLeft = ReloadTime;
            Sfx.Play(Sound.Reload, 0.8f);
        }
        else if (input.Fire && cooldown <= 0f) { cooldown = FireInterval; Shoot(); }

        // Camera: pitch + recoil kick + head bob. Gun: sway + recoil.
        float speed01 = grounded ? Mathf.Clamp01(planar.magnitude / WalkSpeed) : 0f;
        bobPhase += dt * 11f * speed01;
        float bob = Mathf.Sin(bobPhase) * 0.045f * speed01;
        cam.transform.localPosition = new Vector3(0, 0.72f + bob - landDip, 0);
        cam.transform.localRotation = Quaternion.Euler(-(Pitch + kick), 0, -input.Move.x * 0.8f); // lean a touch into strafes
        // Reloading: dip and roll the gun while the magazine drops out and a new one slides in.
        float reloadT = Mathf.Max(0f, ReloadProgress), tuck = Mathf.Sin(reloadT * Mathf.PI);
        gun.localPosition = gunRest + new Vector3(Mathf.Cos(bobPhase * 0.5f) * 0.015f * speed01 - input.Look.x * 0.0015f, bob * 0.4f - input.Look.y * 0.0015f - tuck * 0.07f - landDip * 0.3f, -recoil * 0.09f);
        gun.localRotation = Quaternion.Euler(-recoil * 6f + tuck * 14f, 0, -tuck * 24f);
        magazine.localPosition = magRest + Vector3.down * 0.5f * Mathf.Clamp01(1f - Mathf.Abs(reloadT - 0.4f) * 3.2f);
    }

    void Shoot()
    {
        Ammo--;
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
            var barrel = hit.collider.GetComponent<ToxicBarrel>();
            if (z != null && !z.Dead)
            {
                bool head = z.IsHead(hit.point);
                z.Hit(this, dir, head ? 3 : 1, head);
                HitMark = z.Dead ? 0.25f : 0.15f;
                HitKind = z.Dead ? 2 : head ? 1 : 0;
            }
            else
            {
                Fx.Burst(scenario.transform, hit.point, new Color(1f, 0.85f, 0.5f), 4, 3f, 0.06f, 0.25f, 8f, glow: true);
                if (barrel != null) barrel.Shot(this);
            }
        }
        // Spent casing flicks out to the right.
        Fx.Burst(scenario.transform, gun.position + cam.transform.right * 0.08f, new Color(0.95f, 0.75f, 0.3f), 1, 3f, 0.016f, 0.5f, 12f, bias: cam.transform.right * 2f + Vector3.up);
        Fx.Tracer(scenario.transform, muzzle.position, end, new Color(1f, 0.9f, 0.6f, 0.9f), 0.035f, 0.06f);
    }

    public void Shake(float amount) => Fx.Shake(cam, amount);

    public void Heal(float amount)
    {
        Health = Mathf.Min(100f, Health + amount);
        HealFlash = 1f;
        Sfx.Play(Sound.Heal, 0.8f);
        Fx.Burst(scenario.transform, transform.position, new Color(0.4f, 1f, 0.5f), 12, 4f, 0.09f, 0.7f, -4f, glow: true);
    }

    public void Damage(float amount, Vector3 from)
    {
        if (!Alive) return;
        Health = Mathf.Max(0f, Health - amount);
        HurtFlash = Mathf.Min(1f, HurtFlash + amount / 15f);
        var to = from - transform.position; to.y = 0f;
        if (to.sqrMagnitude > 0.01f) BiteAngle = Vector3.SignedAngle(transform.forward, to, Vector3.up);
        BiteMark = 1f;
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
    /// <summary>Brutes are big, slow and tough; runners are thin, fast and frail.</summary>
    public enum Kind { Walker, Runner, Brute }

    public bool Dead { get; private set; }
    /// <summary>Fully risen and alive: can bite and be shot.</summary>
    public bool Active => !Dead && rise >= 1f;
    public bool Attacking { get; set; }

    ZombieSurvival owner;
    CharacterController cc;
    float speed, size, detourTimer, feelTimer;
    int health;
    Kind kind;
    Vector3 detour;
    Transform head;
    Transform rig, legL, legR, armL, armR;
    readonly List<Renderer> parts = new List<Renderer>();
    readonly List<Color> partColors = new List<Color>();
    float phase, rise, flash, deathT;
    Vector3 knock;

    static readonly Color[] Skins = { new Color(0.48f, 0.6f, 0.42f), new Color(0.55f, 0.58f, 0.5f), new Color(0.42f, 0.52f, 0.45f) };
    static readonly Color[] Shirts = { new Color(0.35f, 0.3f, 0.45f), new Color(0.5f, 0.25f, 0.22f), new Color(0.3f, 0.4f, 0.32f), new Color(0.55f, 0.52f, 0.45f) };

    public void Init(ZombieSurvival o, Kind k, float spd)
    {
        owner = o; speed = spd; kind = k;
        health = k == Kind.Brute ? 9 : k == Kind.Runner ? 2 : 3;
        size = k == Kind.Brute ? 1.35f : k == Kind.Runner ? 0.95f : Random.Range(0.96f, 1.06f);
        cc = GetComponent<CharacterController>();
        cc.radius = k == Kind.Brute ? 0.55f : 0.4f;
        cc.height = 2f * size; // tall enough that a brute's head can be shot
        cc.center = new Vector3(0, size - 1f, 0);
        cc.enabled = false; // until it has climbed out of the ground
        Build(k == Kind.Brute);
        transform.rotation = Quaternion.LookRotation(-new Vector3(transform.position.x, 0, transform.position.z)); // face the middle
    }

    public bool IsHead(Vector3 point) => point.y - (transform.position.y - 1f) > 1.52f * size;

    void Build(bool brute)
    {
        var skin = Make.Vary(Skins[Random.Range(0, Skins.Length)], 0.08f);
        var shirt = brute ? new Color(0.25f, 0.22f, 0.2f) : kind == Kind.Runner ? Make.Vary(new Color(0.62f, 0.2f, 0.16f), 0.15f) : Make.Vary(Shirts[Random.Range(0, Shirts.Length)], 0.1f);
        var pants = Make.Vary(new Color(0.22f, 0.24f, 0.3f), 0.15f);

        rig = Pivot(transform, new Vector3(0, -1, 0)); // feet
        rig.localScale = brute ? new Vector3(1.6f, size, 1.5f) : kind == Kind.Runner ? new Vector3(0.82f, size, 0.85f) : Vector3.one * size;
        legL = Pivot(rig, new Vector3(-0.15f, 0.95f, 0));
        legR = Pivot(rig, new Vector3(0.15f, 0.95f, 0));
        Part(PrimitiveType.Cube, legL, new Vector3(0, -0.47f, 0), new Vector3(0.22f, 0.9f, 0.24f), pants);
        Part(PrimitiveType.Cube, legR, new Vector3(0, -0.47f, 0), new Vector3(0.22f, 0.9f, 0.24f), pants);

        var torso = Pivot(rig, new Vector3(0, 0.95f, 0));
        torso.localRotation = Quaternion.Euler(18, 0, 0); // hunched
        Part(PrimitiveType.Cube, torso, new Vector3(0, 0.38f, 0), new Vector3(0.62f, 0.78f, 0.36f), shirt);
        Part(PrimitiveType.Cube, torso, new Vector3(0, -0.02f, 0), new Vector3(0.56f, 0.12f, 0.34f), Make.Shade(pants, 0.6f)); // belt
        Part(PrimitiveType.Cube, torso, new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(0.25f, 0.55f), 0.172f), new Vector3(0.24f, 0.2f, 0.03f), new Color(0.35f, 0.05f, 0.05f)); // wound
        head = Pivot(torso, new Vector3(0, 0.95f, 0.05f));
        head.localRotation = Quaternion.Euler(-14f, 0, Random.Range(-14f, 14f));
        Part(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.46f, 0.5f, 0.46f), skin);
        Part(PrimitiveType.Cube, head, new Vector3(0, -0.17f, 0.14f), new Vector3(0.24f, 0.12f, 0.2f), Make.Shade(skin, 0.75f)); // jaw
        if (!brute) Part(PrimitiveType.Sphere, head, new Vector3(0, 0.1f, -0.05f), new Vector3(0.48f, 0.4f, 0.46f), Make.Vary(new Color(0.16f, 0.13f, 0.11f), 0.3f)); // hair
        var eye = kind == Kind.Runner ? new Color(1f, 0.75f, 0.1f) : new Color(1f, 0.15f, 0.1f);
        for (int s = -1; s <= 1; s += 2)
            Make.Glow(PrimitiveType.Sphere, head, new Vector3(s * 0.1f, 0.03f, 0.2f), Vector3.one * (brute ? 0.11f : 0.08f), eye, "Eye");
        if (brute) // shoulder plates
            for (int s = -1; s <= 1; s += 2)
                Part(PrimitiveType.Sphere, torso, new Vector3(s * 0.36f, 0.74f, 0), new Vector3(0.34f, 0.26f, 0.42f), new Color(0.3f, 0.3f, 0.33f));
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
                d = Steer(d);
                if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), (kind == Kind.Runner ? 420f : 240f) * dt);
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
        rig.localRotation = Quaternion.Euler(kind == Kind.Runner ? 14f * pace : 0f, 0, Mathf.Sin(phase) * 6f);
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

    public void Hit(FpsPlayer shooter, Vector3 dir, int damage, bool headshot)
    {
        if (!Active) return;
        flash = 0.07f;
        SetColor(true);
        var flatDir = new Vector3(dir.x, 0, dir.z).normalized;
        knock = flatDir * (kind == Kind.Brute ? 1.2f : 3f);
        var at = headshot ? head.position : transform.position + Vector3.up * 0.3f;
        Fx.Burst(owner.transform, at, new Color(0.45f, 0.04f, 0.04f), 6, 4f, 0.09f, 0.45f, 14f, bias: flatDir * 0.6f);
        Sfx.Play(headshot ? Sound.Headshot : Sound.Hit, 0.6f);
        health -= damage;
        if (health > 0) return;

        Dead = true;
        cc.enabled = false;
        shooter.Kills++;
        if (flatDir != Vector3.zero) transform.rotation = Quaternion.LookRotation(-flatDir); // fall away from the shooter
        Fx.Burst(owner.transform, at, new Color(0.4f, 0.04f, 0.04f), headshot ? 20 : 14, 6f, 0.12f, 0.7f, 14f, bias: flatDir);
        Fx.Stain(owner.transform, new Vector3(transform.position.x, 0.017f, transform.position.z) + flatDir * 0.9f, new Color(0.24f, 0.02f, 0.02f), 0.75f * size);
        if (headshot) head.gameObject.SetActive(false);
        Sfx.Play(Sound.ZombieDie, 0.7f, kind == Kind.Brute ? 0.7f : kind == Kind.Runner ? 1.3f : 1f);
        owner.DropLoot(transform.position, kind == Kind.Brute);
    }

    void OnDestroy()
    {
        foreach (var p in parts) if (p != null) Destroy(p.sharedMaterial); // each part has its own copy
    }
}

/// <summary>On a glowing barrel's drum: a few bullets, or a nearby blast, set it off.</summary>
public class ToxicBarrel : MonoBehaviour
{
    public ZombieSurvival Owner;
    int health = 3;
    float fuse = -1f;
    FpsPlayer shooter;

    public void Shot(FpsPlayer by)
    {
        if (--health <= 0) Ignite(by, 0f);
    }

    /// <summary>Chain reactions go off a moment later, so you can see them spread.</summary>
    public void Ignite(FpsPlayer by, float delay = 0.18f)
    {
        if (fuse >= 0f) return;
        fuse = delay;
        shooter = by;
    }

    void Update()
    {
        if (fuse < 0f) return;
        fuse -= Time.deltaTime;
        if (fuse > 0f) return;
        fuse = 1000f; // only once
        var barrel = transform.parent.gameObject;
        barrel.SetActive(false);
        Owner.Explode(transform.position, shooter);
        Destroy(barrel);
    }
}

/// <summary>Heals the player who walks over it. Disappears after a while.</summary>
public class Medkit : MonoBehaviour
{
    public const float Amount = 30f;
    const float Lifetime = 18f;
    Transform box;
    float age;

    void Awake()
    {
        box = new GameObject("Box").transform;
        box.SetParent(transform, false);
        Make.Prim(PrimitiveType.Cube, box, Vector3.zero, new Vector3(0.6f, 0.4f, 0.3f), new Color(0.92f, 0.92f, 0.9f), "Case", collider: false);
        var red = new Color(1f, 0.2f, 0.2f);
        Make.Glow(PrimitiveType.Cube, box, Vector3.zero, new Vector3(0.24f, 0.08f, 0.32f), red, "Cross");
        Make.Glow(PrimitiveType.Cube, box, Vector3.zero, new Vector3(0.08f, 0.24f, 0.32f), red, "Cross");
        Make.Glow(PrimitiveType.Cylinder, transform, new Vector3(0, -0.52f, 0), new Vector3(1.6f, 0.004f, 1.6f), new Color(0.4f, 1f, 0.5f, 0.25f), "Marker");
        Make.Glow(PrimitiveType.Cylinder, transform, new Vector3(0, 1.6f, 0), new Vector3(0.12f, 2f, 0.12f), new Color(0.4f, 1f, 0.5f, 0.18f), "Beam");
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age > Lifetime) { Destroy(gameObject); return; }
        box.localPosition = Vector3.up * Mathf.Sin(age * 3f) * 0.08f;
        box.localRotation = Quaternion.Euler(0, age * 90f, 0);
        box.localScale = Vector3.one * (age > Lifetime - 4f && Mathf.Repeat(age * 4f, 1f) < 0.4f ? 0.6f : 1f); // blink before vanishing
    }
}
