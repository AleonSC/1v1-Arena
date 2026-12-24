using UnityEngine;

/// <summary>
/// Checkers with no turns: both players move whenever they like, one piece at a time. Take every enemy piece
/// to win. On time-out, the bigger army wins (kings count double).
/// </summary>
public class SpeedCheckers : SpeedBoard
{
    public override string Title => "Speed Checkers";
    public override Briefing Briefing => new Briefing
    {
        View = "Board",
        Goal = "Take every one of your rival's pieces. There are no turns.",
        TimeUp = "Bigger army wins, kings count double",
        Rules = new[]
        {
            ("No turns", "Move whenever you like, one piece at a time."),
            ("Jumping", "Jump over a piece to take it. You never have to, and you can jump again right after."),
            ("Dodging", "Moves take time. Step away before an attacker lands and it misses."),
            ("In the air", "A moving piece can't be taken."),
            ("Kings", "Reach the far side and your piece can move backwards too."),
            ("Next move", "Choose it early and it starts as soon as your last piece lands."),
        },
        Controls = PieceControls,
    };
    public override float TimeLimit => 90f;

    protected override Color LightSquare => new Color(0.9f, 0.8f, 0.6f);
    protected override Color DarkSquare => new Color(0.33f, 0.2f, 0.13f);
    protected override Color Frame => new Color(0.42f, 0.25f, 0.14f);

    static readonly Color Gold = new Color(1f, 0.78f, 0.3f);

    protected override BoardRules CreateRules() => new CheckersRules();
    protected override int StartSquare => BoardRules.At(4, 2);

