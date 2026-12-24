using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the arena of Zombie Survival: a crossroads walled off from a dead city. What you bump into is plain invisible
/// boxes and capsules; what you see are the models from StreetModels.
/// </summary>
public class Street
{
    public const float Half = 25f; // from the middle to the wall
    public static readonly Color Fog = new Color(0.12f, 0.13f, 0.19f);
    static readonly Color LampWarm = new Color(1f, 0.76f, 0.45f), Ooze = new Color(0.4f, 1f, 0.3f), Fire = new Color(1f, 0.5f, 0.16f);

    readonly ZombieSurvival owner;
    readonly Transform root;
    readonly List<Vector3> occupied = new List<Vector3>(); // x, z = position; y = radius

    public Street(ZombieSurvival scenario)
    {
        owner = scenario;
        root = scenario.transform;
        Make.Atmosphere(new Color(0.32f, 0.34f, 0.48f), new Color(0.2f, 0.19f, 0.23f), new Color(0.08f, 0.08f, 0.08f), Fog, 0.033f);
        Make.Sun(root, new Color(0.66f, 0.72f, 1f), 0.5f, new Vector3(38, -60, 0)); // moonlight; NightSky.shader puts the moon on this side
        Sky();
        Ground();
        Walls();
        Props();
    }

    // ---------------------------------------------------------------- what you bump into

    static Transform At(Transform parent, Vector3 pos, float turn, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(0, turn, 0);
        return t;
    }

    static GameObject SolidBox(Transform parent, Vector3 centre, Vector3 size, string name)
    {
        var go = At(parent, centre, 0, name).gameObject;
        go.AddComponent<BoxCollider>().size = size;
        return go;
    }

    static GameObject SolidPillar(Transform parent, Vector3 foot, float radius, float height, string name)
    {
        var go = At(parent, foot + Vector3.up * height * 0.5f, 0, name).gameObject;
        var c = go.AddComponent<CapsuleCollider>();
        c.radius = radius;
        c.height = height;
        return go;
    }

    // ---------------------------------------------------------------- surroundings

    void Sky()
    {
        Model.Add(Shape.Sky, root, Vector3.zero);
        Model.Add(Shape.City, root, Vector3.zero);
        // Ground mist in sheets, so it wraps round legs and tyres.
        foreach (var sheet in new[] { new Vector2(0.18f, 0.3f), new Vector2(0.45f, 0.22f), new Vector2(0.85f, 0.13f) })
            Model.Add(Shape.Mist, root, new Vector3(0, sheet.x, 0), 0, new Color(0.3f, 0.33f, 0.44f, sheet.y)).transform.localScale = new Vector3(62f, 1f, 62f);

        var ash = new GameObject("Ash").AddComponent<MoteEmitter>();
        ash.transform.SetParent(root, false);
        ash.transform.localPosition = new Vector3(0, 3f, 0);
        ash.Area = new Vector3(40f, 5f, 40f);
        ash.Size = new Vector3(0.028f, 0.004f, 0.022f);
        ash.Color = new Color(0.55f, 0.5f, 0.48f);
        ash.Wind = new Vector3(0.5f, -0.05f, 0.25f);
        ash.PerSecond = 16f; ash.Life = 7f;
    }

    void Ground()
    {
        SolidBox(root, new Vector3(0, -0.5f, 0), new Vector3(Half * 2, 1, Half * 2), "Ground");
        for (int i = 0; i < StreetModels.TilesAcross * StreetModels.TilesAcross; i++) Model.Add(Shape.Ground, root, Vector3.zero, i);
    }

    void Walls()
    {
        for (int side = 0; side < 4; side++)
        {
            var wall = At(root, Vector3.zero, side * 90f, "WallSide"); // the wall runs along X, at the far -Z edge, facing in
            SolidBox(wall, new Vector3(0, 1.6f, -Half), new Vector3(Half * 2, 3.2f, 1f), "Wall");
            int pieces = Mathf.RoundToInt(Half * 2 / StreetModels.WallLength), last = -1;
            for (int i = 0; i < pieces; i++)
            {
                int kind;
                do kind = Random.value < 0.35f ? 0 : Random.Range(1, StreetModels.WallKinds); while (kind == last);
                last = kind;
                if (i == 0 || i == pieces - 1) kind = 0; // keep the corners whole
                Model.Add(Shape.Wall, wall, new Vector3((i + 0.5f) * StreetModels.WallLength - Half, 0, -Half), kind);
            }
        }
    }

