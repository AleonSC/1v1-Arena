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

    /// <summary>A die showing 1 to 6.</summary>
    public static void Die(Rect r, int face, Color color)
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
        c.Dot(-60, 260, 170, new Color(0.45f, 0.7f, 0.45f));
        c.Dot(110, 270, 170, new Color(0.38f, 0.62f, 0.4f));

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