    protected override void BuildScenery()
    {
        // A sunny picnic table.
        Make.Atmosphere(new Color(0.62f, 0.72f, 0.86f), new Color(0.52f, 0.54f, 0.48f), new Color(0.22f, 0.26f, 0.16f), Color.black, 0f);
        Make.Sun(transform, new Color(1f, 0.95f, 0.84f), 1f, new Vector3(54, -60, 0));
        foreach (var cam in GetComponentsInChildren<PostFx>()) cam.Set(0.35f, 0.92f, 0.32f, 1.12f, 0.2f);

        Make.Look(Make.Prim(PrimitiveType.Cube, transform, new Vector3(0, -3.1f, 0), new Vector3(50f, 0.2f, 40f), new Color(0.24f, 0.42f, 0.17f), "Grass", collider: false), 0.05f);
        for (int i = 0; i < 46; i++)
        {
            var at = new Vector3(Random.Range(-15f, 15f), -2.98f, Random.Range(-12f, 12f));
            if (i % 2 == 0) Make.Prim(PrimitiveType.Cylinder, transform, at, new Vector3(Random.Range(1f, 2.6f), 0.01f, Random.Range(0.8f, 2f)), Make.Vary(new Color(0.28f, 0.5f, 0.2f), 0.15f), "Clover", collider: false);
            else Make.Prim(PrimitiveType.Sphere, transform, at + Vector3.up * 0.1f, Vector3.one * Random.Range(0.14f, 0.24f), i % 3 == 0 ? new Color(1f, 0.85f, 0.35f) : new Color(0.96f, 0.95f, 0.98f), "Flower", collider: false);
        }

        // Planks and a gingham cloth.
        for (int i = 0; i < 7; i++)
            Make.Look(Make.Prim(PrimitiveType.Cube, transform, new Vector3(0, -0.75f, (i - 3) * 1.75f), new Vector3(16f, 0.3f, 1.68f), Make.Vary(new Color(0.55f, 0.38f, 0.24f), 0.1f), "Plank", collider: false), 0.2f);
        for (int x = -3; x <= 3; x++)
            for (int z = -3; z <= 3; z++)
            {
                if (Mathf.Abs(x) < 3 && Mathf.Abs(z) < 3) continue; // hidden under the board
                var check = (x + z) % 2 == 0 ? new Color(0.94f, 0.93f, 0.9f) : new Color(0.45f, 0.68f, 0.55f);
                Make.Prim(PrimitiveType.Cube, transform, new Vector3(x * 1.6f, -0.57f, z * 1.6f), new Vector3(1.6f, 0.06f, 1.6f), check, "Cloth", collider: false);
            }

        for (int s = -1; s <= 1; s += 2)
        {
            // Lemonade by one elbow, cookies by the other, the same from both seats.
            var glass = new Vector3(s * 6.7f, -0.6f, s * -2.6f);
            Make.Look(Make.Prim(PrimitiveType.Cylinder, transform, glass + Vector3.up * 0.55f, new Vector3(0.8f, 0.55f, 0.8f), new Color(1f, 0.87f, 0.4f), "Lemonade", collider: false), 0.9f);
            Make.Prim(PrimitiveType.Cylinder, transform, glass + new Vector3(0.12f, 0.95f, 0), new Vector3(0.08f, 0.6f, 0.08f), new Color(0.95f, 0.4f, 0.4f), "Straw", collider: false).transform.localRotation = Quaternion.Euler(0, 0, -14f);
            Make.Prim(PrimitiveType.Cube, transform, glass + new Vector3(-0.15f, 1.1f, 0.1f), Vector3.one * 0.22f, new Color(0.9f, 0.97f, 1f), "Ice", collider: false).transform.localRotation = Quaternion.Euler(20f, 30f, 10f);

            var plate = new Vector3(s * 6.7f, -0.56f, s * 2.4f);
            Make.Look(Make.Prim(PrimitiveType.Cylinder, transform, plate, new Vector3(1.9f, 0.05f, 1.9f), new Color(0.93f, 0.94f, 0.97f), "Plate", collider: false), 0.8f);
            for (int i = 0; i < 4; i++)
            {
                var at = plate + Quaternion.Euler(0, i * 95f, 0) * new Vector3(0, 0.1f + i * 0.03f, 0.42f);
                Make.Prim(PrimitiveType.Cylinder, transform, at, new Vector3(0.66f, 0.06f, 0.66f), Make.Vary(new Color(0.78f, 0.54f, 0.3f), 0.1f), "Cookie", collider: false);
                for (int k = 0; k < 3; k++)
                    Make.Prim(PrimitiveType.Sphere, transform, at + Quaternion.Euler(0, k * 120f + i * 40f, 0) * new Vector3(0, 0.06f, 0.17f), Vector3.one * 0.1f, new Color(0.25f, 0.14f, 0.09f), "Chip", collider: false);
            }
        }

        var seeds = new GameObject("Seeds").AddComponent<MoteEmitter>();
        seeds.transform.SetParent(transform, false);
        seeds.transform.localPosition = new Vector3(-2f, 2f, 0);
        seeds.Area = new Vector3(20f, 3f, 14f);
        seeds.Size = Vector3.one * 0.05f;
        seeds.Color = new Color(1f, 1f, 0.95f, 0.8f);
        seeds.Wind = new Vector3(0.7f, -0.1f, 0.2f);
        seeds.PerSecond = 3f;
    }

    protected override void BuildPiece(PieceKind kind, Transform root, Color c)
    {
        var dark = Make.Shade(c, 0.5f);
        var pale = Color.Lerp(c, Color.white, 0.22f);
        Disc(root, 0.07f, 0.8f, 0.07f, c);
        Disc(root, 0.145f, 0.62f, 0.008f, dark);
        Disc(root, 0.15f, 0.5f, 0.012f, pale);
        if (kind != PieceKind.Crowned) return;

        Disc(root, 0.23f, 0.76f, 0.07f, c);
        Disc(root, 0.32f, 0.44f, 0.05f, Gold);
        for (int i = 0; i < 5; i++)
        {
            var at = Quaternion.Euler(0, i * 72f, 0) * new Vector3(0, 0.42f, 0.18f);
            Make.Look(Make.Prim(PrimitiveType.Sphere, root, at, new Vector3(0.12f, 0.2f, 0.12f), Gold, "Point", collider: false), 0.7f);
        }
    }

    protected override float PieceHeight(PieceKind kind) => kind == PieceKind.Crowned ? 0.5f : 0.2f;

    static void Disc(Transform root, float y, float width, float half, Color color) =>
        Make.Look(Make.Prim(PrimitiveType.Cylinder, root, new Vector3(0, y, 0), new Vector3(width, half, width), color, "Disc", collider: false), 0.55f);
}