    // ---------------------------------------------------------------- props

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

    void Props()
    {
        // Street lamps beside the roads.
        // Position, and which way the arm reaches (toward the road).
        var lampSpots = new[] { new Vector3(4.6f, 0, -14), new Vector3(-4.6f, 0, 11), new Vector3(4.6f, 0, 19), new Vector3(14, 0, 4.6f), new Vector3(-16, 0, -4.6f), new Vector3(-21, 0, 4.6f) };
        var lampArms = new[] { Vector3.left, Vector3.right, Vector3.left, Vector3.back, Vector3.forward, Vector3.back };
        for (int i = 0; i < lampSpots.Length; i++)
        {
            occupied.Add(new Vector3(lampSpots[i].x, 1f, lampSpots[i].z));
            Lamp(lampSpots[i], lampArms[i], i == 1, i == 0 || i == 3 || i == 4);
        }

        int police = Random.Range(0, 3);
        for (int i = 0; i < 3; i++) Car(FreeSpot(2.4f), i == police ? StreetModels.Police : i == (police + 1) % 3 ? StreetModels.Sedan : StreetModels.Wreck);
        for (int i = 0; i < 9; i++) Crate(FreeSpot(1.1f));
        for (int i = 0; i < 9; i++)
        {
            var p = FreeSpot(0.6f);
            if (i < 4) ToxicDrum(p); else if (i < 6) FireDrum(p); else Drum(p);
        }
        for (int i = 0; i < 4; i++) Barrier(FreeSpot(1.6f));
        for (int i = 0; i < 6; i++) Tree(FreeSpot(0.6f), i % StreetModels.Trees);
    }

    void Lamp(Vector3 p, Vector3 armDir, bool failing, bool shadows)
    {
        var lamp = At(root, p, 0, "StreetLamp");
        lamp.localRotation = Quaternion.LookRotation(armDir);
        SolidPillar(lamp, Vector3.zero, 0.09f, 5.2f, "Pole");
        Model.Add(Shape.StreetLamp, lamp, Vector3.zero, 0);
        var bulb = Model.Add(Shape.StreetLamp, lamp, Vector3.zero, 1);
        var head = new Vector3(0, 5.06f, 1.12f);
        var halo = Model.Add(Shape.Halo, lamp, head + Vector3.down * 0.08f, 0, UI.Alpha(LampWarm, 0.55f));
        halo.transform.localScale = Vector3.one * 2.2f;
        var beam = Model.Add(Shape.Beam, lamp, head, 0, UI.Alpha(LampWarm, 0.2f));
        var light = Make.Spot(lamp, head, LampWarm, 16f, 124f, 3.9f);
        light.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        light.cullingMask = ~0; // these do light the guns
        if (!shadows) light.shadows = LightShadows.None;
        if (!failing) return;
        var flicker = light.gameObject.AddComponent<Flicker>();
        flicker.Lamp = light;
        flicker.Glows = new[] { bulb.gameObject, halo.gameObject, beam.gameObject };
    }

