using UnityEngine;

/// <summary>
/// Chess with no turns: both players move whenever they like, one piece at a time. Take the king to win.
/// On time-out, the bigger army wins.
/// </summary>
public class SpeedChess : SpeedBoard
{
    public override string Title => "Speed Chess";
    public override Briefing Briefing => new Briefing
    {
        View = "Board",
        Goal = "Take your rival's king. There are no turns, no check and no mate.",
        TimeUp = "Bigger army wins",
        Rules = new[]
        {
            ("No turns", "Move whenever you like, one piece at a time. The pieces move as in normal chess."),
            ("Dodging", "Moves take time, and longer ones take longer. Step away before an attacker lands and it misses."),
            ("In the air", "A moving piece can't be taken."),
            ("Blocking", "Step into the path of a rook, bishop or queen and it takes that piece instead."),
            ("Next move", "Choose it early and it starts as soon as your last piece lands."),
            ("Pawns", "They become queens on the far side."),
        },
        Controls = PieceControls,
    };
    public override float TimeLimit => 120f;

    protected override Color LightSquare => new Color(0.86f, 0.81f, 0.7f);
    protected override Color DarkSquare => new Color(0.2f, 0.27f, 0.27f);
    protected override Color Frame => new Color(0.2f, 0.11f, 0.08f);

    static readonly Color Gold = new Color(1f, 0.78f, 0.3f), Candle = new Color(1f, 0.74f, 0.42f);

    ChessRules chess;
    protected override BoardRules CreateRules() => chess = new ChessRules();
    protected override BoardPiece Royal(int player) => chess.King(player);

    protected override float PieceHeight(PieceKind kind)
    {
        switch (kind)
        {
            case PieceKind.Pawn: return 0.7f;
            case PieceKind.Rook: return 0.8f;
            case PieceKind.Knight: return 0.9f;
            case PieceKind.Bishop: return 0.95f;
            case PieceKind.Queen: return 1.1f;
            default: return 1.25f;
        }
    }

    protected override void BuildScenery()
    {
        // A candle-lit hall.
        Make.Atmosphere(new Color(0.42f, 0.4f, 0.52f), new Color(0.3f, 0.26f, 0.32f), new Color(0.12f, 0.1f, 0.1f), Color.black, 0f);
        Make.Sun(transform, new Color(1f, 0.94f, 0.86f), 0.85f, new Vector3(58, -65, 0));
        foreach (var cam in GetComponentsInChildren<PostFx>()) cam.Set(0.6f, 0.85f, 0.4f, 1.1f, 0.25f);

        for (int x = -4; x <= 4; x++)
            for (int z = -3; z <= 3; z++)
                Make.Look(Make.Prim(PrimitiveType.Cube, transform, new Vector3(x * 4f, -3.1f, z * 4f), new Vector3(3.94f, 0.2f, 3.94f),
                    Make.Vary((x + z) % 2 == 0 ? new Color(0.17f, 0.15f, 0.2f) : new Color(0.1f, 0.09f, 0.13f), 0.08f), "Tile", collider: false), 0.8f);

        Make.Look(Make.Prim(PrimitiveType.Cylinder, transform, new Vector3(0, -1.7f, 0), new Vector3(3f, 1.3f, 3f), new Color(0.16f, 0.09f, 0.07f), "Pedestal", collider: false), 0.5f);
        Make.Look(Make.Prim(PrimitiveType.Cube, transform, new Vector3(0, -0.5f, 0), new Vector3(9.8f, 0.24f, 9.8f), new Color(0.13f, 0.07f, 0.06f), "Table", collider: false), 0.6f);
        for (int p = 0; p < 2; p++) // a carpet to each throne
            Make.Prim(PrimitiveType.Cube, transform, new Vector3(0, -2.98f, p == 0 ? -10f : 10f), new Vector3(5f, 0.04f, 12f), Make.Shade(Make.PlayerColors[p], 0.45f), "Carpet", collider: false);

        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                var at = new Vector3(sx * 7.6f, 0, sz * 4.6f);
                Make.Look(Make.Prim(PrimitiveType.Cylinder, transform, at + Vector3.up * -2.9f, new Vector3(1f, 0.08f, 1f), Gold, "StandFoot", collider: false), 0.7f, 0.6f);
                Make.Look(Make.Prim(PrimitiveType.Cylinder, transform, at + Vector3.up * -1.9f, new Vector3(0.16f, 1f, 0.16f), Gold, "Stand", collider: false), 0.7f, 0.6f);
                Make.Look(Make.Prim(PrimitiveType.Cylinder, transform, at + Vector3.up * -0.9f, new Vector3(1.1f, 0.05f, 1.1f), Gold, "Dish", collider: false), 0.7f, 0.6f);
                for (int i = 0; i < 3; i++)
                {
                    var c = at + Quaternion.Euler(0, i * 120f + 30f, 0) * new Vector3(0, 0, 0.3f);
                    float h = 0.22f + 0.1f * i;
                    Make.Prim(PrimitiveType.Cylinder, transform, c + Vector3.up * (h - 0.85f), new Vector3(0.18f, h, 0.18f), new Color(0.95f, 0.9f, 0.78f), "Candle", collider: false);
                    Make.Glow(PrimitiveType.Sphere, transform, c + Vector3.up * (h * 2f - 0.73f), new Vector3(0.13f, 0.24f, 0.13f), Candle, "Flame");
                }
                Make.Glow(PrimitiveType.Sphere, transform, at + Vector3.up * -0.1f, Vector3.one * 1.8f, UI.Alpha(Candle, 0.1f), "Halo");
                Make.Lamp(transform, at + Vector3.up * 1.2f, Candle, 11f, 1.1f);
            }

