using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The tournament ground between the two castles in Archery Duel: a sand field with a tilt barrier down
/// the middle, stands full of people on both sides, and hills all around. The castles stand at -X and +X.
/// </summary>
public class ArcheryArena : MonoBehaviour
{
    public static readonly Color Haze = new Color(0.8f, 0.86f, 0.9f);
    const float StandZ = 17f, StandHalf = 16.5f, TierDepth = 2f, TierRise = 1.05f;
    const int Tiers = 4;

    static readonly Color Wood = new Color(0.5f, 0.35f, 0.22f), Grass = new Color(0.36f, 0.5f, 0.2f), Sand = new Color(0.82f, 0.7f, 0.48f), Cream = new Color(0.94f, 0.9f, 0.8f);

    class Fan { public Transform Body; public Vector3 Seat; public float Phase, Jump; }

    readonly List<Fan> fans = new List<Fan>();
    readonly List<Transform> clouds = new List<Transform>();
    float cheer, cheerFull = 1f;

    /// <summary>`edge` is how far from the middle each castle's wall stands.</summary>
    public void Build(float edge)
    {
        BuildSky();
        BuildLand();
        BuildField(edge);
        for (int s = -1; s <= 1; s += 2) BuildStand(s);
    }

    /// <summary>The crowd jumps up and down and shouts.</summary>
    public void Cheer(float seconds, float volume)
    {
        if (seconds > cheer) cheer = cheerFull = seconds;
        Sfx.Play(Sound.Cheer, volume);
    }

    GameObject Block(Vector3 pos, Vector3 size, Color c, string name, bool collider = true) =>
        Make.Look(Make.Prim(PrimitiveType.Cube, transform, pos, size, c, name, collider), 0.05f);

    // ---------------------------------------------------------------- surroundings

