using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The look of a 16-bit cartridge, which the TV, the menus and the windows between rounds share: blue windows in a white line,
/// flat colours, square corners, gold for what's chosen. Its lettering is UI.Pixels, UI.PixelText and UI.Blocks. The games
/// draw what they show during a round in a style of their own, with UI.
/// </summary>
public static class Pixel
{
    public static Color Hue(uint hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);
    public static readonly Color Ink = Hue(0x0b0a24), Navy = Hue(0x141a63), Blue = Hue(0x2b3fb8), Night = Hue(0x17123f), Plum = Hue(0x3a2a66),
        Mist = Hue(0xb7a6e6), Pale = Hue(0xdcd6f7), Gold = Hue(0xffd84a), Rust = Hue(0xe8542f), Red = Hue(0xd8322c), Rose = Hue(0xff9d8c), Green = Hue(0x1e8a45);
    /// <summary>Everybody's colour, deep enough for white numbers. The first two are also those of the two players in a match.</summary>
    public static readonly Color[] Team = { Red, Hue(0x1d6be0), Green, Hue(0x8a3fd1) };
    /// <summary>The same, bright enough for lettering on a window.</summary>
    public static readonly Color[] TeamInk = { Hue(0xff8a80), Hue(0x7cc0ff), Hue(0x6fe39a), Hue(0xd3a4ff) };

    /// <summary>How wide the lines round things are.</summary>
    public const float Line = 5f;

    static Texture2D shade, skull, snake, pad;

    static void Pictures()
    {
        if (shade != null) return;
        var shades = new Color[8]; // from the bottom up
        for (int i = 0; i < shades.Length; i++) shades[i] = Color.Lerp(Navy, Blue, i / (shades.Length - 1f));
        shade = Dots(1, shades.Length, (x, y) => shades[y]);
        skull = Dots(Skulls[0].Length, Skulls.Length, (x, y) => Skulls[Skulls.Length - 1 - y][x] switch { '#' => Color.white, 'o' => Ink, _ => Color.clear });
        snake = Dots(Snakes[0].Length, Snakes.Length, (x, y) => Snakes[Snakes.Length - 1 - y][x] switch { '#' => Slime, '+' => Lime, 'o' => Ink, 'r' => Red, _ => Color.clear });
    }

    static readonly Color Slime = Hue(0x4fbf3a), Lime = Hue(0xb6f05a);

