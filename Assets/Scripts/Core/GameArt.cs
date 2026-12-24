using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The menu's little animated picture and one-line summary for each game, drawn with the UI kit (no art files).
/// To add one: write a Picture method and list it in `All`. Games without one get a plain red-vs-blue picture.
///
/// Pictures are laid out on a 300 x 240 canvas with (0, 0) in the middle and y pointing down. The canvas always
/// fits inside the tile, but the tile may show more around it, so let skies and floors run past the edges.
/// </summary>
public static class GameArt
{
    public const float Width = 300f, Height = 240f;

    delegate void Picture(Canvas c, float t);

    class Entry
    {
        public string Tagline;
        public Picture Draw;
        /// <summary>Where the animation starts: picks a good-looking still for tiles that aren't playing.</summary>
        public float Start;
    }

    static readonly Dictionary<Type, Entry> All = new Dictionary<Type, Entry>
    {
        { typeof(ZombieSurvival), new Entry { Tagline = "Outlive your rival", Draw = Zombies, Start = 1.5f } },
        { typeof(CrownClimb), new Entry { Tagline = "Grab the crown and hold it", Draw = Tower, Start = 1f } },
        { typeof(SumoRing), new Entry { Tagline = "Shove them off the ring", Draw = Sumo, Start = 0.12f } },
        { typeof(SpeedChess), new Entry { Tagline = "No turns. Take the king", Draw = Chess, Start = 0.62f } },
        { typeof(SpeedCheckers), new Entry { Tagline = "No turns. Take every piece", Draw = Checkers, Start = 0.75f } },
        { typeof(SniperShowdown), new Entry { Tagline = "Ten bullets each", Draw = Snipers, Start = 1.6f } },
        { typeof(SprayRush), new Entry { Tagline = "Paint over everything", Draw = Sprayers, Start = 2.3f } },
        { typeof(ArcheryDuel), new Entry { Tagline = "Draw, aim high, let go", Draw = Archers, Start = 0.75f } },
        { typeof(ApexRush), new Entry { Tagline = "Neon, rockets, no manners", Draw = Racers, Start = 0.4f } },
        { typeof(SquareUp), new Entry { Tagline = "One round to a knockout", Draw = Fighters, Start = 0.33f } },
        { typeof(UntilSunrise), new Entry { Tagline = "Hide from the monster", Draw = Night, Start = 1.2f } },
        { typeof(Heist), new Entry { Tagline = "Rob the museum, or guard it", Draw = Robbery, Start = 0.75f } },
    };

    static readonly Entry Plain = new Entry { Tagline = "Red against blue", Draw = Duel };

    static Entry Find(Type game) => All.TryGetValue(game, out var e) ? e : Plain;

    public static string Tagline(Type game) => Find(game).Tagline;

    /// <summary>Draw a game's picture into `r`; t = seconds it has been playing.</summary>
    public static void Draw(Type game, Rect r, float t)
    {
        if (Event.current.type != EventType.Repaint) return;
        var e = Find(game);
        GUI.BeginClip(r); // coordinates inside start at its corner
        e.Draw(new Canvas(r.width, r.height), e.Start + t);
        GUI.EndClip();
    }

    /// <summary>The "all games" picture: two dice, red against blue. `turn` counts throws; `since` = seconds since the last one.</summary>
    public static void Dice(Rect r, int turn, float since)
    {
        if (Event.current.type != EventType.Repaint) return;
        UI.Fill(r, Make.Shade(Blue, 0.34f));
        UI.Slant(new Rect(r.center.x - r.height * 0.15f, r.y, r.height * 0.3f, r.height), Make.Shade(Red, 0.42f));
        UI.Fill(new Rect(r.x, r.y, r.width / 2f - r.height * 0.15f, r.height), Make.Shade(Red, 0.42f));
        const float roll = 0.6f;
        bool rolling = since < roll;
        float size = Mathf.Min(r.height * 0.44f, r.width * 0.32f), apart = Mathf.Max(size * 0.62f, r.width * 0.2f);
        for (int i = 0; i < 2; i++)
        {
            int face = 1 + (turn * 5 + (rolling ? 1 + (int)(since * 14f) : 0) * 7 + i * 3) % 6;
            float hop = rolling ? r.height * 0.16f * Mathf.Abs(Mathf.Sin(since / roll * Mathf.PI * 2f + i * 0.5f)) * (1f - since / roll) : 0f;
            var at = new Vector2(r.center.x + (i * 2 - 1) * apart, r.center.y);
            UI.Glow(at + new Vector2(0, size * 0.5f), size * 0.75f, new Color(0, 0, 0, 0.5f));
            Die(new Rect(at.x - size / 2f, at.y - size / 2f - hop, size, size), face, Make.PlayerColors[i]);
        }
    }

    /// <summary>A die showing 1 to 6.</summary>
    static void Die(Rect r, int face, Color color)
    {
        UI.Panel(new Rect(r.x, r.y + 4, r.width, r.height), Make.Shade(color, 0.45f));
        UI.Panel(r, color);
        float step = r.width * 0.26f, dot = r.width * 0.095f;
        for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
            {
                bool on = x == 0 && y == 0 ? face % 2 == 1
                        : x == 0 ? false
                        : y == 0 ? face == 6
                        : x == y ? face >= 2 : face >= 4;
                if (on) UI.Circle(r.center + new Vector2(x, y) * step, dot, Color.white);
            }
    }

    readonly struct Canvas
    {
        public readonly Rect Area;
        readonly Vector2 mid;
        readonly float k;

        public Canvas(float width, float height)
        {
            Area = new Rect(0, 0, width, height);
            mid = Area.center;
            k = Mathf.Min(width / Width, height / Height);
        }

        Rect At(float x, float y, float w, float h) => new Rect(mid.x + (x - w / 2f) * k, mid.y + (y - h / 2f) * k, w * k, h * k);

        // x, y = the middle of the shape
        public void Box(float x, float y, float w, float h, Color c) => UI.Fill(At(x, y, w, h), c);
        public void Tri(float x, float y, float w, float h, Color c) => UI.Triangle(At(x, y, w, h), c);
        public void Dot(float x, float y, float radius, Color c) => UI.Circle(At(x, y, radius * 2f, radius * 2f), c);
        /// <summary>A thick round-ended line, as a row of dots.</summary>
        public void Limb(Vector2 a, Vector2 b, float radius, Color c)
        {
            int n = Mathf.CeilToInt(Vector2.Distance(a, b) / (radius * (radius < 4f ? 1.4f : 0.9f))); // thin lines hide the gaps
            for (int i = 0; i <= n; i++) { var p = Vector2.Lerp(a, b, n > 0 ? i / (float)n : 0f); Dot(p.x, p.y, radius, c); }
        }
        public void Glow(float x, float y, float radius, Color c) => UI.Glow(At(x, y, 0, 0).center, radius * k, c);

        public void Sky(Color c) => UI.Fill(Area, c);
        /// <summary>Everything below y.</summary>
        public void Floor(float y, Color c)
        {
            float top = At(0, y, 0, 0).y;
            UI.Fill(new Rect(0, top, Area.width, Area.height - top), c);
        }
        /// <summary>How far the visible area reaches from the middle, in canvas units.</summary>
        public Vector2 Reach => new Vector2(mid.x / k, mid.y / k);
    }

    static readonly Color Red = Make.PlayerColors[0], Blue = Make.PlayerColors[1], Ink = new Color(0.08f, 0.07f, 0.11f);
    static readonly Color Gold = new Color(1f, 0.8f, 0.2f);

    static Color Tint(Color c, float white) => Color.Lerp(c, Color.white, white);
    static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
    /// <summary>0..1 while t goes from a to b.</summary>
    static float Ramp(float a, float b, float t) => Mathf.Clamp01((t - a) / (b - a));

    static void Crown(Canvas c, float x, float y, float s)
    {
        c.Box(x, y + 7f * s, 34f * s, 11f * s, Gold);
        for (int i = -1; i <= 1; i++)
        {
            float tip = i == 0 ? 20f : 16f;
            c.Tri(x + i * 11.5f * s, y + (3f - tip / 2f) * s, 12f * s, tip * s, Gold);
            c.Dot(x + i * 11.5f * s, y + (2f - tip) * s, 2.8f * s, i == 0 ? Red : Blue);
        }
        c.Dot(x, y + 7f * s, 2.8f * s, new Color(0.3f, 1f, 0.6f));
    }

