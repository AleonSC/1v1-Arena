using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Small immediate-mode UI kit on top of IMGUI: rounded panels, outlined text, slanted buttons, bars.
/// Call UI.Begin() at the top of OnGUI; everything is then laid out on a virtual 1080-pixel-tall
/// screen (UI.W x UI.H) and scaled to the real resolution.
/// Every button and slider can also be reached with the keyboard or a gamepad: see MoveFocus / Submit.
/// </summary>
public static class UI
{
    public static readonly Color Dark = new Color(0.07f, 0.08f, 0.11f, 0.92f);
    public static readonly Color Mid = new Color(0.16f, 0.18f, 0.24f, 0.95f);
    public static readonly Color Accent = new Color(1f, 0.78f, 0.25f);
    public static readonly Color Muted = new Color(0.72f, 0.75f, 0.82f);
    public static readonly Color Danger = new Color(1f, 0.32f, 0.27f);
    /// <summary>A button at rest, and the lettering on one that's lit up.</summary>
    public static readonly Color Ink = new Color(0.05f, 0.06f, 0.09f);
    /// <summary>A button at rest on a dark card, where Ink wouldn't show.</summary>
    public static readonly Color Raised = new Color(0.2f, 0.225f, 0.31f);

    /// <summary>How far slabs, and the slash behind the menus, lean to the right for every unit up.</summary>
    public const float Lean = 1f / 6f;

    public static float Scale => Screen.height / 1080f;
    public static float W => Screen.width / Scale;
    public const float H = 1080f;

    static Texture2D roundBig, roundSmall, circle, vignette, spatter, scope, glow, slant, triangle, fang, tick, heart, gash, splat, cartridge, cartridgeTip, cartridgeShape;
    static Font titleFont, noteFont, pixelFont, blockFont, comicFont, handFont, captionFont, filmFont, filmTitleFont, signFont, tomeFont, tomeBoldFont, tomeTitleFont;
    static GUIStyle panelBig, panelSmall, cornerStyle, fieldStyle;
    static readonly Dictionary<int, GUIStyle> textStyles = new Dictionary<int, GUIStyle>();

    public static void Begin()
    {
        Init();
        GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
        TrackFocus();
    }

    /// <summary>Shrink everything drawn from here on until at least `minWidth` fits across the window. Returns the new screen size.</summary>
    public static Vector2 Fit(float minWidth)
    {
        float s = Mathf.Min(Scale, Screen.width / minWidth);
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        return new Vector2(Screen.width / s, Screen.height / s);
    }