    /// <summary>A picture that stays sharp however large it's shown.</summary>
    static Texture2D Dots(int width, int height, System.Func<int, int, Color> at)
    {
        var t = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) t.SetPixel(x, y, at(x, y));
        t.Apply();
        return t;
    }

    // ------------------------------------------------------------------ windows

    /// <summary>On and off, like a cursor.</summary>
    public static bool Tick(float seconds) => Time.unscaledTime % seconds < seconds * 0.55f;

    public static Rect Grow(Rect r, float by) => new Rect(r.x - by, r.y - by, r.width + by * 2f, r.height + by * 2f);

    /// <summary>A line round something, that far away from it.</summary>
    public static void Ring(Rect r, float off, float wide, Color c)
    {
        r = Grow(r, off);
        var o = Grow(r, wide);
        UI.Fill(new Rect(o.x, o.y, o.width, wide), c);
        UI.Fill(new Rect(o.x, r.yMax, o.width, wide), c);
        UI.Fill(new Rect(o.x, r.y, wide, r.height), c);
        UI.Fill(new Rect(r.xMax, r.y, wide, r.height), c);
    }

    /// <summary>A blue window. The white and the dark line go round the outside of it.</summary>
    public static void Window(Rect r)
    {
        Pictures();
        UI.Image(r, shade);
        Edge(r);
    }

    public static void Edge(Rect r)
    {
        Ring(r, 0f, Line, Color.white);
        Ring(r, Line, Line, Ink);
    }

    /// <summary>A small window for over the room or a game. Its lines are thinner, and inside of r.</summary>
    public static void Box(Rect r, float alpha = 1f)
    {
        Pictures();
        Frame(r, Color.white, alpha);
        UI.Image(Grow(r, -6f), shade, alpha);
    }

    /// <summary>The same in one colour.</summary>
    public static void Box(Rect r, Color back, Color line)
    {
        Frame(r, line, 1f);
        UI.Fill(Grow(r, -6f), back);
    }

    static void Frame(Rect r, Color line, float alpha)
    {
        Ring(Grow(r, -3f), 0f, 3f, UI.Alpha(Ink, alpha));
        Ring(Grow(r, -6f), 0f, 3f, UI.Alpha(line, alpha));
    }

    /// <summary>Something in a window that stands out from it: flat, with a dark edge below. lit: it's pointed at.</summary>
    public static void Plate(Rect r, Color back, bool lit)
    {
        UI.Fill(new Rect(r.x, r.yMax, r.width, 6f), Ink);
        UI.Fill(r, back);
        if (lit) Edge(r);
    }

    /// <summary>A stripe across the screen for a large name, in steps of one colour, with a line round it.</summary>
    public static void Band(Rect r, Color c)
    {
        for (int i = 0; i < 6; i++) UI.Fill(new Rect(r.x, r.y + r.height * i / 6f, r.width, r.height / 6f + 0.5f), Color.Lerp(c, Ink, 0.15f + 0.1f * i));
        Ring(r, 0f, 6f, Color.white);
        Ring(r, 6f, 6f, Ink);
    }

    /// <summary>Over the whole screen, behind a window.</summary>
    public static void Dim(float w, float h, float alpha) => UI.Fill(new Rect(0f, 0f, w, h), UI.Alpha(Ink, alpha));

    // ------------------------------------------------------------------ lettering

    /// <summary>A headline: block capitals on a coloured edge, with a dark line round both.</summary>
    public static void Title(Rect r, string text, int size, Color face, Color drop, TextAnchor align = TextAnchor.MiddleCenter)
    {
        float dot = size / 8f, step = dot + 0.5f; // the letters are 8 squares wide
        void Dark(float x, float y) => UI.Blocks(new Rect(r.x + x, r.y + y, r.width, r.height), text, size, Ink, align);
        for (int x = -1; x <= 1; x++) for (int y = -1; y <= 2; y++) if (x != 0 || y < 0 || y > 1) Dark(x * step, y * step);
        for (int x = -1; x <= 1; x += 2) for (int y = -1; y <= 3; y += 2) Dark(x * dot / 2f, y * dot / 2f); // where those meet
        UI.Blocks(new Rect(r.x, r.y + dot, r.width, r.height), text, size, drop, align);
        UI.Blocks(r, text, size, face, align);
    }

    public static void Title(Rect r, string text, int size, TextAnchor align = TextAnchor.MiddleCenter) => Title(r, text, size, Gold, Rust, align);

    /// <summary>In a player's colour, 0 or 1.</summary>
    public static void Title(Rect r, string text, int size, int side, TextAnchor align = TextAnchor.MiddleCenter) => Title(r, text, size, TeamInk[side], Team[side], align);

    /// <summary>The largest size up to `size` that a line of block capitals fits in. They are all as wide as they're tall.</summary>
    public static int Fitting(string text, float width, int size) => Mathf.Min(size, Mathf.FloorToInt(width / Mathf.Max(1, text.Length)));

    /// <summary>A line of lettering with a dark edge, for right on top of the room or a game.</summary>
    public static void Say(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter)
    {
        const float edge = 3f;
        string plain = UI.StripTags(text);
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (dx != 0 || dy != 0) UI.Pixels(new Rect(r.x + dx * edge, r.y + dy * edge, r.width, r.height), plain, size, UI.Alpha(Ink, c.a), align);
        UI.Pixels(r, text, size, c, align);
    }

    // ------------------------------------------------------------------ things to press

    /// <summary>Gold, with a cursor, while it's pointed at. danger: it ends something. on: it's what is chosen now.</summary>
    public static bool Button(Rect r, string label, int size = 37, bool danger = false, bool on = false)
    {
        bool clicked = UI.Hit(r, out bool hot);
        Plate(r, hot ? danger ? Red : Gold : on ? Green : Night, hot);
        UI.Pixels(r, label, size, hot ? danger ? Color.white : Ink : danger ? Rose : Color.white);
        float at = r.center.x - UI.MeasurePixels(label, size) / 2f - size * 0.62f;
        if (hot && at > r.x + size * 0.3f) Arrow(new Vector2(at + (Tick(0.7f) ? 0f : 4f), r.center.y), size * 0.5f, 1, danger ? Color.white : Ink);
        return clicked;
    }

    /// <summary>How a slider looks: UI.Slider does the rest. at: where its knob is.</summary>
    public static void Track(Rect track, float at, Color c, bool hot)
    {
        UI.Fill(Grow(track, 4f), Ink);
        UI.Fill(track, Night);
        UI.Fill(new Rect(track.x, track.y, at - track.x, track.height), c);
        UI.Fill(new Rect(track.x, track.y, at - track.x, 4f), UI.Alpha(Color.white, 0.4f));
        var knob = new Rect(at - 8f, track.center.y - 16f, 16f, 32f);
        UI.Fill(Grow(knob, 4f), Ink);
        UI.Fill(knob, Color.white);
        if (hot) Ring(knob, 4f, 4f, Gold);
        else UI.Fill(new Rect(knob.x, knob.yMax - 6f, knob.width, 6f), Mist);
    }

    /// <summary>How far something has come, t from 0 to 1.</summary>
    public static void Bar(Rect r, float t, Color c)
    {
        UI.Fill(r, Color.white);
        UI.Fill(Grow(r, -3f), Ink);
        var full = Grow(r, -5f);
        full.width = Mathf.Round(full.width * Mathf.Clamp01(t));
        if (full.width < 1f) return;
        UI.Fill(full, c);
        UI.Fill(new Rect(full.x, full.y, full.width, Mathf.Max(2f, full.height * 0.3f)), UI.Alpha(Color.white, 0.4f));
    }

    /// <summary>A key on a keyboard, or a button on a gamepad.</summary>
    public static void Key(Rect r, string label, int size, Color back, Color ink)
    {
        const float edge = 3f, lip = 4f;
        UI.Fill(r, Ink);
        var top = Grow(r, -edge);
        UI.Fill(top, Color.Lerp(back, Ink, 0.45f));
        top.height -= lip;
        UI.Fill(top, back);
        UI.Pixels(top, label, size, ink);
    }

    public static float KeyWidth(string label, int size) => Mathf.Max(size * 1.15f, UI.MeasurePixels(label, size) + size * 0.7f);

    /// <summary>A player's number on their colour.</summary>
    public static void Badge(Rect r, int p, int size) => Badge(r, (p + 1).ToString(), Team[p], size);

    public static void Badge(Rect r, string sign, Color back, int size)
    {
        UI.Fill(r, back);
        UI.Blocks(r, sign, size, Color.white);
    }

    // ------------------------------------------------------------------ shapes

    /// <summary>turn: in quarters, clockwise from pointing up. size: how wide it is.</summary>
    public static void Arrow(Vector2 centre, float size, int turn, Color c)
    {
        const int steps = 4;
        float thick = size * 0.5f / steps * 1.1f;
        for (int i = 0; i < steps; i++)
        {
            // From its tip to its foot, a step at a time.
            float half = size / 2f * (i + 1f) / steps, off = (i - steps / 2f) * thick;
            UI.Fill(turn == 0 ? new Rect(centre.x - half, centre.y + off, half * 2f, thick) : turn == 2 ? new Rect(centre.x - half, centre.y - off - thick, half * 2f, thick)
                : turn == 3 ? new Rect(centre.x + off, centre.y - half, thick, half * 2f) : new Rect(centre.x - off - thick, centre.y - half, thick, half * 2f), c);
        }
    }

    static readonly Dictionary<int, Texture2D> discs = new Dictionary<int, Texture2D>();

    /// <summary>A round thing out of squares of about 4.</summary>
    public static void Disc(Vector2 centre, float radius, Color c, float dot = 4f)
    {
        int n = Mathf.Clamp(Mathf.RoundToInt(radius * 2f / dot), 3, 96);
        if (!discs.TryGetValue(n, out var t) || t == null)
        {
            float middle = (n - 1) / 2f, reach = n * n / 4f;
            discs[n] = t = Dots(n, n, (x, y) => (x - middle) * (x - middle) + (y - middle) * (y - middle) <= reach ? Color.white : Color.clear);
        }
        UI.Image(new Rect(centre.x - radius, centre.y - radius, radius * 2f, radius * 2f), t, c);
    }

    static readonly string[] suitArt =
    {
        ".##...##.|####.####|#########|#########|#########|.#######.|..#####..|...###...|....#....",
        "....#....|...###...|..#####..|.#######.|#########|#########|####.####|.##.#.##.|...###...",
        "....#....|...###...|..#####..|.#######.|#########|.#######.|..#####..|...###...|....#....",
        "...###...|..#####..|..#####..|.##.#.##.|####.####|#########|####.####|.##.#.##.|...###...",
    };
    static readonly Texture2D[] suits = new Texture2D[4];

    /// <summary>What's on a card: a heart, a spade, a diamond or a club, 9 squares wide and high.</summary>
    public static void Suit(Vector2 centre, float size, int suit, Color c)
    {
        if (suits[suit] == null)
        {
            var rows = suitArt[suit].Split('|');
            suits[suit] = Dots(9, 9, (x, y) => rows[8 - y][x] == '#' ? Color.white : Color.clear);
        }
        UI.Image(new Rect(centre.x - size / 2f, centre.y - size / 2f, size, size), suits[suit], c);
    }

    /// <summary>A check mark, 7 squares wide and 5 high.</summary>
    public static void Check(Vector2 centre, float size, Color c)
    {
        float dot = size / 7f, x = centre.x - size / 2f, y = centre.y - dot * 3f;
        for (int i = 0; i < 7; i++) UI.Fill(new Rect(x + i * dot, y + (i < 3 ? i + 2f : 6f - i) * dot, dot + 0.5f, dot * 2f), c);
    }

    /// <summary>How complex a game is: three bars like those for a signal, on a dark ground, of which 1 to 3 are lit. tier: 0 to 2. r is as wide as it's high.</summary>
    public static void Bars(Rect r, int tier)
    {
        UI.Fill(r, Ink);
        float dot = r.height / 14f; // each bar is 3 wide, with 1 between them, and they're 3, 6 and 10 high
        for (int i = 0; i < 3; i++)
        {
            float high = (i == 0 ? 3f : i == 1 ? 6f : 10f) * dot;
            UI.Fill(new Rect(r.x + (1.5f + i * 4f) * dot, r.yMax - 2f * dot - high, 3f * dot, high), i <= tier ? Color.white : Hue(0x6b5a9c));
        }
    }

    /// <summary>An exclamation mark, 9 squares high: the font's own sits to one side.</summary>
    public static void Bang(Vector2 centre, float height, Color c)
    {
        float dot = height / 9f, x = centre.x - dot * 1.5f, y = centre.y - height / 2f;
        UI.Fill(new Rect(x, y, dot * 3f, dot * 4f), c);
        UI.Fill(new Rect(x + dot * 0.5f, y + dot * 4f, dot * 2f, dot * 2f), c);
        UI.Fill(new Rect(x, y + dot * 7f, dot * 3f, dot * 2f), c);
    }

    /// <summary>A gamepad's height, for a width of 1.</summary>
    public const float PadHeight = 0.68f;

    /// <summary>The outline of a gamepad, filled in.</summary>
    public static void PadBody(Rect r, Color c)
    {
        const int across = 60;
        int high = Mathf.RoundToInt(across * PadHeight);
        if (pad == null) pad = Dots(across, high, (x, y) => InPad(Mathf.Abs((x + 0.5f) / across - 0.5f), (y + 0.5f) / high * PadHeight) ? Color.white : Color.clear);
        UI.Image(r, pad, c);
    }

    /// <summary>Half of it: the middle, a round shoulder, and a grip that gets thinner towards its end. They melt into each other. x from the middle, y up.</summary>
    static bool InPad(float x, float y)
    {
        float Blend(float a, float b, float soft) { float t = Mathf.Clamp01(0.5f + 0.5f * (b - a) / soft); return Mathf.Lerp(b, a, t) - soft * t * (1f - t); }
        Vector2 at = new Vector2(x, y), from = new Vector2(0.3f, 0.42f), along = new Vector2(0.105f, -0.325f);
        float middle = new Vector2(Mathf.Max(x - 0.2f, 0f), Mathf.Max(Mathf.Abs(y - 0.435f) - 0.085f, 0f)).magnitude - 0.13f;
        float shoulder = (at - new Vector2(0.27f, 0.47f)).magnitude - 0.19f, down = Mathf.Clamp01(Vector2.Dot(at - from, along) / along.sqrMagnitude);
        float grip = (at - from - along * down).magnitude - Mathf.Lerp(0.18f, 0.078f, down);
        return Blend(Blend(middle, shoulder, 0.06f), grip, 0.05f) < 0f;
    }

    static readonly string[] Skulls =
    {
        "....########....",
        "..############..",
        ".##############.",
        ".##############.",
        "################",
        "################",
        "##oooo####oooo##",
        "##oooo####oooo##",
        "##oooo####oooo##",
        "###oo##oo##oo###",
        "######oooo######",
        ".##############.",
        "...##########...",
        "...##o#oo#o##...",
        "...##o#oo#o##...",
        "....#o#oo#o#....",
    };

    static readonly string[] Snakes =
    {
        "....oooo........",
        "...o####o.......",
        "..o#o##o#o......",
        "..o######o......",
        "...o####o.......",
        "r.r.o##o........",
        ".rrro##o........",
        "....o##+o.......",
        ".....o##+oo.....",
        "......o###+oo.o.",
        "...oooooo###+o#o",
        "..o####+oo###o#o",
        "..o###########o.",
        "...oooooooooo...",
    };

    /// <summary>For somebody who can't be trusted.</summary>
    public static void Snake(Rect r)
    {
        Pictures();
        UI.Image(r, snake);
    }

    /// <summary>What there is to eat in the kitchen, in the order of the menu.</summary>
    static readonly string[][] Snacks =
    {
        new[]
        {
            "................",
            "..oooooooooooo..",
            ".occcccccccccco.",
            "occCcccccCccccco",
            ".oyyyyyyyyyyyyo.",
            ".oyrryyyyyyyyyo.",
            "..orrryyyyrryo..",
            "..oyrryyyrrrro..",
            "...oyyyyyrrro...",
            "...oyyyyyyyyo...",
            "....oyyrryyo....",
            "....oyrrrryo....",
            ".....oyrryo.....",
            ".....oyyyYo.....",
            "......oyyo......",
            ".......oo.......",
        },
        new[]
        {
            "................",
            "..........ooo...",
            ".........owwwo..",
            ".........owwwwo.",
            "........oowwwwo.",
            ".......owwwoooo.",
            "...ooooowwo.....",
            "..orrrRroo......",
            ".orRRrrrro......",
            "orRYRrrrrro.....",
            "orRRrrrrrro.....",
            "orrrrrrCrro.....",
            "orrrCrrrro......",
            ".orrrrrro.......",
            "..oooooo........",
            "................",
        },
        new[]
        {
            "................",
            "................",
            ".....oooooo.....",
            "...oocYccccoo...",
            "..ocYYcccccCco..",
            ".ocYccccccccCco.",
            ".occcccooccccCo.",
            "occcccoowoccccCo",
            "occccowowwoccCCo",
            "occCCo.owrwoCCCo",
            ".oCCo..owwrwoCo.",
            "..oo....owwrwoo.",
            ".........owwrwo.",
            "..........owwwo.",
            "...........ooo..",
            "................",
        },
        new[]
        {
            ".....oooooo.....",
            "....owwwwwwo....",
            "...ommmoommmo...",
            "...oPPPPPPPPo...",
            "...opppppppPo...",
            "...opPpppppPo...",
            "...oppppPppPo...",
            "...owwwwwwwwo...",
            "...owpwwpwpwo...",
            "...owwwwwwwwo...",
            "...opppppppPo...",
            "...opppPpppPo...",
            "...opPpppppPo...",
            "...oppppppppo...",
            "....owwwwwwo....",
            ".....oooooo.....",
        },
        new[]
        {
            "................",
            ".....oooooo.....",
            "...ooyyYyyyoo...",
            "..oyYyyyyYyyyo..",
            ".oyyyCyyyyyCyyo.",
            ".oyCyyyYyCyyyyo.",
            "oyyyyyCyyyyyYyyo",
            "oooooooooooooooo",
            "obBBbbbbbbbbbbbo",
            ".obBbbbbbbbbbbo.",
            ".obBbbwwwwbbbbo.",
            "..obBbbbbbbbbo..",
            "..obbbbbbbbbbo..",
            "...obbbbbbbbo...",
            "....oooooooo....",
            "................",
        },
        new[]
        {
            "................",
            "...........ooo..",
            ".........oocYco.",
            ".......oocYYYco.",
            ".....oocYyyYcCo.",
            "....ocYygyYYcCo.",
            "...ocYyyYyycCo..",
            "..ocYyyYygycCo..",
            "..ocYgyyYycCo...",
            ".ocYyyYyyycCo...",
            ".ocYyygyycCo....",
            ".ocYYyyycCo.....",
            ".occYcccCo......",
            "..oCCCCoo.......",
            "...oooo.........",
            "................",
        },
    };

    static readonly Texture2D[] snacks = new Texture2D[Snacks.Length];

    /// <summary>Something to eat. there: 1, or less for one that's gone.</summary>
    public static void Snack(Rect r, Den.Sim.Food food, float there = 1f)
    {
        int i = (int)food - 1;
        if (i < 0 || i >= Snacks.Length) return;
        if (snacks[i] == null) snacks[i] = Dots(16, 16, (x, y) => Snacks[i][15 - y][x] switch { 'o' => Ink, 'c' => Hue(0xe0a04a), 'C' => Hue(0xb06a2a), 'y' => Gold, 'Y' => Hue(0xffef9a), 'r' => Red, 'R' => Hue(0xff7a5c), 'w' => Color.white, 'p' => Team[3], 'P' => TeamInk[3], 'g' => Green, 'b' => Team[1], 'B' => TeamInk[1], 'm' => Mist, _ => Color.clear });
        UI.Image(r, snacks[i], there);
    }

    /// <summary>A skull, each half in its own colour.</summary>
    public static void Skull(Rect r, Color left, Color right)
    {
        Pictures();
        var was = GUI.color;
        for (int i = 0; i < 2; i++)
        {
            GUI.color = i == 0 ? left : right;
            GUI.DrawTextureWithTexCoords(new Rect(r.x + i * r.width / 2f, r.y, r.width / 2f, r.height), skull, new Rect(i * 0.5f, 0f, 0.5f, 1f));
        }
        GUI.color = was;
    }
}