    // ---------------------------------------------------------------- the pictures

    /// <summary>Zombies shuffle in; the crosshair drops the front one again and again.</summary>
    static void Zombies(Canvas c, float t)
    {
        c.Sky(new Color(0.11f, 0.13f, 0.22f));
        var moon = new Color(0.86f, 0.9f, 1f);
        c.Glow(88, -78, 75, UI.Alpha(moon, 0.35f));
        c.Dot(88, -78, 21, moon);
        c.Dot(95, -84, 5, Make.Shade(moon, 0.86f));
        c.Dot(82, -71, 3.5f, Make.Shade(moon, 0.86f));
        var town = new Color(0.07f, 0.08f, 0.14f);
        float reach = c.Reach.x;
        for (int i = -4; i <= 4; i++)
        {
            float w = 38 + 14 * Mathf.Abs(Mathf.Sin(i * 5.1f)), h = 50 + 45 * Mathf.Abs(Mathf.Sin(i * 2.3f + 1f));
            c.Box(i * 46, 40 - h / 2f, w, h, town);
            if (i % 2 == 0) c.Box(i * 46 + 6, 48 - h, 7, 9, new Color(1f, 0.78f, 0.48f, 0.55f));
        }
        c.Floor(38, new Color(0.15f, 0.2f, 0.14f));
        c.Box(0, 41, reach * 2f, 6, new Color(0.1f, 0.14f, 0.1f));

        Zombie(c, -92, 78, 0.8f, t, 0.6f, 1f, new Color(0.55f, 0.52f, 0.45f));
        Zombie(c, 88, 86, 0.88f, t + 1.3f, 0.6f, 1f, new Color(0.35f, 0.3f, 0.45f));

        const float shot = 2.1f;
        float p = t % 3f, dead = Ramp(shot, shot + 0.35f, p), near = 0.95f + 0.3f * Ramp(0f, shot, p);
        Zombie(c, 0, 100 + dead * 26f, near, t, 1f, Ramp(0f, 0.35f, p) * (1f - dead), new Color(0.5f, 0.25f, 0.22f));

        float kick = p >= shot ? Mathf.Exp(-(p - shot) * 9f) : 0f, gap = 9 + 12 * kick, headY = 100 - 113 * near;
        if (kick > 0.3f) c.Glow(0, headY, 70, new Color(1f, 0.85f, 0.5f, kick * 0.8f));
        var hair = new Color(1, 1, 1, 0.95f);
        c.Box(-gap - 7, headY, 14, 2.6f, hair);
        c.Box(gap + 7, headY, 14, 2.6f, hair);
        c.Box(0, headY - gap - 7, 2.6f, 14, hair);
        c.Box(0, headY + gap + 7, 2.6f, 14, hair);
    }

    static void Zombie(Canvas c, float x, float foot, float s, float t, float bright, float alpha, Color shirt)
    {
        if (alpha <= 0f) return;
        Color Lit(float r, float g, float b) => new Color(r * bright, g * bright, b * bright, alpha);
        float step = Mathf.Sin(t * 4f), sway = Mathf.Sin(t * 2f) * 4f * s;
        Color skin = Lit(0.52f, 0.7f, 0.42f), pants = Lit(0.22f, 0.24f, 0.32f);
        c.Box(x - 9 * s, foot - (17 - 3 * step) * s, 13 * s, 34 * s, pants);
        c.Box(x + 9 * s, foot - (17 + 3 * step) * s, 13 * s, 34 * s, pants);
        c.Box(x + sway * 0.5f, foot - 57 * s, 38 * s, 50 * s, Lit(shirt.r, shirt.g, shirt.b));
        c.Box(x + sway * 0.5f + 6 * s, foot - 50 * s, 12 * s, 9 * s, Lit(0.4f, 0.06f, 0.06f));
        // Arms reaching for you: hands lower and bigger than the shoulders.
        for (int i = -1; i <= 1; i += 2)
        {
            float lift = Mathf.Sin(t * 3f + i) * 4f;
            c.Box(x + sway * 0.5f + i * 25 * s, foot - (64 + lift) * s, 13 * s, 32 * s, Make.Shade(skin, 0.82f));
            c.Dot(x + sway * 0.5f + i * 25 * s, foot - (48 + lift) * s, 9.5f * s, skin);
        }
        float hx = x + sway, hy = foot - 100 * s;
        c.Dot(hx, hy, 21 * s, skin);
        for (int i = -1; i <= 1; i += 2)
        {
            c.Glow(hx + i * 8 * s, hy - 2 * s, 12 * s, new Color(1f, 0.2f, 0.1f, 0.6f * alpha));
            c.Dot(hx + i * 8 * s, hy - 2 * s, 4f * s, new Color(1f, 0.3f, 0.15f, alpha));
        }
        c.Box(hx, hy + 11 * s, 16 * s, 4.5f * s, Lit(0.2f, 0.08f, 0.08f));
    }

    static readonly Vector2[] Ledges = { new Vector2(-88, 92), new Vector2(72, 54), new Vector2(-70, 14), new Vector2(14, -30) };

    /// <summary>Red and blue hop up the ledges in turn, each knocking the other off the crown.</summary>
    static void Tower(Canvas c, float t)
    {
        c.Sky(new Color(0.42f, 0.66f, 0.97f));
        c.Glow(100, -84, 80, new Color(1f, 0.95f, 0.7f, 0.7f));
        c.Dot(100, -84, 19, new Color(1f, 0.96f, 0.75f));
        for (int i = -2; i <= 2; i++) c.Tri(i * 95 + 30, 78, 190, 150 - 26 * (i & 1), new Color(0.56f, 0.7f, 0.86f));
        for (int i = 0; i < 2; i++)
        {
            float x = Mathf.Repeat(t * (6 + i * 3) + i * 190 + 60, 460) - 230, y = -62 + i * 52;
            for (int j = -1; j <= 1; j++) c.Dot(x + j * 17, y - (j == 0 ? 6 : 0), j == 0 ? 15 : 11, new Color(1, 1, 1, 0.9f));
        }
        for (int i = 0; i < Ledges.Length; i++)
        {
            bool top = i == Ledges.Length - 1;
            float w = top ? 116 : 98;
            c.Box(Ledges[i].x, Ledges[i].y + 9, w, 18, top ? new Color(0.93f, 0.9f, 0.84f) : new Color(0.55f, 0.37f, 0.23f));
            c.Box(Ledges[i].x, Ledges[i].y + 3, w, 7, top ? Gold : new Color(0.42f, 0.78f, 0.32f));
        }

        const float hop = 0.8f;
        c.Glow(14, -92, 52, new Color(1f, 0.95f, 0.5f, 0.75f));
        Crown(c, 14, -92 + 3f * Mathf.Sin(t * 3f), 1.05f);
        Climber(c, t / hop, Red);
        Climber(c, t / hop + 3f, Blue);

        // The rising lava.
        float lava = 106 - 5 * Mathf.Sin(t * 1.1f), reach = c.Reach.x;
        c.Floor(lava - 34, new Color(1f, 0.5f, 0.1f, 0.12f));
        c.Floor(lava - 16, new Color(1f, 0.45f, 0.1f, 0.22f));
        for (float x = -reach - 20; x < reach + 20; x += 22)
            c.Dot(x + Mathf.Repeat(t * 14f, 22f), lava + 9, 13, new Color(1f, 0.78f, 0.25f));
        c.Floor(lava + 4, new Color(1f, 0.42f, 0.08f));
        for (int i = -2; i <= 2; i++) c.Dot(i * 62 + 9 * Mathf.Sin(t + i), lava + 15, 5, new Color(1f, 0.7f, 0.2f));
    }