        var dust = new GameObject("Dust").AddComponent<MoteEmitter>();
        dust.transform.SetParent(transform, false);
        dust.transform.localPosition = new Vector3(0, 1f, 0);
        dust.Area = new Vector3(20f, 4f, 14f);
        dust.Size = Vector3.one * 0.035f;
        dust.Color = new Color(1f, 0.85f, 0.6f, 0.6f);
        dust.Wind = new Vector3(0.1f, 0.12f, 0.05f);
        dust.PerSecond = 4f;
    }

    protected override void BuildPiece(PieceKind kind, Transform root, Color c)
    {
        var dark = Make.Shade(c, 0.45f);
        var pale = Color.Lerp(c, Color.white, 0.25f);

        // Every piece stands on the same turned foot.
        bool small = kind == PieceKind.Pawn;
        Part(PrimitiveType.Cylinder, root, 0, 0.05f, 0, small ? 0.54f : 0.68f, 0.05f, dark);
        Part(PrimitiveType.Cylinder, root, 0, 0.13f, 0, small ? 0.42f : 0.54f, 0.04f, c);

        switch (kind)
        {
            case PieceKind.Pawn:
                Part(PrimitiveType.Cylinder, root, 0, 0.28f, 0, 0.24f, 0.13f, c);
                Part(PrimitiveType.Sphere, root, 0, 0.52f, 0, 0.36f, 0.36f, pale);
                break;

            case PieceKind.Rook:
                Part(PrimitiveType.Cylinder, root, 0, 0.36f, 0, 0.42f, 0.2f, c);
                Part(PrimitiveType.Cylinder, root, 0, 0.6f, 0, 0.56f, 0.07f, c);
                Part(PrimitiveType.Cylinder, root, 0, 0.675f, 0, 0.36f, 0.006f, dark);
                for (int i = 0; i < 4; i++)
                {
                    var at = Quaternion.Euler(0, i * 90f + 45f, 0) * new Vector3(0, 0.73f, 0.21f);
                    Make.Look(Make.Prim(PrimitiveType.Cube, root, at, new Vector3(0.2f, 0.14f, 0.12f), pale, "Battlement", collider: false), 0.55f).transform.localRotation = Quaternion.Euler(0, i * 90f + 45f, 0);
                }
                break;

            case PieceKind.Knight:
                Tilted(PrimitiveType.Cube, root, new Vector3(0, 0.4f, -0.04f), new Vector3(0.24f, 0.5f, 0.32f), -14f, c); // neck
                Tilted(PrimitiveType.Cube, root, new Vector3(0, 0.7f, 0.13f), new Vector3(0.24f, 0.24f, 0.54f), 24f, pale); // head
                Tilted(PrimitiveType.Cube, root, new Vector3(0, 0.55f, -0.2f), new Vector3(0.1f, 0.62f, 0.14f), -14f, dark); // mane
                for (int s = -1; s <= 1; s += 2)
                {
                    Tilted(PrimitiveType.Cube, root, new Vector3(s * 0.08f, 0.89f, -0.03f), new Vector3(0.06f, 0.16f, 0.08f), -10f, dark); // ears
                    Part(PrimitiveType.Sphere, root, s * 0.12f, 0.76f, 0.14f, 0.07f, 0.07f, new Color(0.05f, 0.05f, 0.08f)); // eyes
                }
                break;

            case PieceKind.Bishop:
                Part(PrimitiveType.Cylinder, root, 0, 0.34f, 0, 0.26f, 0.2f, c);
                Part(PrimitiveType.Cylinder, root, 0, 0.53f, 0, 0.42f, 0.025f, dark);
                Part(PrimitiveType.Sphere, root, 0, 0.71f, 0, 0.36f, 0.44f, pale);
                Tilted(PrimitiveType.Cube, root, new Vector3(0, 0.83f, 0.09f), new Vector3(0.3f, 0.03f, 0.14f), 35f, dark); // the slit
                Part(PrimitiveType.Sphere, root, 0, 0.94f, 0, 0.13f, 0.13f, dark);
                break;

            case PieceKind.Queen:
                Part(PrimitiveType.Cylinder, root, 0, 0.42f, 0, 0.3f, 0.28f, c);
                Part(PrimitiveType.Cylinder, root, 0, 0.7f, 0, 0.46f, 0.03f, dark);
                Part(PrimitiveType.Sphere, root, 0, 0.82f, 0, 0.42f, 0.34f, pale);
                for (int i = 0; i < 6; i++)
                {
                    var at = Quaternion.Euler(0, i * 60f, 0) * new Vector3(0, 0, 0.2f);
                    Part(PrimitiveType.Sphere, root, at.x, 0.97f, at.z, 0.12f, 0.14f, Gold);
                }
                Part(PrimitiveType.Sphere, root, 0, 1.04f, 0, 0.15f, 0.15f, Gold);
                break;

            case PieceKind.King:
                Part(PrimitiveType.Cylinder, root, 0, 0.44f, 0, 0.34f, 0.3f, c);
                Part(PrimitiveType.Cylinder, root, 0, 0.74f, 0, 0.5f, 0.03f, dark);
                Part(PrimitiveType.Cylinder, root, 0, 0.85f, 0, 0.4f, 0.09f, pale);
                Part(PrimitiveType.Cylinder, root, 0, 0.95f, 0, 0.5f, 0.02f, dark);
                // The cross lies flat on the crown as well as standing up, so it reads from above.
                Tilted(PrimitiveType.Cube, root, new Vector3(0, 1f, 0), new Vector3(0.13f, 0.08f, 0.46f), 0f, Gold);
                Tilted(PrimitiveType.Cube, root, new Vector3(0, 1f, 0), new Vector3(0.46f, 0.08f, 0.13f), 0f, Gold);
                Tilted(PrimitiveType.Cube, root, new Vector3(0, 1.12f, 0), new Vector3(0.13f, 0.26f, 0.13f), 0f, Gold);
                break;
        }
    }

    /// <summary>A round part: `half` is half the height for cylinders and the full height for spheres (Unity's own scale).</summary>
    static void Part(PrimitiveType type, Transform root, float x, float y, float z, float width, float half, Color color) =>
        Make.Look(Make.Prim(type, root, new Vector3(x, y, z), new Vector3(width, half, width), color, "Part", collider: false), 0.55f);

    static void Tilted(PrimitiveType type, Transform root, Vector3 at, Vector3 size, float pitch, Color color) =>
        Make.Look(Make.Prim(type, root, at, size, color, "Part", collider: false), 0.55f).transform.localRotation = Quaternion.Euler(pitch, 0, 0);
}