    /// <summary>A high blue ceiling that fades into the haze with distance gives a smooth sky with no seams.</summary>
    void BuildSky()
    {
        Make.NoShadow(Make.Look(Make.Prim(PrimitiveType.Cube, transform, new Vector3(0, 190f, 0), new Vector3(1900f, 1f, 1900f), new Color(0.3f, 0.62f, 1f), "Sky", false), 0f));
        for (int i = 0; i < 9; i++)
        {
            float a = (i + Random.Range(-0.3f, 0.3f)) * Mathf.PI / 4.5f, d = Random.Range(200f, 300f), size = Random.Range(22f, 38f);
            var cloud = new GameObject("Cloud").transform;
            cloud.SetParent(transform, false);
            cloud.localPosition = new Vector3(Mathf.Cos(a) * d, Random.Range(55f, 110f), Mathf.Sin(a) * d);
            cloud.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Cos(a), 0, -Mathf.Sin(a)));
            for (int k = 0; k < 6; k++) // heaps side by side, tallest near the middle
            {
                float x = (k - 2.5f) / 2.5f, s = size * (1f - 0.5f * x * x) * Random.Range(0.7f, 1f);
                Far(PrimitiveType.Sphere, cloud, new Vector3(x * size, s * 0.25f, Random.Range(-0.3f, 0.3f) * size), new Vector3(s * 1.3f, s * 0.5f, s), new Color(0.95f, 0.93f, 0.9f));
            }
            clouds.Add(cloud);
        }
    }

    static GameObject Far(PrimitiveType type, Transform parent, Vector3 pos, Vector3 size, Color c) =>
        Make.NoShadow(Make.Look(Make.Prim(type, parent, pos, size, c, "Far", false), 0f));

    void BuildLand()
    {
        Make.Look(Make.Prim(PrimitiveType.Cube, transform, new Vector3(0, -0.55f, 0), new Vector3(1900f, 1f, 1900f), Grass, "Grass"), 0f);
        for (int i = 0; i < 16; i++)
        {
            float a = (i + Random.Range(-0.3f, 0.3f)) * Mathf.PI / 8f, d = Random.Range(150f, 230f), s = Random.Range(70f, 120f);
            Far(PrimitiveType.Sphere, transform, new Vector3(Mathf.Cos(a) * d, -4f, Mathf.Sin(a) * d), new Vector3(s, Random.Range(26f, 60f), s), Make.Vary(Grass, 0.15f));
        }
        for (int i = 0; i < 26; i++) // trees beyond the stands and the castles
        {
            float a = (i + Random.Range(-0.35f, 0.35f)) * Mathf.PI / 13f, d = Random.Range(52f, 85f), h = Random.Range(6f, 11f);
            var at = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
            Far(PrimitiveType.Cylinder, transform, at + Vector3.up * h * 0.25f, new Vector3(0.7f, h * 0.25f, 0.7f), Make.Shade(Wood, 0.7f));
            Far(PrimitiveType.Sphere, transform, at + Vector3.up * h * 0.7f, new Vector3(h * 0.6f, h * 0.75f, h * 0.6f), Make.Vary(new Color(0.24f, 0.4f, 0.16f), 0.2f));
        }
    }

    // ---------------------------------------------------------------- field

    void BuildField(float edge)
    {
        Block(new Vector3(0, -0.05f, 0), new Vector3(edge * 2f, 0.1f, StandZ * 2f), Sand, "Sand");
        for (int s = -1; s <= 1; s += 2)
        {
            // A moat in front of each castle, with the drawbridge down.
            Make.Look(Block(new Vector3(s * (edge - 2f), 0.02f, 0), new Vector3(3f, 0.06f, StandZ * 2f), new Color(0.2f, 0.42f, 0.5f), "Moat"), 0.92f, 0.1f);
            for (int k = -1; k <= 1; k += 2) Block(new Vector3(s * (edge - 2f + k * 1.6f), 0.08f, 0), new Vector3(0.3f, 0.2f, StandZ * 2f), new Color(0.55f, 0.52f, 0.48f), "Kerb");
            for (int i = 0; i < 7; i++) Block(new Vector3(s * (edge - 1.9f), 0.2f, (i - 3) * 0.48f), new Vector3(4f, 0.12f, 0.44f), Make.Vary(Wood, 0.15f), "Plank");
        }
        // The tilt: jousters ride down either side of it.
        const int panels = 12;
        for (int i = 0; i < panels; i++)
        {
            float z = (i - (panels - 1) / 2f) * 2f;
            Block(new Vector3(0, 0.65f, z), new Vector3(0.1f, 0.9f, 2f), i % 2 == 0 ? Cream : i % 4 == 1 ? Make.PlayerColors[0] : Make.PlayerColors[1], "Tilt");
        }
        Block(new Vector3(0, 1.14f, 0), new Vector3(0.2f, 0.1f, panels * 2f + 0.2f), Wood, "Rail");
        // Lances and helmets left by the last jousters.
        for (int s = -1; s <= 1; s += 2)
        {
            Block(new Vector3(s * 9f, 0.5f, s * 13f), new Vector3(3.4f, 0.1f, 0.1f), Wood, "Rack");
            for (int i = 0; i < 5; i++)
                Block(new Vector3(s * 9f - 1.4f + i * 0.7f, 1.5f, s * 13f), new Vector3(0.08f, 3f, 0.08f), i % 2 == 0 ? Cream : Make.PlayerColors[s < 0 ? 0 : 1], "Lance", false)
                    .transform.localRotation = Quaternion.Euler(s * 10f, 0, 0);
        }
    }

    // ---------------------------------------------------------------- crowd

    void BuildStand(int s)
    {
        for (int t = 0; t < Tiers; t++)
            Block(new Vector3(0, (1f + t * TierRise) / 2f, s * (StandZ + 0.6f + (t + 0.5f) * TierDepth)), new Vector3(StandHalf * 2f, 1f + t * TierRise, TierDepth), Make.Shade(Wood, t % 2 == 0 ? 1f : 0.88f), "Tier");
        float back = StandZ + 0.6f + Tiers * TierDepth, roof = 1f + Tiers * TierRise + 3.2f;

        // Fence with a row of painted shields.
        Block(new Vector3(0, 0.75f, s * StandZ), new Vector3(StandHalf * 2f, 1.5f, 0.2f), Make.Shade(Wood, 0.75f), "Fence");
        for (int i = 0; i < 9; i++)
        {
            var c = i % 3 == 0 ? Make.PlayerColors[0] : i % 3 == 1 ? Cream : Make.PlayerColors[1];
            var shield = Make.Look(Make.Prim(PrimitiveType.Cylinder, transform, new Vector3((i - 4) * 3.6f, 0.85f, s * (StandZ - 0.14f)), new Vector3(1.05f, 0.05f, 1.05f), c, "Shield", false), 0.3f);
            shield.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var boss = Make.Look(Make.Prim(PrimitiveType.Sphere, transform, new Vector3((i - 4) * 3.6f, 0.85f, s * (StandZ - 0.2f)), new Vector3(0.36f, 0.36f, 0.2f), new Color(0.9f, 0.72f, 0.3f), "Boss", false), 0.6f, 0.5f);
            Make.NoShadow(boss);
        }

        // Striped awning.
        for (int i = 0; i < 11; i++)
        {
            float w = StandHalf * 2f / 11f, x = -StandHalf + (i + 0.5f) * w;
            var strip = Block(new Vector3(x, roof, s * (back - 3.9f)), new Vector3(w, 0.1f, 8.4f), i % 2 == 0 ? Cream : new Color(0.72f, 0.2f, 0.2f), "Awning");
            strip.transform.localRotation = Quaternion.Euler(s * -9f, 0, 0);
        }
        for (int i = 0; i < 4; i++)
            for (int k = 0; k < 2; k++)
                Block(new Vector3(-StandHalf + 0.2f + i * (StandHalf * 2f - 0.4f) / 3f, k == 0 ? (roof + 0.6f) / 2f : (roof - 0.6f) / 2f, s * (k == 0 ? StandZ + 0.5f : back - 0.1f)), new Vector3(0.2f, k == 0 ? roof + 0.6f : roof - 0.6f, 0.2f), Wood, "Post");
        Block(new Vector3(0, roof / 2f, s * (back + 0.1f)), new Vector3(StandHalf * 2f, roof, 0.2f), Make.Shade(Wood, 0.6f), "Back");

        // People, leaning towards the side they stand on.
        for (int t = 0; t < Tiers; t++)
            for (int i = 0; i < 14; i++)
            {
                if (Random.value < 0.12f) continue;
                float x = -StandHalf + 1.3f + i * 2.3f + Random.Range(-0.5f, 0.5f);
                var seat = new Vector3(x, 1f + t * TierRise, s * (StandZ + 0.6f + (t + 0.5f) * TierDepth + Random.Range(-0.3f, 0.3f)));
                var body = new GameObject("Fan").transform;
                body.SetParent(transform, false);
                body.localPosition = seat;
                var side = Make.PlayerColors[x < 0f ? 0 : 1];
                var cloth = Random.value < 0.45f ? Make.Vary(side, 0.2f) : Color.HSVToRGB(Random.value, 0.35f, Random.Range(0.4f, 0.75f));
                float h = Random.Range(0.85f, 1.1f);
                Make.NoShadow(Make.Look(Make.Prim(PrimitiveType.Capsule, body, new Vector3(0, 0.6f * h, 0), new Vector3(0.62f, 0.62f * h, 0.5f), cloth, "Body", false), 0.05f));
                Make.NoShadow(Make.Look(Make.Prim(PrimitiveType.Sphere, body, new Vector3(0, 1.36f * h, 0), Vector3.one * 0.38f, Make.Vary(new Color(0.8f, 0.62f, 0.48f), 0.2f), "Head", false), 0.1f));
                fans.Add(new Fan { Body = body, Seat = seat, Phase = Random.value * 10f, Jump = Random.Range(0.15f, 0.5f) });
            }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        foreach (var c in clouds) c.localPosition += new Vector3(0.5f * dt, 0, 0); // barely drifting

        if (cheer <= 0f) return;
        cheer = Mathf.Max(0f, cheer - dt);
        float height = Mathf.Clamp01(cheer / Mathf.Min(1f, cheerFull));
        foreach (var f in fans)
            f.Body.localPosition = f.Seat + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 8f + f.Phase)) * f.Jump * height;
    }
}