    /// <summary>Three hops up, two beats on top, then knocked off by the other one arriving.</summary>
    static void Climber(Canvas c, float beat, Color color)
    {
        int stage = (int)(beat % 6f);
        float p = beat % 1f, air = Mathf.Clamp01(p / 0.75f);
        Vector2 from = stage < 3 ? Ledges[stage] : Ledges[3], to = stage < 3 ? Ledges[stage + 1] : stage == 5 ? Ledges[0] : Ledges[3];
        bool falling = stage == 5;
        if (falling) air = Ramp(0.65f, 1f, p); // stays until the rival lands
        var at = Vector2.Lerp(from, to, air);
        if (stage < 3) at.y -= Mathf.Sin(air * Mathf.PI) * 34f;
        if (falling) { at.x = Mathf.Lerp(from.x, to.x, air); at.y = Mathf.Lerp(from.y, to.y, air * air); }

        float look = Mathf.Sign(to.x - from.x + 0.01f) * (stage == 3 || stage == 4 ? 0f : 2.5f), y = at.y - 18f;
        c.Box(at.x, y, 38, 38, Ink);
        c.Box(at.x, y, 33, 33, color);
        c.Box(at.x, y - 14, 33, 5, Tint(color, 0.35f));
        c.Box(at.x, y + 13.5f, 33, 6, Make.Shade(color, 0.6f));
        c.Box(at.x, y + 7, 35, 5, Tint(color, 0.75f));
        for (int i = -1; i <= 1; i += 2)
        {
            c.Box(at.x + i * 6.5f, y - 4, 8, 10, Color.white);
            c.Box(at.x + i * 6.5f + look, y - 3, 4, 6, Ink);
        }
    }