    void Car(Vector3 p, int kind)
    {
        var car = At(root, p, Random.Range(0f, 360f), "Car");
        SolidBox(car, new Vector3(0, 0.75f, 0), new Vector3(4f, 0.9f, 1.9f), "Car");
        SolidBox(car, new Vector3(-0.25f, 1.48f, 0), new Vector3(2.2f, 0.6f, 1.7f), "Car");
        var paint = new[] { new Color(0.42f, 0.1f, 0.08f), new Color(0.12f, 0.3f, 0.34f), new Color(0.52f, 0.48f, 0.4f), new Color(0.2f, 0.23f, 0.3f) };
        Model.Add(Shape.Car, car, Vector3.zero, kind, paint[Random.Range(0, paint.Length)]);
        if (kind == StreetModels.Wreck)
        {
            var smoke = At(car, new Vector3(1.2f, 1f, 0), 0, "Smoke").gameObject.AddComponent<Smoulder>();
            smoke.Smoke = new Color(0.1f, 0.1f, 0.12f, 0.4f); smoke.PerSecond = 2.2f; smoke.Size = 0.7f;
            return;
        }
        var beamGlow = Model.Add(Shape.Halo, car, new Vector3(2.08f, 0.7f, 0.62f), 0, new Color(1f, 0.93f, 0.72f, 0.5f));
        beamGlow.transform.localScale = Vector3.one * 0.9f;
        foreach (int z in new[] { -1, 1 }) Model.Add(Shape.Halo, car, new Vector3(-2.08f, 0.8f, z * 0.66f), 0, new Color(1f, 0.08f, 0.04f, 0.4f)).transform.localScale = Vector3.one * 0.55f;
        if (kind != StreetModels.Police) return;
        var siren = car.gameObject.AddComponent<Siren>();
        siren.Red = Beacon(car, -0.33f, new Color(1f, 0.08f, 0.05f));
        siren.Blue = Beacon(car, 0.33f, new Color(0.12f, 0.25f, 1f));
    }

    static GameObject Beacon(Transform car, float z, Color c)
    {
        var beacon = At(car, new Vector3(-0.3f, 1.86f, z), 0, "Beacon");
        Model.Add(Shape.Halo, beacon, Vector3.zero, 0, UI.Alpha(c, 0.9f)).transform.localScale = Vector3.one * 1.9f;
        Make.Lamp(beacon, new Vector3(0, 1.1f, 0), c, 12f, 1.8f);
        return beacon.gameObject;
    }

    void Crate(Vector3 p)
    {
        int stack = Random.value < 0.35f ? 2 : 1;
        for (int i = 0; i < stack; i++)
        {
            float s = i == 0 ? 1.5f : 1.1f;
            var crate = SolidBox(root, new Vector3(p.x, i == 0 ? 0.75f : 2.05f, p.z), Vector3.one * s, "Crate").transform;
            crate.localRotation = Quaternion.Euler(0, Random.Range(0f, 90f), 0);
            Model.Add(Shape.Crate, crate, Vector3.zero, Random.Range(0, 3)).transform.localScale = Vector3.one * s;
        }
    }

    Transform Barrel(Vector3 p, out GameObject drum)
    {
        var barrel = At(root, p, Random.Range(0f, 360f), "Barrel");
        drum = SolidPillar(barrel, Vector3.zero, 0.45f, 1.2f, "Drum");
        return barrel;
    }

    void Drum(Vector3 p)
    {
        var paint = new[] { new Color(0.42f, 0.13f, 0.08f), new Color(0.13f, 0.24f, 0.34f), new Color(0.2f, 0.27f, 0.17f) };
        Model.Add(Shape.Drum, Barrel(p, out _), Vector3.zero, StreetModels.Rusty, paint[Random.Range(0, paint.Length)], Random.value);
    }

    /// <summary>Toxic barrels glow, and blow up when shot.</summary>
    void ToxicDrum(Vector3 p)
    {
        var barrel = Barrel(p, out var drum);
        Model.Add(Shape.Drum, barrel, Vector3.zero, StreetModels.Toxic, null, Random.value);
        Model.Add(Shape.Halo, barrel, new Vector3(0, 1.15f, 0), 0, UI.Alpha(Ooze, 0.32f)).transform.localScale = Vector3.one * 2.4f;
        Model.Add(Shape.Mist, barrel, new Vector3(0, 0.3f, 0), 0, new Color(0.16f, 0.5f, 0.12f, 0.6f)).transform.localScale = new Vector3(5f, 1f, 5f);
        var fumes = At(barrel, new Vector3(0, 1.25f, 0), 0, "Fumes").gameObject.AddComponent<Smoulder>();
        fumes.Smoke = new Color(0.2f, 0.5f, 0.14f, 0.3f); fumes.PerSecond = 1.6f; fumes.Size = 0.45f;
        fumes.Lamp = Make.Lamp(barrel, new Vector3(0, 1.6f, 0), Ooze, 6f, 1.4f);
        fumes.Unsteady = 0.12f;
        drum.AddComponent<ToxicBarrel>().Owner = owner;
    }

