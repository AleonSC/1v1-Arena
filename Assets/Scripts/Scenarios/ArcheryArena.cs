using UnityEngine;

/// <summary>
/// The tournament ground between the two castles in Archery Duel: a sand field with a tilt barrier down
/// the middle and stands full of people on both sides. The castles stand at -X and +X. This is what stops
/// arrows and people; ArcheryArt.World is what it looks like.
/// </summary>
public class ArcheryArena : MonoBehaviour
{
    public static readonly Color Haze = new Color(0.76f, 0.85f, 0.94f);
    const float StandZ = 17f, StandHalf = 16.5f, TierDepth = 2f, TierRise = 1.05f;
    const int Tiers = 4;

    ArtModel world;
    float cheer, cheerFull = 1f;

    /// <summary>`edge` is how far from the middle each castle's wall stands.</summary>
    public void Build(float edge)
    {
        world = ArtModel.Add(transform, Art.ArcheryWorld);
        Block(new Vector3(0, -0.55f, 0), new Vector3(1900f, 1f, 1900f), "Grass");
        BuildField(edge);
        for (int s = -1; s <= 1; s += 2) BuildStand(s);
    }

    /// <summary>The crowd jumps up and down and shouts.</summary>
    public void Cheer(float seconds, float volume)
    {
        if (seconds > cheer) cheer = cheerFull = seconds;
        Sfx.Play(Sound.Cheer, volume);
    }

    GameObject Block(Vector3 pos, Vector3 size, string name) => Make.Solid(PrimitiveType.Cube, transform, pos, size, name);

    void BuildField(float edge)
    {
        Block(new Vector3(0, -0.05f, 0), new Vector3(edge * 2f, 0.1f, StandZ * 2f), "Sand");
        for (int s = -1; s <= 1; s += 2)
        {
            // A moat in front of each castle, with the drawbridge down.
            Block(new Vector3(s * (edge - 2f), 0.02f, 0), new Vector3(3f, 0.06f, StandZ * 2f), "Moat");
            for (int k = -1; k <= 1; k += 2) Block(new Vector3(s * (edge - 2f + k * 1.6f), 0.08f, 0), new Vector3(0.3f, 0.2f, StandZ * 2f), "Kerb");
            for (int i = 0; i < 7; i++) Block(new Vector3(s * (edge - 1.9f), 0.2f, (i - 3) * 0.48f), new Vector3(4f, 0.12f, 0.44f), "Plank");
        }
        // The tilt: jousters ride down either side of it.
        const int panels = 12;
        for (int i = 0; i < panels; i++) Block(new Vector3(0, 0.65f, (i - (panels - 1) / 2f) * 2f), new Vector3(0.1f, 0.9f, 2f), "Tilt");
        Block(new Vector3(0, 1.14f, 0), new Vector3(0.2f, 0.1f, panels * 2f + 0.2f), "Rail");
        for (int s = -1; s <= 1; s += 2) Block(new Vector3(s * 9f, 0.5f, s * 13f), new Vector3(3.4f, 0.1f, 0.1f), "Rack");
    }

    void BuildStand(int s)
    {
        for (int t = 0; t < Tiers; t++)
            Block(new Vector3(0, (1f + t * TierRise) / 2f, s * (StandZ + 0.6f + (t + 0.5f) * TierDepth)), new Vector3(StandHalf * 2f, 1f + t * TierRise, TierDepth), "Tier");
        float back = StandZ + 0.6f + Tiers * TierDepth, roof = 1f + Tiers * TierRise + 3.2f;
        Block(new Vector3(0, 0.75f, s * StandZ), new Vector3(StandHalf * 2f, 1.5f, 0.2f), "Fence");
        for (int i = 0; i < 11; i++)
        {
            float w = StandHalf * 2f / 11f, x = -StandHalf + (i + 0.5f) * w;
            Block(new Vector3(x, roof, s * (back - 3.9f)), new Vector3(w, 0.1f, 8.4f), "Awning").transform.localRotation = Quaternion.Euler(s * -9f, 0, 0);
        }
        for (int i = 0; i < 4; i++)
            for (int k = 0; k < 2; k++)
                Block(new Vector3(-StandHalf + 0.2f + i * (StandHalf * 2f - 0.4f) / 3f, k == 0 ? (roof + 0.6f) / 2f : (roof - 0.6f) / 2f, s * (k == 0 ? StandZ + 0.5f : back - 0.1f)), new Vector3(0.2f, k == 0 ? roof + 0.6f : roof - 0.6f, 0.2f), "Post");
        Block(new Vector3(0, roof / 2f, s * (back + 0.1f)), new Vector3(StandHalf * 2f, roof, 0.2f), "Back");
    }

    void Update()
    {
        if (cheer <= 0f) return;
        cheer = Mathf.Max(0f, cheer - Time.deltaTime);
        world.Live = Mathf.Clamp01(cheer / Mathf.Min(1f, cheerFull));
    }
}