    /// <summary>From above: two wrestlers bounce off each other while circling the ring.</summary>
    static void Sumo(Canvas c, float t)
    {
        c.Sky(new Color(0.07f, 0.11f, 0.22f));
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 * 2 - 1) * 128, y = (i / 2 * 2 - 1) * 98;
            c.Glow(x, y, 62, new Color(1f, 0.72f, 0.38f, 0.5f + 0.08f * Mathf.Sin(t * 5f + i * 2f)));
            c.Dot(x, y, 9, new Color(1f, 0.84f, 0.58f));
        }
        c.Dot(0, 10, 112, new Color(0.03f, 0.04f, 0.1f, 0.6f));
        c.Dot(0, 0, 110, new Color(0.74f, 0.62f, 0.4f));
        for (int i = 0; i < 28; i++)
        {
            float a = i * Mathf.PI * 2f / 28f;
            c.Dot(Mathf.Cos(a) * 104, Mathf.Sin(a) * 104, 9.5f, i % 2 == 0 ? new Color(0.95f, 0.88f, 0.64f) : new Color(0.84f, 0.73f, 0.48f));
        }
        c.Dot(0, 0, 97, new Color(0.86f, 0.71f, 0.52f));
        c.Dot(0, 0, 64, new Color(0.9f, 0.77f, 0.6f));

        const float speed = 1.15f;
        float swing = Mathf.Abs(Mathf.Sin(t * speed * Mathf.PI)), turn = t * 0.45f - 0.5f;
        var dir = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
        float hit = Mathf.Exp(-(t * speed % 1f) * 7f);
        for (int p = 0; p < 2; p++)
        {
            var at = dir * (p == 0 ? -1 : 1) * (25 + 38 * swing);
            var color = Make.PlayerColors[p];
            c.Dot(at.x + 4, at.y + 7, 27, new Color(0.25f, 0.15f, 0.1f, 0.45f));
            c.Dot(at.x, at.y, 27, Make.Shade(color, 0.62f));
            c.Dot(at.x - 1, at.y - 2, 24.5f, color);
            c.Dot(at.x - 8, at.y - 11, 6, Tint(color, 0.45f));
            c.Dot(at.x, at.y, 9, Ink); // hair, seen from above
            c.Dot(at.x - dir.x * (p == 0 ? -4 : 4), at.y - dir.y * (p == 0 ? -4 : 4), 4.5f, Tint(Ink, 0.18f));
        }
        c.Glow(0, 0, 58 + 25 * (1 - hit), new Color(1f, 0.95f, 0.75f, hit));
    }

    const float Cell = 50f;

    static void Board(Canvas c, Color light, Color dark)
    {
        c.Sky(light);
        var reach = c.Reach;
        int nx = Mathf.CeilToInt(reach.x / Cell) + 1, ny = Mathf.CeilToInt(reach.y / Cell) + 1;
        for (int x = -nx; x < nx; x++)
            for (int y = -ny; y < ny; y++)
                if (((x + y) & 1) != 0) c.Box((x + 0.5f) * Cell, (y + 0.5f) * Cell, Cell, Cell, dark);
    }

    static Vector2 Square(float x, float y) => new Vector2((x + 0.5f) * Cell, (y + 0.5f) * Cell);

    /// <summary>A rook charges the king, who steps aside just in time.</summary>
    static void Chess(Canvas c, float t)
    {
        Board(c, new Color(0.87f, 0.76f, 0.6f), new Color(0.52f, 0.34f, 0.24f));
        float p = t % 4f;
        float charge = Ramp(0.35f, 0.9f, p) * (1f - Ease(Ramp(2.4f, 3.2f, p))), dodge = Ease(Ramp(0.55f, 0.85f, p)) * (1f - Ease(Ramp(2.8f, 3.4f, p)));
        Vector2 rook = Vector2.Lerp(Square(-3, 0), Square(1, 0), charge), king = Vector2.Lerp(Square(1, 0), Square(1, -2), dodge);
        var pawn = Vector2.Lerp(Square(-2, -2), Square(-2, -1), Ease(Ramp(1.3f, 1.8f, p)) * (1f - Ramp(3.6f, 3.9f, p)));

        if (p > 0.35f && p < 1.1f)
            for (int i = 1; i <= 5; i++)
                c.Box(rook.x - i * 13, rook.y + 4, 12, 26 - i * 3, UI.Alpha(Red, 0.4f * (1f - i / 6f) * (1f - Ramp(0.9f, 1.1f, p))));
        if (dodge < 1f && p < 2f) c.Dot(Square(1, 0).x, Square(1, 0).y, 24, new Color(1f, 0.16f, 0.12f, 0.35f));
        Piece(c, 'p', pawn, Blue);
        Piece(c, 'k', king, Blue);
        Piece(c, 'r', rook, Red);
        Piece(c, 'p', Square(-1, 1), Red);
        Piece(c, 'p', Square(1, 1), Red);
    }

    static void Piece(Canvas c, char kind, Vector2 at, Color color)
    {
        c.Dot(at.x + 2, at.y + 19, 17, new Color(0, 0, 0, 0.25f));
        for (int pass = 0; pass < 2; pass++) // dark outline, then colour
        {
            float o = pass == 0 ? 5f : 0f, x = at.x, y = at.y;
            var ink = pass == 0 ? Ink : color;
            c.Box(x, y + 18, 32 + o, 8 + o, ink);
            if (kind == 'r')
            {
                c.Box(x, y + 2, 20 + o, 28 + o, ink);
                c.Box(x, y - 13, 28 + o, 7 + o, ink);
                for (int i = -1; i <= 1; i++) c.Box(x + i * 10.5f, y - 19, 7 + o, 8 + o, ink);
            }
            else
            {
                float tall = kind == 'k' ? 44 : 34;
                c.Tri(x, y + 17 - tall / 2f - o * 0.4f, 30 + o * 1.8f, tall + o * 2f, ink);
                c.Dot(x, y + (kind == 'k' ? -14 : -8), 9.5f + o / 2f, ink);
                if (kind != 'k') continue;
                c.Box(x, y - 28, 4.5f + o, 14 + o, ink);
                c.Box(x, y - 29, 12 + o, 4.5f + o, ink);
            }
        }
        c.Box(at.x, at.y + 15.5f, 32, 2.5f, Tint(color, 0.45f));
    }

    /// <summary>A red checker leaps over a blue one and takes it.</summary>
    static void Checkers(Canvas c, float t)
    {
        Board(c, new Color(0.8f, 0.78f, 0.7f), new Color(0.2f, 0.36f, 0.3f));
        float p = t % 3f, jump = Ramp(0.45f, 1.05f, p), gone = Ramp(1.05f, 1.35f, p), back = Ramp(2.6f, 2.95f, p);
        float air = Mathf.Sin(jump * Mathf.PI);

        Disc(c, Square(-3, 0), 1f, 0f, 1f, Red, false);
        Disc(c, Square(0, 1), 1f, 0f, 1f, Red, false);
        Disc(c, Square(2, -1), 1f, 0f, 1f, Blue, true);
        Disc(c, Square(-1, -2), 1f, 0f, 1f, Blue, false);
        Disc(c, Square(-1, 0), 1f + gone * 0.7f, 0f, p < 2f ? 1f - gone : back, Blue, false);
        if (gone > 0f && gone < 1f) c.Glow(Square(-1, 0).x, Square(-1, 0).y, 60, UI.Alpha(Gold, 0.8f * (1f - gone)));

        var from = Square(-2, 1);
        if (back > 0f) Disc(c, from, 1f, 0f, back, Red, false);
        Disc(c, Vector2.Lerp(from, Square(0, -1), jump), 1f + 0.35f * air, 30f * air, 1f - back, Red, false);
    }

    static void Disc(Canvas c, Vector2 at, float size, float height, float alpha, Color color, bool king)
    {
        if (alpha <= 0f) return;
        float r = 20f * size, y = at.y - height;
        c.Dot(at.x + 2 + height * 0.3f, at.y + 5 + height * 0.3f, r, new Color(0, 0, 0, 0.35f * alpha));
        c.Dot(at.x, y + 5 * size, r, UI.Alpha(Make.Shade(color, 0.5f), alpha));
        c.Dot(at.x, y, r, UI.Alpha(color, alpha));
        c.Dot(at.x, y, r * 0.74f, UI.Alpha(Make.Shade(color, 0.78f), alpha));
        c.Dot(at.x, y, r * 0.6f, UI.Alpha(Tint(color, 0.12f), alpha));
        if (king) Crown(c, at.x, y + 1, 0.62f);
    }

    /// <summary>Through the scope: the view drifts over the rival's tower, settles, and fires.</summary>
    static void Snipers(Canvas c, float t)
    {
        const float shot = 2.6f;
        float p = t % 4f, settle = 1f - Ease(Ramp(0.6f, 2.2f, p)) * (1f - Ramp(shot, 3.6f, p)), kick = p >= shot ? Mathf.Exp(-(p - shot) * 6f) : 0f;
        float ox = settle * 34f * Mathf.Sin(t * 1.1f) - 2f, oy = settle * 20f * Mathf.Sin(t * 0.8f + 1f) + 26f + kick * 30f;

        c.Sky(new Color(0.62f, 0.78f, 0.94f));
        for (int i = -1; i <= 1; i++) c.Dot(ox * 0.4f + i * 105 + 20, oy * 0.4f - 60, 26, new Color(1, 1, 1, 0.8f));
        c.Box(ox, oy + 40, 210, 330, new Color(0.86f, 0.85f, 0.82f));
        c.Box(ox, oy - 125, 226, 12, new Color(0.62f, 0.62f, 0.64f));
        for (int col = -1; col <= 1; col++)
            for (int row = -1; row <= 1; row++)
            {
                float x = ox + col * 66, y = oy + row * 82 - 20;
                c.Box(x, y, 52, 62, new Color(0.2f, 0.22f, 0.26f));
                c.Box(x, y, 44, 54, new Color(0.12f, 0.17f, 0.26f));
                if (col == 0 && row == 0) Rival(c, x, y, shot, p);
                else if (col == 1 && row == -1) Decoy(c, x, y);
                else c.Tri(x - 8, y - 11, 24, 30, new Color(1, 1, 1, 0.07f));
                c.Box(x, y + 33, 60, 6, new Color(0.72f, 0.72f, 0.72f));
            }
        if (kick > 0.05f) c.Glow(0, 0, 130, new Color(1f, 0.95f, 0.8f, kick * 0.9f));
        UI.Scope(c.Area);
    }

    static void Rival(Canvas c, float x, float y, float shot, float p)
    {
        float duck = Ease(Ramp(shot + 0.05f, shot + 0.3f, p)) * (1f - Ease(Ramp(3.6f, 3.95f, p)));
        if (duck > 0.7f) return;
        float drop = duck * 20f;
        c.Box(x, y + 17 + drop / 2f, 30, 20 - drop, Blue);
        c.Dot(x, y - 4 + drop, 10, new Color(0.9f, 0.72f, 0.58f));
        c.Box(x, y - 11 + drop, 20, 6, Make.Shade(Blue, 0.7f));
        c.Box(x - 12, y + 7 + drop, 26, 4, Ink);
        c.Glow(x - 25, y + 6 + drop, 16, new Color(1f, 1f, 0.9f, 0.55f + 0.4f * Mathf.Sin(p * 9f)));
    }

    static void Decoy(Canvas c, float x, float y)
    {
        c.Box(x, y + 17, 26, 20, new Color(0.55f, 0.57f, 0.62f));
        c.Box(x, y - 3, 18, 16, new Color(0.68f, 0.7f, 0.75f));
        c.Box(x, y - 4, 12, 4, new Color(1f, 0.6f, 0.2f));
        c.Box(x, y - 15, 2.5f, 9, new Color(0.55f, 0.57f, 0.62f));
    }

    /// <summary>Two spray cans paint a wall of blocks, each going over the other's work. Loops without a seam.</summary>
    static void Sprayers(Canvas c, float t)
    {
        const int columns = 7, rows = 4, count = columns * rows;
        const float size = 42f, roof = -48f;
        c.Sky(new Color(0.36f, 0.65f, 0.98f));
        for (int i = 0; i < 2; i++)
        {
            float x = Mathf.Repeat(t * 6f + i * 190 + 100, 420) - 210;
            for (int j = -1; j <= 1; j++) c.Dot(x + j * 18, -88 + i * 16 - (j == 0 ? 7 : 0), j == 0 ? 16 : 12, new Color(1, 1, 1, 0.92f));
        }
        c.Floor(roof, new Color(0.5f, 0.52f, 0.57f));

        // Red works along the rows, blue along the columns, back and forth. Whoever passed a block last owns it.
        Vector2 Spot(int player, int step)
        {
            step = (step % count + count) % count;
            int along = player == 0 ? step % columns : step % rows, line = player == 0 ? step / columns : step / rows, last = player == 0 ? columns - 1 : rows - 1;
            if (line % 2 == 1) along = last - along;
            return player == 0 ? new Vector2(along, line) : new Vector2(columns - 1 - line, along);
        }
        Vector2 Place(Vector2 cell) => new Vector2((cell.x - (columns - 1) / 2f) * size, roof + 5 + (cell.y + 0.5f) * size);

        float pace = t * 4.5f;
        var age = new float[2, count];
        for (int p = 0; p < 2; p++)
            for (int step = 0; step < count; step++)
            {
                var cell = Spot(p, step);
                age[p, (int)cell.y * columns + (int)cell.x] = Mathf.Repeat(pace + p * 9f - step, count);
            }
        for (int i = 0; i < count; i++)
        {
            int owner = age[0, i] < age[1, i] ? 0 : 1;
            float fresh = Mathf.Min(age[0, i], age[1, i]);
            var color = fresh > 17f ? new Color(0.82f, 0.83f, 0.85f) : Color.Lerp(Color.white, Make.PlayerColors[owner], 0.35f + fresh * 1.5f);
            var at = Place(new Vector2(i % columns, i / columns));
            c.Box(at.x, at.y, size - 3, size - 3, Make.Shade(color, 0.72f));
            c.Box(at.x, at.y - 2.5f, size - 3, size - 8, color);
        }
        c.Box(0, roof, c.Reach.x * 2f, 9, new Color(0.93f, 0.93f, 0.95f));

        for (int p = 0; p < 2; p++)
        {
            float step = pace + p * 9f;
            int from = Mathf.FloorToInt(step);
            Vector2 at = Vector2.Lerp(Place(Spot(p, from)), Place(Spot(p, from + 1)), Ease(step - from));
            var color = Make.PlayerColors[p];
            c.Glow(at.x, at.y, 34, UI.Alpha(Tint(color, 0.35f), 0.95f));
            float x = at.x + 24, y = at.y + 22 + Mathf.Sin(t * 14f + p) * 1.5f;
            c.Box(x, y, 25, 41, Ink);
            c.Box(x, y, 20, 36, color);
            c.Box(x, y - 2, 20, 11, Color.white);
            c.Box(x - 7, y, 3, 34, Tint(color, 0.5f));
            c.Box(x, y - 21, 16, 7, new Color(0.8f, 0.82f, 0.86f));
            c.Box(x, y - 27, 9, 8, Ink);
            c.Dot(x - 5, y - 28, 2.5f, Color.white);
        }
    }

    /// <summary>Two castles, one arrow at a time.</summary>
    static void Archers(Canvas c, float t)
    {
        c.Sky(new Color(0.45f, 0.7f, 0.96f));
        c.Glow(0, 60, 210, new Color(1f, 0.93f, 0.78f, 0.75f));
        for (int i = 0; i < 2; i++)
        {
            float x = Mathf.Repeat(t * 5f + i * 170 + 90, 400) - 200;
            for (int j = -1; j <= 1; j++) c.Dot(x + j * 17, -88 + i * 24 - (j == 0 ? 6 : 0), j == 0 ? 14 : 10, new Color(1, 1, 1, 0.9f));
        }
        for (int i = -1; i <= 1; i++) c.Dot(i * 110, 150, 96, new Color(0.47f, 0.64f, 0.36f));
        c.Floor(84, new Color(0.36f, 0.5f, 0.2f));

        float p = t % 4f;
        const float flight = 1.1f;
        for (int side = 0; side < 2; side++)
        {
            float s = side * 2 - 1, beat = Mathf.Repeat(p - side * 2f, 4f); // this archer: draw 0..0.4, loose, hit at 0.4 + flight
            float theirs = Mathf.Repeat(p - (1 - side) * 2f, 4f), flinch = theirs > 0.4f + flight ? Mathf.Exp(-(theirs - 0.4f - flight) * 5f) : 0f;
            var color = Make.PlayerColors[side];
            Castle(c, s * 104, color, t);

            float x = s * 104, foot = 8;
            c.Box(x - 5, foot - 8, 7, 18, Make.Shade(color, 0.45f));
            c.Box(x + 5, foot - 8, 7, 18, Make.Shade(color, 0.45f));
            c.Box(x, foot - 26, 20, 24, color);
            c.Dot(x + s * 3 * flinch, foot - 46, 10, new Color(0.9f, 0.72f, 0.58f));
            c.Tri(x + s * 3 * flinch, foot - 55, 22, 14, Make.Shade(color, 0.7f));
            // Bow: a curve of dots, its string pulled back while drawing.
            float bow = x - s * 22, pull = beat < 0.4f ? Ramp(0f, 0.35f, beat) : 0f;
            var wood = new Color(0.36f, 0.2f, 0.1f);
            for (int k = -6; k <= 6; k++) c.Dot(bow + s * k * k * 0.28f, foot - 28 + k * 3.4f, 2.4f, wood);
            var hand = new Vector2(bow + s * (10 + 12 * pull), foot - 28);
            c.Limb(new Vector2(bow + s * 10, foot - 48), hand, 0.9f, Color.white);
            c.Limb(hand, new Vector2(bow + s * 10, foot - 8), 0.9f, Color.white);
            c.Limb(new Vector2(x, foot - 30), new Vector2(bow, foot - 28), 3.5f, new Color(0.9f, 0.72f, 0.58f));
            if (beat < 0.4f) Arrow(c, hand + new Vector2(-s * 15, 0), new Vector2(-s, 0), color);

            float fly = (beat - 0.4f) / flight;
            if (fly < 0f || beat > 2.3f) continue;
            fly = Mathf.Min(fly, 1f);
            var from = new Vector2(x - s * 22, foot - 28);
            var to = new Vector2(-x - s * 14, foot + 24); // sticks in the rival's wall
            float arc = 95f;
            var at = Vector2.Lerp(from, to, fly) - new Vector2(0, arc * 4f * fly * (1f - fly));
            var going = (to - from) - new Vector2(0, arc * 4f * (1f - 2f * fly));
            Arrow(c, at, going * (1f / going.magnitude), color);
        }
    }

    static void Castle(Canvas c, float x, Color flag, float t)
    {
        Color stone = new Color(0.68f, 0.65f, 0.6f), dark = new Color(0.52f, 0.5f, 0.48f);
        float inner = -Mathf.Sign(x);
        c.Box(x - inner * 34, -72, 3, 62, new Color(0.3f, 0.2f, 0.12f));
        for (int i = 0; i < 5; i++) c.Box(x - inner * (34 - 5 - i * 7), -92 + 2.5f * Mathf.Sin(t * 5f - i * 0.9f), 8, 18, Make.Shade(flag, i % 2 == 0 ? 1f : 0.9f));
        c.Box(x, 70, 92, 112, stone);
        c.Box(x, 17, 100, 9, dark);
        for (int i = -2; i <= 2; i++) c.Box(x + i * 21.5f, 7, 13, 14, stone);
        for (int row = 0; row < 4; row++)
            for (int i = -1; i <= 1; i++) c.Box(x + i * 28 + (row % 2) * 12 - 6, 34 + row * 20, 16, 3, dark);
        c.Box(x, 60, 9, 26, new Color(0.13f, 0.12f, 0.13f));
    }

    static void Arrow(Canvas c, Vector2 middle, Vector2 dir, Color feather)
    {
        c.Limb(middle - dir * 14f, middle + dir * 14f, 1.4f, new Color(0.3f, 0.18f, 0.1f));
        c.Limb(middle - dir * 15f, middle - dir * 9f, 3f, feather);
        c.Limb(middle + dir * 13f, middle + dir * 17f, 2.4f, new Color(0.88f, 0.9f, 0.95f));
    }

    /// <summary>Down a neon street into the sunset, behind two cars leaning on each other, with a rocket on its way.</summary>
    static void Racers(Canvas c, float t)
    {
        Color cyan = new Color(0.1f, 0.78f, 1f), pink = new Color(1f, 0.15f, 0.6f), road = new Color(0.1f, 0.08f, 0.15f), sun = new Color(1f, 0.62f, 0.28f);
        const float horizon = -26f;
        var reach = c.Reach;
        c.Sky(new Color(0.12f, 0.06f, 0.25f));
        c.Glow(0, horizon, 230, UI.Alpha(pink, 0.65f));
        c.Glow(0, horizon - 4, 120, UI.Alpha(sun, 0.95f));
        c.Dot(0, horizon - 8, 25, new Color(1f, 0.9f, 0.66f));
        for (int i = -5; i <= 5; i++)
        {
            if (i == 0) continue;
            float w = 30, h = 30 + 58 * Mathf.Abs(Mathf.Sin(i * 1.9f)) + Mathf.Abs(i) * 6, x = i * 32;
            c.Box(x, horizon - h / 2f + 6, w, h + 12, new Color(0.10f, 0.06f, 0.17f));
            c.Box(x - Mathf.Sign(i) * 14, horizon - h / 2f + 6, 2, h + 12, UI.Alpha(sun, 0.7f)); // the side the sun is on
            for (int k = 0; k < 8; k++)
                if (Mathf.Sin(k * 7.7f + i * 3.1f) > -0.1f && k / 2 * 13 < h - 12)
                    c.Box(x + (k % 2 * 2 - 1) * 6, horizon - h + 12 + k / 2 * 13, 6, 6, UI.Alpha(k % 3 == 0 ? cyan : new Color(1f, 0.84f, 0.6f), 0.75f));
        }
        c.Floor(horizon, new Color(0.07f, 0.04f, 0.13f));

        float deep = reach.y + 4 - horizon, mid = horizon + deep / 2f;
        c.Tri(0, mid, deep * 3.3f, deep, UI.Alpha(pink, 0.22f));
        c.Tri(0, mid, deep * 2.86f, deep, pink);
        c.Tri(-deep * 0.05f, mid, deep * 2.76f, deep, cyan);
        c.Tri(0, mid, deep * 2.62f, deep, road);
        c.Glow(0, horizon + 12, 50, UI.Alpha(sun, 0.55f)); // the sun on the wet road
        for (int i = 0; i < 6; i++)
        {
            float s = Mathf.Repeat(i / 6f + t * 0.9f, 1f), near = s * s;
            c.Box(0, horizon + near * deep, 2 + 12 * near, 2 + 34 * near, new Color(1, 1, 1, 0.75f));
            for (int side = -1; side <= 1; side += 2) // lamps rushing by
                c.Glow(side * (14 + near * deep * 1.62f), horizon - 6 - near * 60, 5 + 34 * near, UI.Alpha(side < 0 ? cyan : pink, 0.9f));
        }
        float come = Mathf.Repeat(t * 0.45f, 1f);
        come *= come;
        Crate(c, -20 - 72 * come, horizon + 6 + come * deep * 0.5f, 7 + 40 * come, t);

        float lean = Mathf.Sin(t * 2.2f), shove = Mathf.Max(0f, Mathf.Sin(t * 2.2f + 0.6f));
        Car(c, 46 + 12 * lean, 56 - 10 * Mathf.Sin(t * 1.3f), 0.92f, Blue, t);
        float x2 = -46 + 22 * shove, y2 = 82 + 6 * Mathf.Sin(t * 1.3f);
        for (int side = -1; side <= 1; side += 2) // on the boost
        {
            float flame = 17 + 5 * Mathf.Sin(t * 31f + side);
            c.Glow(x2 + side * 11, y2 + 20, flame * 1.7f, UI.Alpha(cyan, 0.9f));
            c.Dot(x2 + side * 11, y2 + 17, flame * 0.3f, Color.white);
        }
        Car(c, x2, y2, 1.08f, Red, t + 1f);

        // A rocket, weaving in from the side.
        var at = new Vector2(104 - 18 * Mathf.Sin(t * 1.7f), 22 + 9 * Mathf.Cos(t * 2.3f));
        Vector2 way = new Vector2(-0.86f, 0.51f);
        for (int i = 5; i > 0; i--)
        {
            Vector2 smoke = at - way * (12 + i * 11) + new Vector2(0, 2.5f * Mathf.Sin(t * 9f + i));
            c.Glow(smoke.x, smoke.y, 9 + i * 2.5f, new Color(0.9f, 0.82f, 0.95f, 0.5f - i * 0.07f));
        }
        c.Glow(at.x - way.x * 13, at.y - way.y * 13, 17 + 3 * Mathf.Sin(t * 37f), new Color(1f, 0.6f, 0.15f, 0.95f));
        c.Limb(at - way * 9, at - way * 6, 7f, new Color(0.75f, 0.12f, 0.16f));
        c.Limb(at - way * 9, at + way * 8, 4.6f, new Color(0.94f, 0.94f, 0.98f));
        c.Limb(at + way * 9, at + way * 14, 3f, Red);
    }

    /// <summary>A power-up box: a cube of coloured light.</summary>
    static void Crate(Canvas c, float x, float y, float size, float t)
    {
        y -= size * (0.55f + 0.08f * Mathf.Sin(t * 5f));
        float edge = Mathf.Max(1.2f, size * 0.09f), half = size / 2f;
        c.Glow(x, y, size * 1.1f, new Color(0.6f, 0.5f, 1f, 0.55f));
        c.Box(x, y, size, size, new Color(0.55f, 0.75f, 1f, 0.22f));
        for (int i = 0; i < 4; i++)
        {
            Color light = Color.HSVToRGB(Mathf.Repeat(t * 0.3f + i * 0.25f, 1f), 0.65f, 1f);
            float side = i < 2 ? -1 : 1;
            if (i % 2 == 0) c.Box(x, y + side * half, size + edge, edge, light);
            else c.Box(x + side * half, y, edge, size + edge, light);
        }
        c.Dot(x, y - size * 0.12f, size * 0.17f, Color.white);
        c.Box(x, y + size * 0.10f, size * 0.10f, size * 0.16f, Color.white);
        c.Dot(x, y + size * 0.29f, size * 0.07f, Color.white);
    }

    static void Car(Canvas c, float x, float y, float s, Color color, float t)
    {
        y += Mathf.Sin(t * 26f) * 0.7f;
        c.Glow(x, y + 16 * s, 62 * s, new Color(0, 0, 0, 0.85f));
        for (int i = -1; i <= 1; i += 2) c.Box(x + i * 29 * s, y + 11 * s, 14 * s, 20 * s, Ink);
        c.Tri(x, y - 23 * s, 74 * s, 34 * s, Make.Shade(color, 0.6f));
        c.Box(x, y - 14 * s, 40 * s, 16 * s, new Color(0.06f, 0.07f, 0.12f));
        c.Box(x, y - 23 * s, 34 * s, 4 * s, Make.Shade(color, 0.85f));
        c.Box(x, y + 2 * s, 74 * s, 20 * s, color);
        c.Box(x, y - 6 * s, 74 * s, 4 * s, Tint(color, 0.45f));
        c.Box(x, y + 13 * s, 56 * s, 7 * s, Ink);
        for (int i = -1; i <= 1; i += 2)
        {
            c.Glow(x + i * 26 * s, y + 2 * s, 22 * s, new Color(1f, 0.25f, 0.15f, 0.85f));
            c.Box(x + i * 26 * s, y + 2 * s, 16 * s, 5 * s, new Color(1f, 0.75f, 0.6f));
            c.Dot(x + i * 10 * s, y + 14 * s, 3 * s, new Color(1f, 0.7f, 0.3f));
        }
    }

    /// <summary>Side on, trading blows: red punches, then blue kicks.</summary>
    static void Fighters(Canvas c, float t)
    {
        c.Sky(new Color(1f, 0.68f, 0.1f));
        c.Dot(0, 20, 96, new Color(1f, 0.8f, 0.3f));
        c.Dot(0, 20, 72, new Color(1f, 0.9f, 0.55f));
        for (int i = -2; i <= 2; i++) c.Tri(i * 90 + 20, 52, 150, 70 + 20 * (i & 1), new Color(0.91f, 0.45f, 0.07f));
        c.Floor(78, new Color(0.35f, 0.13f, 0.38f));
        c.Box(0, 80, c.Reach.x * 2f, 5, new Color(0.48f, 0.2f, 0.52f));

        float p = t % 2f;
        float punch = Strike(p, 0.2f), kick = Strike(p, 1.2f), blueHurt = Hurt(p, 0.33f), redHurt = Hurt(p, 1.33f);
        Fighter(c, -44 + 14 * punch - 16 * redHurt, 1f, Red, punch, 0f, redHurt, t);
        Fighter(c, 44 - 8 * kick + 16 * blueHurt, -1f, Blue, 0f, kick, blueHurt, t + 0.7f);
        Spark(c, new Vector2(36, -22), blueHurt);
        Spark(c, new Vector2(-38, -8), redHurt);
    }

    static float Strike(float p, float start) => Ramp(start, start + 0.12f, p) * (1f - Ease(Ramp(start + 0.25f, start + 0.5f, p)));
    static float Hurt(float p, float at) => p < at ? 0f : Mathf.Exp(-(p - at) * 6f);

    static void Spark(Canvas c, Vector2 at, float strength)
    {
        if (strength < 0.15f) return;
        c.Glow(at.x, at.y, 46, new Color(1f, 1f, 0.9f, strength));
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f + 0.3f, far = 34 - 20 * strength;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            c.Limb(at + dir * far * 0.6f, at + dir * far, 2.4f * strength, Color.white);
        }
    }

    /// <summary>face: 1 looks right, -1 left. punch, kick and hurt run 0..1.</summary>
    static void Fighter(Canvas c, float x, float face, Color color, float punch, float kick, float hurt, float t)
    {
        const float ground = 78f;
        float bob = 2f * Mathf.Sin(t * 6f);
        Vector2 P(float forward, float up) => new Vector2(x + face * forward, ground - up);
        Color back = Make.Shade(color, 0.55f), dark = Make.Shade(color, 0.75f);
        Vector2 hip = P(-2, 42 + bob * 0.5f), neck = P(6 - 14 * hurt - 10 * kick, 78 + bob), head = neck + new Vector2(face * (3 - 6 * hurt), -15);

        c.Dot(x, ground + 4, 26, new Color(0.17f, 0.05f, 0.18f, 0.35f));
        c.Limb(hip, P(-16, 22), 7, back); // back leg
        c.Limb(P(-16, 22), P(-22, 5), 6.5f, back);
        c.Limb(neck, P(16, 58 + bob), 5.5f, back); // back arm, on guard
        c.Limb(P(16, 58 + bob), P(23, 74 + bob), 5.5f, back);
        Vector2 knee = Vector2.Lerp(P(15, 24), P(26, 62), kick), foot = Vector2.Lerp(P(16, 5), P(66, 82), kick);
        c.Limb(hip, knee, 8, dark);
        c.Limb(knee, foot, 7, dark);
        c.Dot(foot.x + face * 3, foot.y, 8, Color.white);
        c.Limb(hip, neck, 12, color);
        c.Limb(hip + new Vector2(-9, 0), hip + new Vector2(9, 0), 4, Ink); // belt
        c.Dot(head.x, head.y, 13.5f, new Color(0.93f, 0.74f, 0.6f));
        c.Limb(head + new Vector2(-11, -5), head + new Vector2(11, -5), 3.4f, color); // headband
        c.Limb(head + new Vector2(-face * 12, -5), head + new Vector2(-face * 25, -2 + 4 * Mathf.Sin(t * 8f)), 2.6f, color);
        c.Dot(head.x + face * 6, head.y + 1, 2.2f, Ink);
        Vector2 elbow = Vector2.Lerp(P(20, 56 + bob), P(34, 82), punch), fist = Vector2.Lerp(P(30, 72 + bob), P(62, 96), punch);
        c.Limb(neck + new Vector2(0, 5), elbow, 6, Tint(color, 0.15f));
        c.Limb(elbow, fist, 5.5f, Tint(color, 0.15f));
        c.Dot(fist.x, fist.y, 8, Color.white);
    }

    /// <summary>The monster closes in on a running survivor while the sun creeps up.</summary>
    static void Night(Canvas c, float t)
    {
        float dawn = 0.5f - 0.5f * Mathf.Cos(t * 0.5f);
        c.Sky(Color.Lerp(new Color(0.06f, 0.08f, 0.17f), new Color(0.2f, 0.16f, 0.3f), dawn));
        for (int i = 0; i < 16; i++)
            c.Dot((i * 0.6180339f % 1f - 0.5f) * 300, -118 + 90 * (i * 0.7549f % 1f), 1.2f + i % 3 * 0.5f, new Color(1, 1, 1, 0.8f * (1f - dawn * 0.8f)));
        c.Glow(96, 40, 190, new Color(1f, 0.5f, 0.22f, 0.35f + 0.5f * dawn));
        c.Dot(96, 52 - 34 * dawn, 30, new Color(1f, 0.82f, 0.5f));
        var hill = new Color(0.07f, 0.08f, 0.12f);
        for (int i = -2; i <= 2; i++) c.Dot(i * 84 + 30, 130, 88 + 7 * (i & 1), hill);
        var ground = new Color(0.1f, 0.12f, 0.13f);
        c.Floor(74, ground);

        // A dead tree and a row of graves slide past.
        for (int i = 0; i < 5; i++)
        {
            float x = Mathf.Repeat(i * 84 - t * 46f, 420) - 210, h = 26 + 8 * (i * 3 % 4);
            var stone = new Color(0.3f, 0.32f, 0.38f);
            if (i == 2)
            {
                var bark = new Color(0.05f, 0.05f, 0.08f);
                c.Limb(new Vector2(x, 78), new Vector2(x + 4, 2), 5, bark);
                c.Limb(new Vector2(x + 3, 26), new Vector2(x + 32, -6), 3, bark);
                c.Limb(new Vector2(x + 3, 14), new Vector2(x - 24, -20), 3, bark);
                c.Limb(new Vector2(x + 4, 4), new Vector2(x + 14, -30), 2.5f, bark);
                continue;
            }
            c.Dot(x, 78 - h, 13, stone);
            c.Box(x, 78 - h / 2f, 26, h, stone);
            c.Box(x, 80 - h, 3.5f, 15, Make.Shade(stone, 0.6f));
            c.Box(x, 77 - h, 11, 3.5f, Make.Shade(stone, 0.6f));
        }
        c.Floor(78, ground);

        Monster(c, -66 + 12 * Mathf.Sin(t * 1.4f), 102, t);
        Survivor(c, 62 + 6 * Mathf.Sin(t * 0.9f), 102, t);
    }

    /// <summary>A thief slides under the lasers to the diamond while a torch swings round; now and then the alarm goes off.</summary>
    static void Robbery(Canvas c, float t)
    {
        const float loop = 5.2f;
        float p = Mathf.Repeat(t, loop), reach = c.Reach.x, alarm = Ramp(3.1f, 3.2f, p) * (1f - Ramp(4.9f, 5.2f, p)), pulse = alarm * (0.55f + 0.45f * Mathf.Sin(t * 13f));
        c.Sky(Color.Lerp(new Color(0.07f, 0.09f, 0.18f), new Color(0.34f, 0.05f, 0.08f), pulse));
        // Moonlight through a tall window, and columns.
        c.Box(-52, -44, 54, 92, new Color(0.3f, 0.42f, 0.78f));
        for (int i = -1; i <= 1; i++) c.Box(-52, -44 + i * 30, 54, 3, new Color(0.1f, 0.12f, 0.22f));
        c.Box(-52, -44, 3, 92, new Color(0.1f, 0.12f, 0.22f));
        c.Glow(-20, 66, 96, new Color(0.45f, 0.6f, 1f, 0.22f));
        var stone = Color.Lerp(new Color(0.24f, 0.27f, 0.4f), new Color(0.5f, 0.17f, 0.2f), pulse);
        foreach (float x in Pillars)
        {
            c.Box(x, -24, 24, 200, stone);
            c.Box(x - 7, -24, 4, 200, Make.Shade(stone, 0.75f));
            c.Box(x, 64, 36, 12, Tint(stone, 0.1f));
            c.Box(x, -98, 36, 12, Tint(stone, 0.1f));
        }
        c.Floor(70, Color.Lerp(new Color(0.12f, 0.13f, 0.22f), new Color(0.3f, 0.06f, 0.09f), pulse));
        for (int i = -4; i <= 4; i++) c.Box(i * 52, 73, 26, 5, new Color(1, 1, 1, 0.06f));

        // The diamond in its case. It's gone once the alarm rings.
        var gem = new Vector2(78, 6);
        c.Box(78, 52, 46, 40, new Color(0.17f, 0.12f, 0.13f));
        c.Box(78, 32, 54, 5, Gold);
        c.Box(78, 4, 46, 52, new Color(0.7f, 0.85f, 1f, 0.16f));
        if (alarm <= 0f)
        {
            float shine = 0.75f + 0.25f * Mathf.Sin(t * 4f);
            c.Glow(gem.x, gem.y + 4, 40, new Color(0.6f, 0.9f, 1f, 0.55f * shine));
            Diamond(c, gem.x, gem.y + 8, 1f);
        }

        // In low under the lasers, up to the case, and out again the way they came.
        float x0 = -170f, at = p < 1.5f ? Mathf.Lerp(x0, 34f, Ease(p / 1.5f)) : p < 3.1f ? 34f : Mathf.Lerp(34f, -230f, Ramp(3.1f, 4.6f, p) * Ramp(3.1f, 4.6f, p));
        bool sliding = p > 0.45f && p < 1.12f, running = !sliding && (p < 1.5f || p > 3.1f);
        Burglar(c, at, 92, t, sliding, running, p > 3.1f ? -1f : 1f, p > 1.5f && p < 3.1f);

        for (int i = 0; i < 3; i++)
        {
            float y = 46 - i * 26;
            c.Glow(-52, y, 40, new Color(1f, 0.1f, 0.1f, 0.18f));
            c.Box(-52, y, 82, 5.5f, new Color(1f, 0.12f, 0.12f, 0.4f));
            c.Box(-52, y, 82, 2f, new Color(1f, 0.55f, 0.5f));
        }
        c.Box(-96, 20, 7, 96, new Color(0.13f, 0.13f, 0.17f));
        c.Box(-8, 20, 7, 96, new Color(0.13f, 0.13f, 0.17f));

        // The guard's torch: it sweeps by, then whips round.
        float aim = p < 3.1f ? Mathf.Lerp(150f, 110f, 0.5f + 0.5f * Mathf.Sin(t * 1.3f)) : at;
        for (int i = 18; i >= 0; i--)
        {
            float k = i / 18f;
            c.Glow(Mathf.Lerp(reach + 6, aim, k), Mathf.Lerp(-40, 74, k), 14 + 32 * k, new Color(1f, 0.93f, 0.72f, 0.13f + 0.07f * alarm));
        }
        if (pulse > 0f)
        {
            c.Glow(0, -104, 120, new Color(1f, 0.1f, 0.08f, 0.6f * pulse));
            c.Dot(0, -112, 9, new Color(1f, 0.35f, 0.3f));
        }
    }

    static readonly float[] Pillars = { -124, 20, 136 };

    static void Diamond(Canvas c, float x, float y, float s)
    {
        Color ice = new Color(0.62f, 0.9f, 1f), deep = new Color(0.32f, 0.66f, 0.95f);
        for (int i = 0; i < 13; i++) c.Box(x, y + i * s, (26 - i * 2f) * s, 1.4f * s, i % 4 < 2 ? ice : deep); // the point
        c.Box(x, y - 3 * s, 20 * s, 6 * s, Color.white);
        c.Box(x, y - 1 * s, 26 * s, 3 * s, ice);
    }

    static void Burglar(Canvas c, float x, float foot, float t, bool sliding, bool running, float way, bool cutting)
    {
        Color suit = new Color(0.1f, 0.11f, 0.16f), dark = Make.Shade(suit, 0.6f);
        Vector2 At(float dx, float dy) => new Vector2(x + dx * way, foot - dy);
        if (sliding)
        {
            c.Limb(At(0, 9), At(32, 5), 5.5f, dark);
            c.Limb(At(0, 9), At(26, 17), 5.5f, suit);
            c.Limb(At(0, 10), At(-22, 20), 9, suit);
            c.Limb(At(-14, 19), At(-3, 27), 4, Blue);
            var low = At(-32, 28);
            Mask(c, low.x, low.y, way);
            for (int i = 1; i <= 3; i++) c.Dot(x - way * (34 + i * 11), foot - 3 - i * 2, 4.5f - i, new Color(1, 1, 1, 0.22f));
            return;
        }
        float stride = running ? Mathf.Sin(t * 15f) : 0.25f, hop = running ? 2.5f * Mathf.Abs(Mathf.Cos(t * 15f)) : 0f;
        c.Limb(At(0, 26 + hop), At(-16 * stride, 4 + hop), 5.5f, dark);
        c.Limb(At(0, 26 + hop), At(16 * stride, 4 + hop), 5.5f, suit);
        c.Limb(At(0, 28 + hop), At(5, 50 + hop), 9.5f, suit);
        c.Limb(At(-9, 47 + hop), At(-12, 33 + hop), 8, Blue); // the bag
        if (way < 0f) { var loot = At(-12, 50 + hop); Diamond(c, loot.x, loot.y - 4, 0.6f); }
        if (cutting)
        {
            var tip = new Vector2(55, 18);
            c.Limb(At(6, 49), tip, 4, suit);
            c.Glow(tip.x, tip.y, 20 + 5 * Mathf.Sin(t * 40f), new Color(1f, 0.7f, 0.25f, 0.8f));
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Repeat(t * 3.1f + i * 0.37f, 1f);
                c.Dot(tip.x - (6 + i * 4) * a, tip.y + (i % 3 * 6 - 8) * a + 26 * a * a, 1.8f * (1f - a) + 0.4f, new Color(1f, 0.9f, 0.5f));
            }
        }
        else c.Limb(At(6, 48 + hop), At(18 - 8 * stride, 36 + hop), 4, suit);
        var head = At(8, 66 + hop);
        Mask(c, head.x, head.y, way);
    }

    /// <summary>A balaclava with the eyes showing.</summary>
    static void Mask(Canvas c, float x, float y, float way)
    {
        c.Dot(x, y, 11, new Color(0.13f, 0.14f, 0.2f));
        c.Box(x + 4 * way, y - 1, 13, 6, new Color(0.93f, 0.76f, 0.62f));
        c.Dot(x + 2 * way, y - 1, 2f, Ink);
        c.Dot(x + 8 * way, y - 1, 2f, Ink);
    }

    static void Survivor(Canvas c, float x, float foot, float t)
    {
        float stride = Mathf.Sin(t * 10f), y = foot - 2 * Mathf.Abs(Mathf.Cos(t * 10f));
        // The flashlight, pointing the way they run.
        for (int i = 1; i <= 5; i++) c.Glow(x + 22 + i * 17, y - 36 + i * 3, 9 + i * 8, new Color(1f, 0.95f, 0.75f, 0.3f));
        var denim = new Color(0.2f, 0.24f, 0.36f);
        var hip = new Vector2(x, y - 26);
        c.Limb(hip, new Vector2(x - 15 * stride, y - 3), 5, Make.Shade(denim, 0.75f));
        c.Limb(hip, new Vector2(x + 15 * stride, y - 3), 5, denim);
        c.Limb(hip, new Vector2(x + 6, y - 48), 9, Blue);
        c.Limb(new Vector2(x + 5, y - 46), new Vector2(x + 21, y - 36), 4.5f, Tint(Blue, 0.2f));
        c.Dot(x + 23, y - 36, 4.5f, new Color(1f, 0.97f, 0.85f));
        c.Dot(x + 9, y - 64, 10.5f, new Color(0.88f, 0.7f, 0.56f));
        c.Dot(x + 6, y - 69, 9.5f, new Color(0.22f, 0.14f, 0.1f));
    }

    static void Monster(Canvas c, float x, float foot, float t)
    {
        float stride = Mathf.Sin(t * 6f), reach = 6 * Mathf.Sin(t * 5f);
        Color hide = new Color(0.17f, 0.07f, 0.1f), lit = new Color(0.32f, 0.11f, 0.13f);
        c.Glow(x + 12, foot - 68, 86, new Color(1f, 0.18f, 0.1f, 0.4f));
        c.Limb(new Vector2(x - 4, foot - 40), new Vector2(x - 16 * stride - 4, foot - 4), 8, hide);
        c.Limb(new Vector2(x - 4, foot - 40), new Vector2(x + 16 * stride - 4, foot - 4), 8, lit);
        c.Limb(new Vector2(x - 4, foot - 44), new Vector2(x + 8, foot - 80), 18, lit);
        for (int i = 0; i < 2; i++)
        {
            Vector2 shoulder = new Vector2(x + 10, foot - 84), hand = new Vector2(x + 58, foot - 88 + i * 34 + (i == 0 ? reach : -reach));
            c.Limb(shoulder, hand, 6.5f, i == 0 ? hide : lit);
            for (int k = -1; k <= 1; k++) c.Limb(hand, hand + new Vector2(14, k * 7 + 4), 2.2f, new Color(0.92f, 0.88f, 0.8f));
        }
        c.Tri(x + 4, foot - 124, 11, 24, hide);
        c.Tri(x + 26, foot - 124, 11, 24, hide);
        c.Dot(x + 16, foot - 104, 18, lit);
        for (int i = 0; i < 2; i++)
        {
            c.Glow(x + 14 + i * 12, foot - 107, 13, new Color(1f, 0.25f, 0.1f, 0.9f));
            c.Dot(x + 14 + i * 12, foot - 107, 3.6f, new Color(1f, 0.75f, 0.35f));
        }
        for (int i = 0; i < 4; i++) c.Tri(x + 10 + i * 6, foot - 95, 5, 7, new Color(0.95f, 0.92f, 0.85f));
    }

    /// <summary>For games without a picture of their own.</summary>
    static void Duel(Canvas c, float t)
    {
        c.Sky(Make.Shade(Blue, 0.3f));
        UI.Slant(c.Area, Make.Shade(Red, 0.35f));
        float gap = 34 + 22 * Mathf.Abs(Mathf.Sin(t * 3f));
        c.Dot(-gap, 0, 30, Red);
        c.Dot(gap, 0, 30, Blue);
    }
}