    void FireDrum(Vector3 p)
    {
        var barrel = Barrel(p, out _);
        Model.Add(Shape.FireDrum, barrel, Vector3.zero);
        for (int i = 0; i < 3; i++)
        {
            var flame = Model.Add(Shape.Flame, barrel, new Vector3((i - 1) * 0.16f, 1.52f - i % 2 * 0.1f, i == 1 ? 0.08f : -0.06f), 0, new Color(1f, 0.8f, 0.6f, 0.95f), i * 0.37f);
            flame.transform.localScale = new Vector3(0.75f, i == 1 ? 1.35f : 1f, 1f);
        }
        Model.Add(Shape.Halo, barrel, new Vector3(0, 1.4f, 0), 0, UI.Alpha(Fire, 0.42f)).transform.localScale = Vector3.one * 3.4f;
        var fire = At(barrel, new Vector3(0, 1.9f, 0), 0, "Fire").gameObject.AddComponent<Smoulder>();
        fire.Smoke = new Color(0.08f, 0.075f, 0.08f, 0.45f); fire.PerSecond = 2.5f; fire.Size = 0.6f; fire.Embers = true;
        fire.Lamp = Make.Lamp(barrel, new Vector3(0, 1.9f, 0), Fire, 11f, 2.2f);
        fire.Unsteady = 0.35f;
    }

    void Barrier(Vector3 p)
    {
        var barrier = SolidBox(root, new Vector3(p.x, 0.45f, p.z), new Vector3(3f, 0.9f, 0.55f), "Barrier").transform;
        barrier.localRotation = Quaternion.Euler(0, Random.Range(0f, 180f), 0);
        Model.Add(Shape.Barricade, barrier, new Vector3(0, -0.45f, 0), 0, null, Random.value);
    }

    void Tree(Vector3 p, int kind)
    {
        float tall = Random.Range(3.2f, 4.8f);
        SolidPillar(root, p, 0.2f, tall, "Trunk");
        var tree = Model.Add(Shape.Tree, root, p, kind, null, Random.value).transform;
        tree.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        tree.localScale = Vector3.one * tall / StreetModels.Tall;
    }
}

/// <summary>Police lights: red and blue take turns, in quick double flashes.</summary>
public class Siren : MonoBehaviour
{
    public GameObject Red, Blue;

    void Update()
    {
        float t = Mathf.Repeat(Time.time * 1.15f, 1f);
        bool on = Mathf.Repeat(t * 4f, 1f) < 0.6f;
        Red.SetActive(on && t < 0.5f);
        Blue.SetActive(on && t >= 0.5f);
    }
}

/// <summary>Sends up smoke, fumes or embers, and makes a lamp waver like firelight.</summary>
public class Smoulder : MonoBehaviour
{
    public Color Smoke;
    public float PerSecond = 2f, Size = 0.5f, Unsteady;
    public bool Embers;
    public Light Lamp;
    float due, ember, full, seed;
    Transform world;

    void Start()
    {
        world = GetComponentInParent<Scenario>().transform;
        seed = Random.value * 100f;
        if (Lamp != null) full = Lamp.intensity;
    }

    void Update()
    {
        due += Time.deltaTime * PerSecond;
        for (; due >= 1f; due -= 1f) ZombieFx.Rise(world, transform.position + Random.insideUnitSphere * 0.15f, Smoke, Size * Random.Range(0.8f, 1.2f), Random.Range(2f, 3.2f));
        if (Embers) ember += Time.deltaTime * 5f;
        for (; ember >= 1f; ember -= 1f) ZombieFx.Ember(world, transform.position + new Vector3(Random.Range(-0.25f, 0.25f), -0.5f, Random.Range(-0.25f, 0.25f)));
        if (Lamp != null) Lamp.intensity = full * (1f - Unsteady + Unsteady * 2f * Mathf.PerlinNoise(seed, Time.time * 7f));
    }
}