    static void Init()
    {
        if (roundBig != null) return;
        titleFont = Resources.Load<Font>("Fonts/DelaGothicOne-Regular");
        noteFont = Resources.Load<Font>("Fonts/Outfit-SemiBold");
        pixelFont = Resources.Load<Font>("Fonts/Jersey10-Regular");
        blockFont = Resources.Load<Font>("Fonts/PressStart2P-Regular");
        comicFont = Resources.Load<Font>("Fonts/Bangers-Regular");
        handFont = Resources.Load<Font>("Fonts/GochiHand-Regular");
        captionFont = Resources.Load<Font>("Fonts/ComicNeue-Bold");
        filmFont = Resources.Load<Font>("Fonts/Federant-Regular");
        filmTitleFont = Resources.Load<Font>("Fonts/NewRocker-Regular");
        signFont = Resources.Load<Font>("Fonts/BarlowCondensed-SemiBold");
        tomeFont = Resources.Load<Font>("Fonts/Grenze-Medium");
        tomeBoldFont = Resources.Load<Font>("Fonts/Grenze-Bold");
        tomeTitleFont = Resources.Load<Font>("Fonts/GrenzeGotisch-Bold");
        roundBig = Rounded(64, 18);
        roundSmall = Rounded(24, 8);
        circle = Rounded(256, 128, true);
        vignette = Vignette(128);
        spatter = Spatter(256);
        scope = ScopeLens(640);
        cartridge = CartridgePicture(0); cartridgeTip = CartridgePicture(1); cartridgeShape = CartridgePicture(2);
        glow = Mask(128, 128, (x, y) => Mathf.SmoothStep(1f, 0f, new Vector2(x - 0.5f, y - 0.5f).magnitude * 2f));
        slant = Mask(256, 512, (x, y) => (y - x) * 256f * 0.9f + 0.5f); // GUI y runs down, texture y up
        triangle = Mask(256, 256, (x, y) => (0.5f * (1f - y) - Mathf.Abs(x - 0.5f)) * 256f);
        fang = Mask(128, 128, (x, y) => (0.5f * y - Mathf.Abs(x - 0.5f)) * 128f);
        tick = Mask(128, 128, (x, y) =>
        {
            float Line(Vector2 a, Vector2 b)
            {
                var p = new Vector2(x, y) - a;
                return (p - (b - a) * Mathf.Clamp01(Vector2.Dot(p, b - a) / (b - a).sqrMagnitude)).magnitude;
            }
            var elbow = new Vector2(0.4f, 0.24f);
            return (0.085f - Mathf.Min(Line(new Vector2(0.16f, 0.48f), elbow), Line(elbow, new Vector2(0.84f, 0.74f)))) * 128f;
        });
        heart = Mask(128, 128, (x, y) =>
        {
            float px = (x - 0.5f) * 2.5f, py = (y - 0.46f) * 2.5f, k = px * px + py * py - 1f;
            return 0.5f - (k * k * k - px * px * py * py * py) * 26f;
        });
        // Uneven but the same every time: smooth steps between made-up numbers.
        float Rough(float t)
        {
            int k = Mathf.FloorToInt(t);
            float a = Mathf.Repeat(Mathf.Sin(k * 12.9898f) * 4375.85f, 1f), b = Mathf.Repeat(Mathf.Sin((k + 1) * 12.9898f) * 4375.85f, 1f);
            return Mathf.SmoothStep(a, b, t - k);
        }
        // A claw's cut: bowed, pointed at both ends and torn along its edges.
        gash = Mask(128, 512, (x, y) =>
        {
            float thick = 0.17f * Mathf.Pow(Mathf.Sin(y * Mathf.PI), 0.75f), off = x - 0.36f - 0.28f * Mathf.Sin(y * Mathf.PI), at = off < 0f ? y : y + 7f;
            return (thick * (0.55f + 0.4f * Rough(at * 8f) + 0.22f * Rough(at * 27f) + 0.1f * Rough(at * 70f)) - Mathf.Abs(off)) * 90f;
        });
        // A splash: drops that have run together, and smaller ones thrown out around them.
        var drops = new Vector3[34];
        for (int i = 0; i < drops.Length; i++)
        {
            float turn = i * 2.39996f, r1 = Rough(i * 3f + 0.5f), r2 = Rough(i * 5f + 90.5f);
            bool thrown = i >= 12;
            float far = thrown ? 0.24f + 0.22f * r1 : 0.06f + 0.17f * r1, size = thrown ? 0.004f + 0.022f * r2 * r2 : 0.016f + 0.042f * r2 * r2;
            drops[i] = new Vector3(0.5f + Mathf.Cos(turn) * far, 0.5f + Mathf.Sin(turn) * far, size);
        }
        splat = Mask(256, 256, (x, y) =>
        {
            float sum = 0f;
            foreach (var d in drops) sum += d.z * d.z / Mathf.Max((x - d.x) * (x - d.x) + (y - d.y) * (y - d.y), 1e-5f);
            return (sum - 1f) * 6f;
        });
        panelBig = new GUIStyle { border = new RectOffset(20, 20, 20, 20) };
        panelBig.normal.background = roundBig;
        panelSmall = new GUIStyle { border = new RectOffset(10, 10, 10, 10) };
        panelSmall.normal.background = roundSmall;
        cornerStyle = new GUIStyle { border = new RectOffset(20, 20, 20, 20) };
        cornerStyle.normal.background = Mask(64, 64, (x, y) =>
        {
            float px = x * 64f, py = y * 64f;
            return Vector2.Distance(new Vector2(px, py), new Vector2(Mathf.Clamp(px, 18f, 46f), Mathf.Clamp(py, 18f, 46f))) - 17.5f;
        });
    }

