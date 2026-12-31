using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The arena of Until Sunrise: a walled graveyard in the woods with a ruined chapel in the middle, crypts,
/// hedges and rows of headstones. Every wall is part of a loop, so there is always a way round.
/// This is the solid part, plus the lights and the sky; NightScenery draws it all from the tables below.
/// Also knows which ground is open, for the bots and for scattering traps, and turns night into day.
/// </summary>
public class Graveyard : MonoBehaviour
{
    public const float Half = 19f;

    // Black and white film (see NightFilm): every light is white, and the mist is lit from behind so that things stand out black against it.
    static readonly Color NightFog = Grey(0.37f), DawnFog = Grey(0.78f);
    static Color Grey(float v, float a = 1f) => new Color(v, v, v, a);
    public static Color NightSky => NightFog;

    // ---------------------------------------------------------------- the lie of the land

    /// <summary>A block standing on the ground that nobody can walk or see through: centre, size and height.</summary>
    public readonly struct Block
    {
        public readonly float X, Z, W, D, H;
        public Block(float x, float z, float w, float d, float h) { X = x; Z = z; W = w; D = d; H = h; }
        public bool AlongX => W > D;
        /// <summary>Metres from a point on the ground to its nearest side. 0 inside.</summary>
        public float Gap(float x, float z)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(x - X) - W / 2f), dz = Mathf.Max(0f, Mathf.Abs(z - Z) - D / 2f);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }

    static Block Span(float x0, float x1, float z0, float z1, float h) => new Block((x0 + x1) / 2f, (z0 + z1) / 2f, x1 - x0, z1 - z0, h);

    /// <summary>13 x 10 metres, roofless, with an opening on every side.</summary>
    public static readonly Block[] Chapel =
    {
        Span(-6.5f, -1.5f, -5f, -4.4f, 3.4f), Span(1.5f, 6.5f, -5f, -4.4f, 3.8f), Span(-6.5f, 1f, 4.4f, 5f, 4.2f), Span(4f, 6.5f, 4.4f, 5f, 3f),
        Span(-6.5f, -5.9f, -4.4f, -1.2f, 3.6f), Span(-6.5f, -5.9f, 1.8f, 4.4f, 3.4f), Span(5.9f, 6.5f, -4.4f, -0.6f, 3.2f), Span(5.9f, 6.5f, 2.2f, 4.4f, 3f),
    };
    public static readonly Block[] Pews =
    {
        new Block(-2.7f, -2.7f, 2.2f, 0.5f, 0.5f), new Block(2.7f, -2.7f, 2.2f, 0.5f, 0.5f), new Block(-2.7f, -0.8f, 2.2f, 0.5f, 0.5f),
        new Block(2.7f, -0.8f, 2.2f, 0.5f, 0.5f), new Block(-2.7f, 1.1f, 2.2f, 0.5f, 0.5f), new Block(2.7f, 1.1f, 2.2f, 0.5f, 0.5f),
    };
    public static readonly Block Altar = new Block(-1.6f, 3.4f, 2.4f, 0.9f, 1f);
    /// <summary>The first one's door faces away from the fence at +Z, the second's from the one at -Z.</summary>
    public static readonly Block[] Crypts = { new Block(12.4f, 12.2f, 4.6f, 4.2f, 3f), new Block(-12.4f, -12.2f, 4.2f, 4.6f, 3f) };
    public static readonly Block[] Hedges =
    {
        new Block(-12.6f, 13.6f, 6.4f, 1f, 2.2f), new Block(-15.4f, 8f, 1f, 5.4f, 2.2f), new Block(-10.4f, 8.2f, 4.2f, 1f, 2.2f), new Block(-5f, 11.4f, 1f, 5.6f, 2.2f),
        new Block(15.2f, 5.2f, 3.6f, 1f, 2.2f), new Block(10.6f, 3.4f, 1f, 6f, 2.2f), new Block(7f, 10.4f, 1f, 5f, 2.2f),
    };
    public static readonly Block[] Ruins =
    {
        new Block(-10.6f, -3.6f, 0.8f, 6.4f, 2.4f), new Block(-15.4f, -4.4f, 3f, 0.8f, 2.3f), new Block(-5.2f, -10.6f, 6.4f, 0.8f, 2.3f), new Block(4.2f, -11.6f, 0.8f, 5.6f, 2.4f),
        new Block(11.8f, -4.6f, 6f, 0.8f, 2.3f), new Block(-13.4f, 2.8f, 4.4f, 0.8f, 2.3f), new Block(-1.4f, 15.2f, 3.6f, 0.8f, 2.3f),
    };
    public static readonly Block[] Paths = { new Block(0, -12f, 2.6f, 14f, 0), new Block(2.5f, 12f, 2.4f, 14f, 0), new Block(-12.5f, 0.4f, 13f, 2.2f, 0) };
    public static readonly Vector2[] Trees = { new Vector2(9.6f, 16.4f), new Vector2(-9f, 4.6f), new Vector2(16.8f, 0.6f), new Vector2(1f, -16.6f), new Vector2(-7.4f, -15.8f), new Vector2(-17f, 0.2f), new Vector2(8.4f, -1.4f) };
    /// <summary>Few and far between: landmarks to steer by, with plenty of dark in the gaps.</summary>
    public static readonly Vector2[] Lanterns = { new Vector2(2.6f, -7f), new Vector2(-8.6f, 11.2f), new Vector2(14f, 8.8f), new Vector2(-13.6f, -9.2f), new Vector2(16.6f, -6.4f) };

    public struct Grave { public Vector3 At; public Quaternion Lean; }

    /// <summary>
    /// Two plots of headstones and a few strays: just high enough to hide behind when sneaking. Each leans its own way;
    /// the same seed gives the same ones.
    /// </summary>
    public static List<Grave> Graves(int seed)
    {
        var random = new System.Random(seed);
        float Range(float a) => a * ((float)random.NextDouble() * 2f - 1f);
        var graves = new List<Grave>();
        void Dig(float x, float z) => graves.Add(new Grave { At = new Vector3(x + Range(0.15f), 0, z), Lean = Quaternion.Euler(Range(7f), Range(8f), Range(5f)) });
        for (int row = 0; row < 3; row++)
            for (int i = 0; i < 4; i++) Dig(7.8f + i * 2.8f, -8f - row * 3.6f);
        for (int i = 0; i < 4; i++) Dig(-16f + i * 2.7f, -7.4f);
        Dig(0.6f, 10f);
        Dig(-8.6f, 16.6f);
        Dig(17f, 8.8f);
        return graves;
    }

    // ---------------------------------------------------------------- building

    const float MoonPower = 1.1f;
    /// <summary>Degrees the yard is turned this round.</summary>
    public float Turned { get; private set; }
    Light moonlight, sunlight;
    Material sky, mist;

    public void Build()
    {
        moonlight = Make.Sun(transform, Color.white, MoonPower, new Vector3(30f, 70f, 0f));
        sunlight = Make.Sun(transform, Color.white, 0f, new Vector3(14f, -90f, 0f)); // from the east (+X)
        sky = Looks.Effect(Looks.Kind.Sky, transform, Vector3.zero, Vector3.one * 900f, Color.black, "Sky").GetComponent<Renderer>().material;
        mist = Looks.Effect(Looks.Kind.Mist, transform, new Vector3(0, 1.05f, 0), new Vector3(52f, 2.2f, 52f), Color.white, "Mist").GetComponent<Renderer>().material;

        var yard = new GameObject("Yard").transform; // turned a random way each round
        yard.SetParent(transform, false);
        Turned = Random.Range(0, 4) * 90f;
        yard.localRotation = Quaternion.Euler(0, Turned, 0);
        int seed = Random.Range(1, 1000000);
        BuildSolids(yard, seed);
        BuildLights(yard);
        yard.gameObject.AddComponent<NightScenery>().Grow(seed);

        SetDawn(0f);
        BuildMap();
    }

    /// <summary>Everything that can be bumped into, unseen.</summary>
    static void BuildSolids(Transform yard, int seed)
    {
        Transform Solid(Vector3 at, Vector3 size, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(yard, false);
            go.transform.localPosition = at;
            go.AddComponent<BoxCollider>().size = size;
            return go.transform;
        }
        void Stand(Block b, string name) => Solid(new Vector3(b.X, b.H / 2f, b.Z), new Vector3(b.W, b.H, b.D), name);
        void Post(Vector2 at, float radius, float height, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(yard, false);
            go.transform.localPosition = new Vector3(at.x, height / 2f, at.y);
            var c = go.AddComponent<CapsuleCollider>();
            c.radius = radius;
            c.height = height;
        }

        Solid(new Vector3(0, -0.5f, 0), new Vector3(100f, 1f, 100f), "Ground");
        for (int side = 0; side < 4; side++) // taller than anyone can leap
        {
            var turn = Quaternion.Euler(0, side * 90f, 0);
            Solid(turn * new Vector3(0, 4f, Half + 0.5f), new Vector3(Half * 2f + 2f, 8f, 1f), "Edge").localRotation = turn;
        }
        foreach (var b in Chapel) Stand(b, "ChapelWall");
        foreach (var b in Pews) Stand(b, "Pew");
        foreach (var b in Crypts) Stand(b, "Crypt");
        foreach (var b in Hedges) Stand(b, "Hedge");
        foreach (var b in Ruins) Stand(b, "Ruin");
        Stand(Altar, "Altar");
        foreach (var g in Graves(seed)) Solid(g.At + g.Lean * new Vector3(0, 0.6f, 0), new Vector3(1f, 1.2f, 0.26f), "Headstone").localRotation = g.Lean;
        foreach (var t in Trees) Post(t, 0.25f, 5.4f, "Trunk");
        foreach (var l in Lanterns) Post(l, 0.06f, 2.4f, "Pole");
    }

    static void BuildLights(Transform yard)
    {
        Make.Lamp(yard, new Vector3(Altar.X, 1.9f, Altar.Z - 0.9f), Color.white, 9f, 0.75f).gameObject.AddComponent<Gutter>();
        for (int i = 0; i < Lanterns.Length; i++)
        {
            var p = new Vector3(Lanterns[i].x, 2.66f, Lanterns[i].y);
            var bulb = Make.Glow(PrimitiveType.Sphere, yard, p, new Vector3(0.13f, 0.24f, 0.13f), Color.white, "Flame");
            var halo = Looks.Glow(yard, p, 3.4f, new Color(1f, 1f, 1f, 0.5f), "Halo");
            var lamp = Make.Lamp(yard, p, Color.white, 9.5f, 1.05f);
            if (i != 3) { lamp.gameObject.AddComponent<Gutter>(); continue; }
            var flicker = lamp.gameObject.AddComponent<Flicker>();
            flicker.Lamp = lamp;
            flicker.Glows = new[] { bulb, halo };
        }
    }

    // ---------------------------------------------------------------- night into day

    /// <summary>Where the moon and the sun stand. The sky's shader has the same two lines.</summary>
    public static Vector3 MoonAt(float t) => new Vector3(-0.814f, 0.5f - t * 0.75f, -0.296f).normalized;
    public static Vector3 SunAt(float t) => new Vector3(1f, Mathf.Lerp(-0.42f, 0.24f, t), 0f).normalized;

    /// <summary>0 = dead of night, 1 = the sun is up.</summary>
    public void SetDawn(float t)
    {
        float late = t * t; // the light comes slowly, then all at once
        Gutter.Dim = 1f - 0.7f * late;
        Air(t);
        moonlight.intensity = MoonPower * Mathf.Clamp01(1f - t / 0.62f);
        moonlight.enabled = t < 0.62f;
        moonlight.transform.localRotation = Quaternion.LookRotation(-MoonAt(t));
        sunlight.intensity = 1.25f * late;
        sunlight.enabled = t > 0f;
        sunlight.transform.localRotation = Quaternion.LookRotation(-new Vector3(1f, Mathf.Lerp(0.07f, 0.27f, t), 0f)); // its glow comes before it does
        float whole = Mathf.Floor(t * 255f) / 255f; // the rest goes in green, or the sky would turn in steps online
        sky.color = new Color(whole, (t - whole) * 255f, 0f);
        mist.color = Color.Lerp(Grey(0.56f, 0.5f), Grey(0.85f, 0.3f), late);
    }

    public static Color Horizon(float t) => Color.Lerp(NightFog, DawnFog, t * t);

    /// <summary>
    /// The light all round and the mist, `t` of the way to sunrise. The film before the round (UntilSunriseFilm) plays with them:
    /// `lift` times as much light, the mist `tint` times as pale, and `thick` in place of how thick it is.
    /// </summary>
    public static void Air(float t, float lift = 1f, float tint = 1f, float thick = -1f)
    {
        float late = t * t;
        Make.Atmosphere(Grey(Mathf.Lerp(0.54f, 0.68f, late) * lift), Grey(Mathf.Lerp(0.46f, 0.6f, late) * lift), Grey(Mathf.Lerp(0.2f, 0.3f, late) * lift),
                        Horizon(t) * tint, thick < 0f ? Mathf.Lerp(0.045f, 0.014f, t) : thick);
    }

    // ---------------------------------------------------------------- map of open ground

    const float Cell = 0.75f, Clearance = 0.55f;
    const int N = 51; // cells per side
    const float Far = 1e6f;
    public const int Cells = N * N;

    readonly bool[] open = new bool[Cells];
    readonly List<int> openCells = new List<int>();
    readonly Queue<int> frontier = new Queue<int>();
    readonly bool[] queued = new bool[Cells];

    static Vector3 Centre(int cell) => new Vector3((cell % N - (N - 1) / 2f) * Cell, 0, (cell / N - (N - 1) / 2f) * Cell);

    static int CellAt(Vector3 p) =>
        Mathf.Clamp(Mathf.RoundToInt(p.x / Cell + (N - 1) / 2f), 0, N - 1) + N * Mathf.Clamp(Mathf.RoundToInt(p.z / Cell + (N - 1) / 2f), 0, N - 1);

    void BuildMap()
    {
        Physics.SyncTransforms();
        for (int c = 0; c < Cells; c++)
        {
            var p = Centre(c);
            open[c] = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) < Half - Clearance;
            if (!open[c]) continue;
            foreach (var col in Physics.OverlapCapsule(p + Vector3.up * (Clearance + 0.1f), p + Vector3.up * 1.6f, Clearance))
                if (col.transform.IsChildOf(transform)) { open[c] = false; break; } // the last round's walls may still be here
        }

        // Only count ground that connects to the front door.
        var reach = new float[Cells];
        Measure(new Vector3(0, 0, 0), reach);
        openCells.Clear();
        for (int c = 0; c < Cells; c++)
        {
            open[c] &= reach[c] < Far;
            if (open[c]) openCells.Add(c);
        }
    }

    public Vector3 RandomSpot() => Centre(openCells[Random.Range(0, openCells.Count)]);

    /// <summary>`count` open spots, spread out over the whole yard.</summary>
    public List<Vector3> Scatter(int count)
    {
        var spots = new List<Vector3>();
        for (int i = 0; i < count; i++)
        {
            Vector3 best = RandomSpot();
            float bestGap = -1f;
            for (int k = 0; k < 24; k++) // best of a few tries: far from the others
            {
                var p = RandomSpot();
                float gap = Half;
                foreach (var s in spots) gap = Mathf.Min(gap, (s - p).magnitude);
                if (gap > bestGap) { bestGap = gap; best = p; }
            }
            spots.Add(best);
        }
        return spots;
    }

    /// <summary>The open cell nearest to a point, which may be right up against a wall.</summary>
    int Nearest(Vector3 p)
    {
        int c = CellAt(p);
        if (open[c]) return c;
        int cx = c % N, cz = c / N, best = c;
        float bestD = float.MaxValue;
        for (int z = Mathf.Max(0, cz - 3); z <= Mathf.Min(N - 1, cz + 3); z++)
            for (int x = Mathf.Max(0, cx - 3); x <= Mathf.Min(N - 1, cx + 3); x++)
            {
                if (!open[z * N + x]) continue;
                float d = (Centre(z * N + x) - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = z * N + x; }
            }
        return best;
    }

    /// <summary>
    /// Walking distance in metres from a point to every cell. `extra` (optional) adds a cost to cells to be avoided.
    /// </summary>
    public void Measure(Vector3 from, float[] dist, float[] extra = null)
    {
        for (int i = 0; i < Cells; i++) dist[i] = Far;
        int start = Nearest(from);
        dist[start] = 0f;
        frontier.Clear();
        frontier.Enqueue(start);
        while (frontier.Count > 0)
        {
            int c = frontier.Dequeue();
            queued[c] = false;
            int cx = c % N, cz = c / N;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = cx + dx, z = cz + dz;
                    if ((dx == 0 && dz == 0) || x < 0 || z < 0 || x >= N || z >= N) continue;
                    int n = z * N + x;
                    if (!open[n]) continue;
                    if (dx != 0 && dz != 0 && (!open[cz * N + x] || !open[z * N + cx])) continue; // don't cut corners
                    float d = dist[c] + (dx != 0 && dz != 0 ? 1.4142f : 1f) * Cell + (extra != null ? extra[n] : 0f);
                    if (d >= dist[n] - 0.0001f) continue;
                    dist[n] = d;
                    if (!queued[n]) { queued[n] = true; frontier.Enqueue(n); }
                }
        }
    }

    public float At(float[] dist, Vector3 p) => dist[Nearest(p)];

    /// <summary>
    /// Follow a distance map downhill from `from` toward where it was measured from. Returns a point a few
    /// steps along that can be walked to in a straight line. `visit` (optional) sees every cell on the way.
    /// Pass the same `extra` costs the map was measured with, so the straight line avoids those cells too.
    /// </summary>
    public Vector3 Downhill(float[] dist, Vector3 from, System.Action<int> visit = null, float[] extra = null)
    {
        int c = Nearest(from);
        var target = Centre(c);
        bool straight = true;
        for (int steps = 0; steps < 200 && dist[c] > 0f; steps++)
        {
            int best = c, cx = c % N, cz = c / N;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = cx + dx, z = cz + dz;
                    if (x < 0 || z < 0 || x >= N || z >= N) continue;
                    if (dx != 0 && dz != 0 && (!open[cz * N + x] || !open[z * N + cx])) continue;
                    if (open[z * N + x] && dist[z * N + x] < dist[best]) best = z * N + x;
                }
            if (best == c) break;
            c = best;
            visit?.Invoke(c);
            if (straight && steps < 10 && (steps == 0 || Clear(from, Centre(c), extra))) target = Centre(c);
            else straight = false;
            if (!straight && visit == null) break;
        }
        return target;
    }

    /// <summary>Can someone walk straight from a to b, without crossing any cell with an `extra` cost?</summary>
    public bool Clear(Vector3 a, Vector3 b, float[] extra = null)
    {
        var d = b - a; d.y = 0f;
        int steps = Mathf.CeilToInt(d.magnitude / 0.3f);
        for (int i = 1; i <= steps; i++)
        {
            int c = CellAt(a + d * i / steps);
            if (!open[c] || (extra != null && extra[c] > 0f)) return false;
        }
        return true;
    }

    /// <summary>Make the cells around a point costlier to walk through (see Measure).</summary>
    public void AddCost(float[] extra, Vector3 at, float radius, float cost)
    {
        foreach (int c in openCells)
        {
            var d = Centre(c) - at; d.y = 0f;
            if (d.sqrMagnitude < radius * radius) extra[c] += cost;
        }
    }

    /// <summary>A gap you have to pass through: walls close by on two opposite sides.</summary>
    public bool Narrow(Vector3 p)
    {
        bool Shut(float x, float z) => !open[CellAt(p + new Vector3(x, 0, z) * 1.7f)];
        return (Shut(1, 0) && Shut(-1, 0)) || (Shut(0, 1) && Shut(0, -1));
    }

    /// <summary>Nothing solid between two points (people don't count).</summary>
    public static bool Sight(Vector3 a, Vector3 b)
    {
        var d = b - a;
        return !Physics.Raycast(a, d, out var hit, d.magnitude) || hit.collider is CharacterController;
    }
}

/// <summary>A candle flame's restless light.</summary>
public class Gutter : MonoBehaviour
{
    public static float Dim = 1f; // lamps pale as the day comes
    Light lamp;
    float full, seed;

    void Start() { lamp = GetComponent<Light>(); full = lamp.intensity; seed = Random.value * 100f; }

    void Update() => lamp.intensity = full * Dim * (0.75f + 0.5f * Mathf.PerlinNoise(seed, Time.time * 5f));
}