    /// <summary>White texture whose alpha is `alpha(x, y)`, with x and y in 0..1 from the bottom left.</summary>
    static Texture2D Mask(int width, int height, System.Func<float, float, float> alpha)
    {
        var t = new Texture2D(width, height, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(alpha((x + 0.5f) / width, (y + 0.5f) / height))));
        t.Apply();
        return t;
    }

    static Texture2D Rounded(int size, int radius, bool mips = false)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, mips) { filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius), cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(radius - d + 0.5f)));
            }
        t.Apply();
        return t;
    }

    static Texture2D Vignette(int size)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x / (size - 1f) - 0.5f, y / (size - 1f) - 0.5f).magnitude * 2f; // 0 centre, ~1.4 corners
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.35f, d))));
            }
        t.Apply();
        return t;
    }

    /// <summary>Drops and smears, crowding together towards the edges.</summary>
    static Texture2D Spatter(int size)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (size - 1f), v = y / (size - 1f), d = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
                float blots = Mathf.PerlinNoise(u * 7f + 3f, v * 7f + 9f) * 0.5f + Mathf.PerlinNoise(u * 19f, v * 19f + 40f) * 0.32f + Mathf.PerlinNoise(u * 47f + 70f, v * 47f) * 0.18f;
                float wet = blots + (d - 1.08f) * 0.75f;
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.58f, wet)) * Mathf.Lerp(0.65f, 1f, Mathf.InverseLerp(0.55f, 0.85f, wet))));
            }
        t.Apply();
        return t;
    }

    // ---------------------------------------------------------------- drawing

    /// <summary>tight: with the corners of a small one, however big it is.</summary>
    public static void Panel(Rect r, Color c, bool tight = false)
    {
        if (Event.current.type != EventType.Repaint) return;
        var old = GUI.color; GUI.color = c;
        (tight || r.height < 44f || r.width < 44f ? panelSmall : panelBig).Draw(r, false, false, false, false);
        GUI.color = old;
    }

    /// <summary>A picture in its own colours.</summary>
    public static void Image(Rect r, Texture picture, float alpha = 1f) => Tex(r, picture, new Color(1f, 1f, 1f, alpha));

    public static void Fill(Rect r, Color c) => Tex(r, Texture2D.whiteTexture, c);
    public static void Circle(Rect r, Color c) => Tex(r, circle, c);
    public static void Circle(Vector2 centre, float radius, Color c) => Circle(new Rect(centre.x - radius, centre.y - radius, radius * 2, radius * 2), c);
    public static void Vignette(Rect r, Color c) => Tex(r, vignette, c);
    /// <summary>Blood on the lens, thickest at the edges.</summary>
    public static void Spatter(Rect r, Color c) => Tex(r, spatter, c);
    /// <summary>Soft round light, brightest in the middle.</summary>
    public static void Glow(Vector2 centre, float radius, Color c) => Tex(new Rect(centre.x - radius, centre.y - radius, radius * 2, radius * 2), glow, c);
    public static void Glow(Rect r, Color c) => Tex(r, glow, c);
    /// <summary>The top-left half of a rect, cut from its top-right to its bottom-left corner.</summary>
    public static void Slant(Rect r, Color c) => Tex(r, slant, c);
    /// <summary>A rect with its left and right sides leaning over, as much as they do everywhere else.</summary>
    public static void Slab(Rect r, Color c)
    {
        float cut = r.height * Lean;
        var old = GUI.color; GUI.color = c;
        GUI.DrawTextureWithTexCoords(new Rect(r.x, r.y, cut, r.height), slant, new Rect(1f, 1f, -1f, -1f)); // the other half
        GUI.color = old;
        Fill(new Rect(r.x + cut, r.y, r.width - cut * 2f, r.height), c);
        Slant(new Rect(r.xMax - cut, r.y, cut, r.height), c);
    }
    /// <summary>The same with a slant of its own: how far its upper edge is to the right of its lower one, or to the left if that's below 0. `r` goes round all of it.</summary>
    public static void Slab(Rect r, Color c, float lean)
    {
        float cut = Mathf.Min(Mathf.Abs(lean), r.width * 0.5f);
        bool right = lean >= 0f;
        var old = GUI.color; GUI.color = c;
        GUI.DrawTextureWithTexCoords(new Rect(r.x, r.y, cut, r.height), slant, right ? new Rect(1f, 1f, -1f, -1f) : new Rect(1f, 0f, -1f, 1f));
        GUI.DrawTextureWithTexCoords(new Rect(r.xMax - cut, r.y, cut, r.height), slant, right ? new Rect(0f, 0f, 1f, 1f) : new Rect(0f, 1f, 1f, -1f));
        GUI.color = old;
        Fill(new Rect(r.x + cut, r.y, r.width - cut * 2f, r.height), c);
    }
    /// <summary>Upward-pointing triangle filling a rect.</summary>
    public static void Triangle(Rect r, Color c) => Tex(r, triangle, c);

    /// <summary>The same, pointing down.</summary>
    public static void Fang(Rect r, Color c) => Tex(r, fang, c);
    /// <summary>A check mark, `size` wide.</summary>
    public static void Tick(Vector2 centre, float size, Color c) => Tex(new Rect(centre.x - size / 2f, centre.y - size / 2f, size, size), tick, c);
    /// <summary>A splash of something, cut off at the edges of `clip`.</summary>
    public static void Splat(Rect r, Rect clip, Color c)
    {
        var seen = Rect.MinMaxRect(Mathf.Max(r.xMin, clip.xMin), Mathf.Max(r.yMin, clip.yMin), Mathf.Min(r.xMax, clip.xMax), Mathf.Min(r.yMax, clip.yMax));
        if (seen.width <= 0f || seen.height <= 0f) return;
        var old = GUI.color; GUI.color = c;
        GUI.DrawTextureWithTexCoords(seen, splat, new Rect((seen.x - r.x) / r.width, (r.yMax - seen.yMax) / r.height, seen.width / r.width, seen.height / r.height));
        GUI.color = old;
    }
    /// <summary>One upright cut of a claw. Best four times as tall as it's wide.</summary>
    public static void Gash(Rect r, Color c) => Tex(r, gash, c);

    /// <summary>A heart `size` tall, with a dark edge and a glint.</summary>
    public static void Heart(Vector2 centre, float size, Color c)
    {
        Rect Box(Vector2 at, float s) => new Rect(at.x - s / 2f, at.y - s / 2f, s, s);
        Tex(Box(centre, size * 1.24f), heart, new Color(0f, 0f, 0f, 0.6f * c.a));
        Tex(Box(centre, size), heart, c);
        Glow(centre + new Vector2(-0.17f, -0.17f) * size, size * 0.17f, new Color(1f, 1f, 1f, 0.55f * c.a));
    }

    /// <summary>Paint over a rect's corners so whatever was drawn in it looks rounded like a Panel.</summary>
    public static void Corners(Rect r, Color c)
    {
        if (Event.current.type != EventType.Repaint) return;
        var old = GUI.color; GUI.color = c;
        cornerStyle.Draw(r, false, false, false, false);
        GUI.color = old;
    }

    /// <summary>Looking through a rifle scope: the dark tube around a round view, with fine crosshairs and range ticks.</summary>
    public static void Scope(Rect view)
    {
        float size = Mathf.Min(view.width, view.height) * 0.98f, left = view.center.x - size / 2f, top = view.center.y - size / 2f;
        Fill(new Rect(view.x, view.y, left - view.x + 1f, view.height), Color.black);
        Fill(new Rect(left + size - 1f, view.y, view.xMax - left - size + 1f, view.height), Color.black);
        Fill(new Rect(left, view.y, size, top - view.y + 1f), Color.black);
        Fill(new Rect(left, top + size - 1f, size, view.yMax - top - size + 1f), Color.black);
        Tex(new Rect(left, top, size, size), scope, Color.white);

        var ink = new Color(0.02f, 0.02f, 0.03f, 0.92f);
        float cx = view.center.x, cy = view.center.y, half = size * 0.435f, thick = size * 0.27f;
        const float gap = 9f; // the middle stays clear around the lit dot
        for (int k = 0; k < 4; k++)
        {
            float dx = k == 0 ? 1f : k == 1 ? -1f : 0f, dy = k == 2 ? 1f : k == 3 ? -1f : 0f;
            void Line(float from, float to, float wide) =>
                Fill(new Rect(cx + Mathf.Min(dx * from, dx * to) - (dx == 0f ? wide / 2f : 0f), cy + Mathf.Min(dy * from, dy * to) - (dy == 0f ? wide / 2f : 0f), dx == 0f ? wide : to - from, dy == 0f ? wide : to - from), ink);
            Line(gap, thick, 1.5f);
            Line(thick, thick + 7f, 3f); // the posts end in a step
            Line(thick + 7f, half, 7f);
            for (int i = 1; i <= 5; i++)
            {
                float at = thick * i / 6f;
                Circle(new Vector2(cx + dx * at, cy + dy * at), 2.6f, ink);
                if (dy > 0f) Fill(new Rect(cx - 10f + i, cy + at - 0.6f, 20f - i * 2f, 1.2f), ink); // drop marks get narrower
            }
        }
        Circle(new Vector2(cx, cy), 5f, new Color(1f, 0.15f, 0.1f, 0.22f));
        Circle(new Vector2(cx, cy), 2.2f, new Color(1f, 0.2f, 0.12f));
    }

    /// <summary>The inside of the scope's tube, shading into its edge, and the coated lens with a glare on it.</summary>
    static Texture2D ScopeLens(int size)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) / size - 0.5f, py = (y + 0.5f) / size - 0.5f, r = Mathf.Sqrt(px * px + py * py), up = py / Mathf.Max(r, 0.001f);
                // Dark at the rim, with a breath of violet from the lens coating just inside it.
                float dark = Mathf.SmoothStep(0f, 1f, (r - 0.33f) / 0.115f);
                var c = Color.Lerp(new Color(0.24f, 0.16f, 0.42f, 0.16f * Mathf.Clamp01((r - 0.3f) / 0.1f)), new Color(0.004f, 0.004f, 0.008f, 1f), dark * dark);
                // Glare: a thin crescent of sky at the top left.
                float glare = Mathf.Clamp01(1f - Mathf.Abs(r - 0.375f) / 0.012f) * Mathf.Clamp01((-px * 0.75f + py * 0.66f) / Mathf.Max(r, 0.001f) * 3.4f - 2.4f);
                c = Color.Lerp(c, new Color(0.7f, 0.82f, 1f, 1f), glare * 0.3f);
                // Rings of the tube.
                float tube = Mathf.Clamp01((r - 0.441f) * size * 0.7f);
                float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.449f) / 0.004f) * 0.5f + Mathf.Clamp01(1f - Mathf.Abs(r - 0.472f) / 0.014f) * 0.32f;
                float shine = 0.05f + ring * (0.25f + 0.75f * Mathf.Clamp01(up * 0.6f + 0.4f)) * 0.3f;
                shine *= Mathf.Clamp01((0.5f - r) / 0.02f);
                c = Color.Lerp(c, new Color(shine * 0.92f, shine * 0.95f, shine * 1.05f, 1f), tube);
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }

    /// <summary>A cartridge, standing up. `spent`: only its outline is left.</summary>
    public static void Cartridge(Rect r, Color tip, bool spent)
    {
        var old = GUI.color;
        GUI.color = spent ? new Color(1f, 1f, 1f, 0.13f) : Color.white;
        GUI.DrawTexture(r, spent ? cartridgeShape : cartridge);
        if (!spent) { GUI.color = tip; GUI.DrawTexture(r, cartridgeTip); }
        GUI.color = old;
    }

    /// <summary>How far x (-1..1) is inside a cartridge at height y (0..1), and whether that is the bullet.</summary>
    static float CartridgeInside(float x, float y, out bool bullet)
    {
        bullet = y > 0.7f;
        float wide = y < 0.05f ? 0.94f : y < 0.09f ? 0.72f : y < 0.55f ? 0.94f : y < 0.64f ? Mathf.Lerp(0.94f, 0.62f, (y - 0.55f) / 0.09f) : y < 0.7f ? 0.62f : 0.54f * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((y - 0.7f) / 0.3f, 2f)));
        return wide - Mathf.Abs(x);
    }

    /// <summary>kind: 0 the brass, 1 just the bullet in grey (to be tinted), 2 the outline filled with white.</summary>
    static Texture2D CartridgePicture(int kind)
    {
        const int w = 64, h = 192;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float px = ((x + 0.5f) / w * 2f - 1f) * 1.06f, py = (y + 0.5f) / h, inside = Mathf.Clamp01(CartridgeInside(px, py, out bool bullet) * w * 0.5f);
                float light = 0.5f + 0.5f * Mathf.Exp(-Mathf.Pow((px + 0.35f) / 0.28f, 2f)) + 0.12f * Mathf.Exp(-Mathf.Pow((px - 0.6f) / 0.15f, 2f)) - 0.25f * Mathf.Clamp01(px);
                if (py > 0.05f && py < 0.09f || py > 0.69f && py < 0.7f) light *= 0.55f;
                var c = kind == 2 ? Color.white : kind == 1 ? new Color(light, light, light) : new Color(light, light * 0.76f, light * 0.33f);
                c.a = kind == 1 && !bullet ? 0f : inside;
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }

    /// <summary>A dotted X on the crosshair when a shot lands. kind: 0 body, 1 head, 2 kill.</summary>
    public static void HitMarker(Vector2 centre, float left, float kind)
    {
        if (left <= 0f) return;
        var c = Alpha(kind >= 2f ? Danger : kind >= 1f ? Accent : Color.white, Mathf.Clamp01(left / 0.12f));
        float dot = kind >= 1f ? 3.4f : 2.4f;
        for (int k = 0; k < 4; k++)
            for (int step = 0; step < 5; step++)
            {
                float reach = 12f + step * 3.5f;
                Circle(centre + new Vector2(k % 2 == 0 ? reach : -reach, k < 2 ? reach : -reach), dot, c);
            }
    }

    /// <summary>Red arc around the crosshair on the side damage came from (degrees clockwise, 0 = ahead).</summary>
    public static void HurtArc(Vector2 centre, float angle, float strength)
    {
        if (strength <= 0f) return;
        for (int k = -9; k <= 9; k++)
        {
            float a = (angle + k * 2.6f) * Mathf.Deg2Rad;
            Circle(centre + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 150f, 7f - Mathf.Abs(k) * 0.55f, Alpha(Danger, Mathf.Clamp01(strength) * 0.75f));
        }
    }

    public static void Image(Rect r, Texture t, Color c) => Tex(r, t, c);

    static void Tex(Rect r, Texture t, Color c)
    {
        var old = GUI.color; GUI.color = c;
        GUI.DrawTexture(r, t);
        GUI.color = old;
    }

    public static void Text(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool bold = true, int outline = 2)
    {
        var st = Style(size, align, bold ? Lettering.Bold : Lettering.Regular);
        var old = GUI.color;
        if (outline > 0)
        {
            GUI.color = new Color(0, 0, 0, color.a * 0.75f);
            string plain = StripTags(text);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (dx != 0 || dy != 0)
                        GUI.Label(new Rect(r.x + dx * outline, r.y + dy * outline, r.width, r.height), plain, st);
        }
        GUI.color = color;
        GUI.Label(r, text, st);
        GUI.color = old;
    }

    public static void Text(Rect r, string text, int size) => Text(r, text, size, Color.white);

    /// <summary>How wide a single line of text comes out.</summary>
    public static float Measure(string text, int size, bool bold) => Style(size, TextAnchor.UpperLeft, bold ? Lettering.Bold : Lettering.Regular).CalcSize(new GUIContent(text)).x;

    /// <summary>That size, or as much smaller as bold text has to be to stay within a width: a key that was moved can have a long name.</summary>
    public static int Fits(string text, float width, int size)
    {
        while (text.Length > 1 && size > 9 && Measure(text, size, true) > width) size--;
        return size;
    }
    /// <summary>How tall text is once it's wrapped to `width`.</summary>
    public static float TextHeight(string text, float width, int size, bool bold) => Style(size, TextAnchor.UpperLeft, bold ? Lettering.Bold : Lettering.Regular).CalcHeight(new GUIContent(text), width);

    /// <summary>One line of the heavy, slanted lettering that goes on buttons.</summary>
    public static void Title(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
    {
        r.y -= size * 0.07f; // the font's capitals sit below the middle of its line
        Line(r, text, Style(size, align, Lettering.Title), color);
    }

    public static float MeasureTitle(string text, int size) => Style(size, TextAnchor.UpperLeft, Lettering.Title).CalcSize(new GUIContent(text)).x;

    /// <summary>The same lettering, upright.</summary>
    public static void Heavy(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
    {
        r.y -= size * 0.07f;
        Line(r, text, Style(size, align, Lettering.Heavy), color);
    }
    public static float MeasureHeavy(string text, int size) => Style(size, TextAnchor.UpperLeft, Lettering.Heavy).CalcSize(new GUIContent(text)).x;

    /// <summary>One line of the narrow lettering that's on machines and road signs.</summary>
    public static void Sign(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
    {
        r.y -= size * 0.05f;
        Line(r, text, Style(size, align, Lettering.Sign), color);
    }
    public static float MeasureSign(string text, int size) => Style(size, TextAnchor.UpperLeft, Lettering.Sign).CalcSize(new GUIContent(text)).x;

    /// <summary>One line of the plainer lettering that goes under it.</summary>
    public static void Note(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft) => Line(r, text, Style(size, align, Lettering.Note), color);

    public static float MeasureNote(string text, int size) => Style(size, TextAnchor.UpperLeft, Lettering.Note).CalcSize(new GUIContent(text)).x;

    /// <summary>The same for more than a line: it's wrapped to the width of `r`.</summary>
    public static void NoteText(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.UpperLeft) => Line(r, text, Style(size, align, Lettering.NoteText), color);

    /// <summary>One line of the menus' pixel lettering. Capitals are about half as tall as `size`, and it looks its best at 19, 28, 37 and 56.</summary>
    public static void Pixels(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter) => Line(r, text, Style(size, align, Lettering.Pixels), color);
    public static float MeasurePixels(string text, int size) => Style(size, TextAnchor.UpperLeft, Lettering.Pixels).CalcSize(new GUIContent(text)).x;

    /// <summary>The same for more than a line: it's wrapped to the width of `r`.</summary>
    public static void PixelText(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.UpperLeft) => Line(r, text, Style(size, align, Lettering.PixelText), color);
    public static float PixelHeight(string text, float width, int size) => Style(size, TextAnchor.UpperLeft, Lettering.PixelText).CalcHeight(new GUIContent(text), width);

    /// <summary>The heavier kind, for its titles and numbers: every letter is as wide as it's tall.</summary>
    public static void Blocks(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
    {
        r.y += size * 0.06f; // its capitals sit above the middle of its line
        Line(r, text, Style(size, align, Lettering.Blocks), color);
    }

    /// <summary>One line of a comic's lettering, capitals only, with a line of ink around it.</summary>
    public static void Comic(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, float line = 0f)
    {
        r.y += size * 0.03f;
        var style = Style(size, align, Lettering.Comic);
        int round = line > 5f ? 12 : 8;
        for (int i = 0; line > 0f && i < round; i++)
        {
            float a = i * 2f * Mathf.PI / round;
            Line(new Rect(r.x + Mathf.Cos(a) * line, r.y + Mathf.Sin(a) * line, r.width, r.height), text, style, new Color(0.055f, 0.03f, 0.12f, color.a));
        }
        Line(r, text, style, color);
    }
    public static float MeasureComic(string text, int size) => Style(size, TextAnchor.UpperLeft, Lettering.Comic).CalcSize(new GUIContent(text)).x;

    /// <summary>One line in the smaller lettering of a comic's captions.</summary>
    public static void Caption(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter) => Line(r, text, Style(size, align, Lettering.Caption), color);
    public static float MeasureCaption(string text, int size) => Style(size, TextAnchor.UpperLeft, Lettering.Caption).CalcSize(new GUIContent(text)).x;

    /// <summary>One line in somebody's handwriting, with the colour of the paper round it so that it can be read on top of a drawing.</summary>
    public static void Hand(Rect r, string text, int size, Color color, Color paper, TextAnchor align = TextAnchor.MiddleCenter, float line = 4f)
    {
        var style = Style(size, align, Lettering.Hand);
        for (int i = 0; line > 0f && i < 12; i++)
        {
            float a = i * Mathf.PI / 6f;
            Line(new Rect(r.x + Mathf.Cos(a) * line, r.y + Mathf.Sin(a) * line, r.width, r.height), text, style, new Color(paper.r, paper.g, paper.b, paper.a * color.a));
        }
        Line(r, text, style, color);
    }
    public static float MeasureHand(string text, int size) => Style(size, TextAnchor.UpperLeft, Lettering.Hand).CalcSize(new GUIContent(text)).x;

    /// <summary>One line of an old film's lettering. big: the jagged kind of its title.</summary>
    public static void Film(Rect r, string text, int size, Color color, bool big, TextAnchor align = TextAnchor.MiddleCenter) => Line(r, text, Style(size, align, big ? Lettering.FilmTitle : Lettering.Film), color);
    public static float MeasureFilm(string text, int size, bool big) => Style(size, TextAnchor.UpperLeft, big ? Lettering.FilmTitle : Lettering.Film).CalcSize(new GUIContent(text)).x;

    /// <summary>One line out of an old book of rules. weight: 0 the text, 1 what matters, 2 the black letters of its titles.</summary>
    public static void Tome(Rect r, string text, int size, Color color, int weight = 0, TextAnchor align = TextAnchor.MiddleLeft) => Line(r, text, Style(size, align, Lettering.Tome + weight), color);
    public static float MeasureTome(string text, int size, int weight = 0) => Style(size, TextAnchor.UpperLeft, Lettering.Tome + weight).CalcSize(new GUIContent(text)).x;

    static void Line(Rect r, string text, GUIStyle style, Color color)
    {
        var old = GUI.color; GUI.color = color;
        GUI.Label(r, text, style);
        GUI.color = old;
    }

    enum Lettering { Regular, Bold, Title, Note, Pixels, PixelText, Blocks, Comic, NoteText, Hand, Caption, Film, FilmTitle, Heavy, Sign, Tome, TomeBold, TomeTitle }

    static GUIStyle Style(int size, TextAnchor align, Lettering lettering)
    {
        int key = size * 1024 + (int)align * 32 + (int)lettering;
        if (!textStyles.TryGetValue(key, out var st))
        {
            st = new GUIStyle(GUI.skin.label)
            {
                fontSize = size, alignment = align, richText = true, wordWrap = lettering < Lettering.Title || lettering == Lettering.PixelText || lettering == Lettering.NoteText, clipping = TextClipping.Overflow,
                fontStyle = lettering == Lettering.Bold ? FontStyle.Bold : lettering == Lettering.Title ? FontStyle.Italic : FontStyle.Normal,
            };
            if (lettering >= Lettering.Title)
                st.font = lettering switch { Lettering.Title => titleFont, Lettering.Note => noteFont, Lettering.NoteText => noteFont, Lettering.Blocks => blockFont, Lettering.Comic => comicFont, Lettering.Hand => handFont, Lettering.Caption => captionFont, Lettering.Film => filmFont, Lettering.FilmTitle => filmTitleFont, Lettering.Heavy => titleFont, Lettering.Sign => signFont, Lettering.Tome => tomeFont, Lettering.TomeBold => tomeBoldFont, Lettering.TomeTitle => tomeTitleFont, _ => pixelFont };
            st.normal.textColor = Color.white;
            textStyles[key] = st;
        }
        return st;
    }

    // ---------------------------------------------------------------- buttons & focus

    const string FieldName = "field";
    static readonly List<Rect> spots = new List<Rect>(); // everything that can be focused, in drawing order
    static readonly List<Rect> sliders = new List<Rect>(); // the ones among them that left and right adjust
    static Rect focus;
    static Vector2 lastMouse;
    static bool byKeys;       // the last input was keys or a gamepad, so show the focus instead of the mouse hover
    static bool focusFirst, submit, startTyping, stopTyping;
    static int nudge; // left or right was pressed on a slider
    static int typedFrame = -10;

    /// <summary>The player is typing in a text field, so keys aren't menu input.</summary>
    public static bool Typing => Time.frameCount - typedFrame <= 1;
    public static void StopTyping() => stopTyping = true;
    /// <summary>Into the text field that's drawn next, for whoever comes to it with keys other than a menu's. Call from OnGUI.</summary>
    public static void StartTyping() => startTyping = true;

    /// <summary>A new page opened: focus its first button.</summary>
    public static void FocusFirst() => focusFirst = true;

    /// <summary>Move the focus to the nearest button that way (x = right, y = down), or the slider it's on. Call from Update.</summary>
    public static void MoveFocus(int x, int y)
    {
        if (!ShowFocus()) return;
        if (x != 0 && sliders.Contains(focus)) { nudge = x; return; }
        var best = focus;
        float bestCost = float.MaxValue;
        foreach (var s in spots)
        {
            float ahead = x > 0 ? s.xMin - focus.xMax : x < 0 ? focus.xMin - s.xMax : y > 0 ? s.yMin - focus.yMax : focus.yMin - s.yMax;
            if (s == focus || ahead < -1f) continue;
            float aside = x != 0 ? Mathf.Max(s.yMin - focus.yMax, focus.yMin - s.yMax) : Mathf.Max(s.xMin - focus.xMax, focus.xMin - s.xMax);
            if (aside > Mathf.Max(ahead, 0f)) continue; // more sideways than forwards
            float offCentre = x != 0 ? Mathf.Abs(s.center.y - focus.center.y) : Mathf.Abs(Across(s) - Across(focus));
            float cost = ahead + Mathf.Max(0f, aside) * 4f + offCentre * 0.2f;
            if (cost < bestCost - 0.1f) { bestCost = cost; best = s; }
        }
        if (best == focus) return;
        focus = best;
        Sfx.PlayLocal(Sound.Click, 0.4f, 1.3f);
    }

    /// <summary>How far to the right something is, for rows that are set in or out to follow the slant.</summary>
    static float Across(Rect r) => r.center.x + r.center.y * Lean;

    /// <summary>Press the focused button. Call from Update; the button reports the click in the next OnGUI.</summary>
    public static void Submit()
    {
        if (ShowFocus()) submit = true;
    }

    /// <summary>The first key press after using the mouse only shows where the focus is. False if that's all it did.</summary>
    static bool ShowFocus()
    {
        bool lost = !spots.Contains(focus);
        if (byKeys && !lost) return true;
        byKeys = true;
        if (lost && spots.Count > 0) focus = spots[0];
        return false;
    }

    static void TrackFocus()
    {
        if (stopTyping || Event.current.type == EventType.MouseDown) GUIUtility.keyboardControl = 0; // clicking elsewhere leaves a text field
        stopTyping = false;
        if (Event.current.type != EventType.Repaint) return;
        spots.Clear();
        sliders.Clear();
        submit = false;
        nudge = 0;
        var mouse = Event.current.mousePosition;
        if ((mouse - lastMouse).sqrMagnitude > 4f) byKeys = false;
        lastMouse = mouse;
    }

    /// <summary>Is the mouse or the keyboard focus on this rect? Also makes it reachable by keys.</summary>
    static bool Hot(Rect r)
    {
        bool over = r.Contains(Event.current.mousePosition);
        if (Event.current.type == EventType.Repaint)
        {
            spots.Add(r);
            if (focusFirst || (over && !byKeys)) focus = r;
            focusFirst = false;
        }
        return byKeys ? focus == r : over;
    }

    // Layout is the first event of every frame, so the page can change before anything is drawn.
    static bool Submitted(Rect r)
    {
        if (!submit || Event.current.type != EventType.Layout || focus != r) return false;
        submit = false;
        return true;
    }

    /// <summary>An invisible button to draw your own look for. hot: the mouse or focus is on it.</summary>
    public static bool Hit(Rect r, out bool hot)
    {
        hot = Hot(r);
        bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none) || Submitted(r);
        if (clicked) Sfx.PlayLocal(Sound.Click);
        return clicked;
    }

    /// <summary>The same, but only for the mouse: for what has a key of its own, and shouldn't be in the way of the buttons.</summary>
    public static bool Click(Rect r, out bool hot)
    {
        hot = !byKeys && r.Contains(Event.current.mousePosition);
        bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
        if (clicked) Sfx.PlayLocal(Sound.Click);
        return clicked;
    }

    static Rect lifted;
    static float liftedSince;
    static int liftedFrame = -10;

    /// <summary>
    /// Slides the slab that's pointed at to the right and leaves `shadow` behind, down and to the left. Returns where to draw it.
    /// Only call it for the one that's hot.
    /// </summary>
    public static Rect Lift(Rect r, float by, Color shadow)
    {
        if (Event.current.type == EventType.Repaint)
        {
            if (lifted != r || Time.frameCount - liftedFrame > 1) liftedSince = Time.unscaledTime;
            lifted = r;
            liftedFrame = Time.frameCount;
        }
        by *= Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - liftedSince) / 0.09f);
        Slab(new Rect(r.x, r.y + by, r.width, r.height), shadow);
        return new Rect(r.x + by, r.y, r.width, r.height);
    }

    /// <summary>
    /// Drag the knob or click anywhere on it, or press left / right while it has the focus, which moves it by `keyStep`.
    /// value: 0 to 1, in whole percents. True when it changed.
    /// </summary>
    public static bool Slider(Rect r, ref float value, Color color, float keyStep = 0.1f)
    {
        const float knob = 12f;
        bool hot = Hot(r);
        int id = GUIUtility.GetControlID(FocusType.Passive);
        var e = Event.current;
        var track = new Rect(r.x + knob, r.center.y - 6f, r.width - knob * 2f, 12f);
        float now = value;
        switch (e.GetTypeForControl(id))
        {
            case EventType.MouseDown when e.button == 0 && r.Contains(e.mousePosition):
                GUIUtility.hotControl = id;
                now = (e.mousePosition.x - track.x) / track.width;
                e.Use();
                break;
            case EventType.MouseDrag when GUIUtility.hotControl == id:
                now = (e.mousePosition.x - track.x) / track.width;
                e.Use();
                break;
            case EventType.MouseUp when GUIUtility.hotControl == id:
                GUIUtility.hotControl = 0;
                e.Use();
                break;
            case EventType.Layout when nudge != 0 && focus == r:
                now += nudge * keyStep;
                nudge = 0;
                break;
            case EventType.Repaint:
                sliders.Add(r);
                hot |= GUIUtility.hotControl == id;
                Pixel.Track(track, track.x + track.width * Mathf.Clamp01(value), color, hot);
                break;
        }
        if (now == value) return false;
        now = Mathf.Clamp01(Mathf.Round(now * 100f) / 100f);
        if (Mathf.Abs(now - value) < 0.005f) return false;
        value = now;
        return true;
    }

    /// <summary>`hint` shows while the field is empty.</summary>
    public static string TextField(Rect r, string value, string hint = "", int maxLength = 100)
    {
        if (fieldStyle == null)
        {
            fieldStyle = new GUIStyle(GUI.skin.textField) { font = pixelFont, fontSize = 37, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(24, 24, 0, 0) };
            foreach (var s in new[] { fieldStyle.normal, fieldStyle.hover, fieldStyle.focused, fieldStyle.active })
            {
                s.background = null;
                s.textColor = Color.white;
            }
        }
        bool hot = Hot(r);
        Fill(r, Pixel.Ink);
        Pixel.Ring(r, 0f, Pixel.Line, Typing ? Pixel.Gold : hot ? Color.white : Pixel.Mist);
        if (value.Length == 0 && !Typing) Pixels(new Rect(r.x + 24, r.y, r.width - 48, r.height), hint, 37, Alpha(Pixel.Mist, 0.6f), TextAnchor.MiddleLeft);
        GUI.SetNextControlName(FieldName);
        value = GUI.TextField(r, value, maxLength, fieldStyle);
        if (Submitted(r) || startTyping && Event.current.type == EventType.Layout) { GUI.FocusControl(FieldName); startTyping = false; }
        if (Event.current.type == EventType.Repaint && GUI.GetNameOfFocusedControl() == FieldName) typedFrame = Time.frameCount;
        return value;
    }

    /// <summary>Rounded progress bar; `t` in 0..1.</summary>
    public static void Bar(Rect r, float t, Color fill)
    {
        Panel(r, new Color(0, 0, 0, 0.6f));
        t = Mathf.Clamp01(t);
        if (t <= 0f) return;
        var inner = new Rect(r.x + 3, r.y + 3, Mathf.Max(r.height - 6, (r.width - 6) * t), r.height - 6);
        Panel(inner, fill);
        Panel(new Rect(inner.x, inner.y, inner.width, inner.height * 0.45f), new Color(1, 1, 1, 0.18f)); // gloss
    }

    public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    public static string Colored(string text, Color c) => $"<color=#{Hex(c)}>{text}</color>";
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
    public static float Pulse(float speed = 4f) => 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed);

    public static string StripTags(string s) => System.Text.RegularExpressions.Regex.Replace(s, "<.*?>", "");
}
