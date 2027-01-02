using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Everything Until Sunrise writes and draws over the picture, printed on the film in white and black ink (see NightFilm).
/// Drawn from HudData() alone, so it's the same on both machines.
/// </summary>
public static class NightHud
{
    /// <summary>What HudData() of Until Sunrise holds, in this order. Kinds has a place for every trap that can be carried.</summary>
    public const int Monster = 0, Hearts = 1, Hurt = 2, HurtFrom = 3, Setting = 4, Crowded = 5, Sneaking = 6, LightOn = 7, Rush = 8, Beat = 9, Near = 10, Held = 11, Slowed = 12,
        Pounce = 13, Hit = 14, Sprung = 15, Outcome = 16, Carried = 17, Kinds = 18, Night = Kinds + Survivor.MaxTraps, Slash = Night + 1,
        // The loose trap ahead of the survivor: 1 + its kind, how far off, and where. And the one just picked up: 1 + its kind, and what's left of the note about it, from 1 to 0.
        Loose = Slash + 1, LooseFar = Loose + 1, LooseX = LooseFar + 1, LooseZ = LooseX + 1, Took = LooseZ + 1, TookLeft = Took + 1,
        // Degrees the yard is turned this round: the joiner's film is shot in it.
        Turn = TookLeft + 1, Size = Turn + 1;

    static readonly Color White = Color.white;
    /// <summary>Black ink. On a machine that can't run the film, plain black.</summary>
    static Color Black => NightFilm.Works ? new Color(0f, 1f, 0f) : Color.black;
    static Color Faint(float a) => new Color(1f, 1f, 1f, a);
    static Color Dark(float a) => UI.Alpha(Black, a);

    static float endedAt = -1f; // when the round was decided, by this machine's clock

    // ---------------------------------------------------------------- one player's film

    /// <summary>A whole frame: what the player on this machine sees, and how frayed the film is.</summary>
    public static void Draw(float[] d)
    {
        if (d[Outcome] == 0f) endedAt = -1f;
        else if (endedAt < 0f) endedAt = Time.unscaledTime;
        bool drawing = NightFilm.Print(true);
        for (int i = 0; i < 2; i++)
        {
            NightFilm.Set(i, MoodOf(d, i == (int)d[Monster]));
            var view = GameManager.ViewportFor(i);
            if (!view.HasValue || !drawing) continue;
            var half = new Rect(view.Value.x * UI.W, 0, view.Value.width * UI.W, UI.H);
            if (d[Outcome] != 0f) DrawEnd(d, half, i == (int)d[Monster]);
            else
            {
                if (i == (int)d[Monster]) DrawMonster(d, half); else DrawSurvivor(d, half);
                if (d[Night] > 0f) DrawNight(half, d[Night]);
                DrawCard(half, d[Night] * UntilSunrise.NightSeconds, i == (int)d[Monster]);
            }
        }
        if (drawing) NightFilm.Printed();
    }

    /// <summary>The game's name over the film before the round (UntilSunriseFilm), painted as the cards are. Between NightFilm.Print and Printed.</summary>
    public static void Title(string name, float tall, float a) => Words(name, new Vector2(UI.W / 2f, 185f), tall, true, Faint(a), jump: 0.022f);

    /// <summary>The strip before the film: three, two, one.</summary>
    public static void DrawLeader(float left)
    {
        bool drawing = NightFilm.Print(true);
        for (int i = 0; i < 2; i++)
        {
            NightFilm.Set(i, new NightFilm.Mood { Light = 1f, Leader = Mathf.Clamp01(Mathf.Ceil(left) - left) });
            var view = GameManager.ViewportFor(i);
            if (view.HasValue && drawing) Words(Mathf.Max(1, Mathf.CeilToInt(left)).ToString(), new Vector2((view.Value.x + view.Value.width / 2f) * UI.W, UI.H / 2f - 12f), 620, false, Black);
        }
        if (drawing) NightFilm.Printed();
    }

    static NightFilm.Mood MoodOf(float[] d, bool monster)
    {
        float dawn = Mathf.InverseLerp(0.6f, 1f, d[Night]), seconds = d[Night] * UntilSunrise.NightSeconds, since = endedAt < 0f ? 9f : Time.unscaledTime - endedAt;
        var m = new NightFilm.Mood
        {
            Dawn = dawn, Leader = -1f,
            Light = Mathf.Lerp(monster ? 1.35f : 1.3f, 1f, dawn * dawn),
            Splice = Mathf.Clamp01(1f - Mathf.Min(d[Outcome] == 0f ? seconds : 9f, since) * 7f), // where the leader, the film and its last shot are joined
        };
        if (monster)
        {
            m.Fear = 0.2f * d[Beat] * d[Near];
            m.Jolt = Mathf.Max(Mathf.Clamp01(d[Held] * 5f - 4f), Mathf.Clamp01(d[Hit] * 2.5f));
            m.Speed = d[Outcome] == 0f ? 0.9f * Mathf.InverseLerp(0.1f, 0.055f, d[Pounce]) : 0f;
            if (d[Outcome] == 1f) { m.Jolt = 0.35f; m.Light = 1.3f; } // burning
        }
        else
        {
            m.Fear = d[Outcome] == 2f ? 0.8f : d[Near] * (0.55f + 0.45f * d[Beat]);
            m.Jolt = Mathf.Clamp01(d[Hurt]);
            m.Speed = Mathf.Max(0.5f * d[Hurt], 0.25f * d[Rush]);
        }
        return m;
    }

    // ---------------------------------------------------------------- the survivor

    static void DrawSurvivor(float[] d, Rect half)
    {
        int hearts = (int)d[Hearts], carried = (int)d[Carried];
        var ctr = new Vector2(half.center.x, UI.H / 2f);
        float fresh = Mathf.Clamp01(d[Hurt]);
        // Blood is black on film. The middle stays clear.
        for (int i = 0; i < Mathf.Min(Survivor.MaxHearts - hearts, 2) * 4; i++)
        {
            float size = 230f + 210f * (i * 0.618f % 1f), y = UI.H * (0.12f + 0.8f * ((i * 0.377f + 0.18f) % 1f)), inset = 0.32f * size * (i * 0.755f % 1f) - size * 0.36f;
            UI.Splat(new Rect(i % 2 == 0 ? half.x + inset : half.xMax - inset - size, y - size / 2f, size, size), half, Dark(0.8f));
        }
        if (fresh > 0f) Rake(ctr, UI.H * 0.72f, Dark(Mathf.Clamp01(fresh * 1.6f)), 1f);
        UI.HurtArc(ctr, d[HurtFrom], fresh);
        UI.Circle(ctr, 3f, Faint(0.75f));

        if (d[Setting] > 0f)
        {
            Bar(new Vector2(ctr.x, ctr.y + 84f), 190f, d[Setting]);
            Note(half, ctr.y + 124f, "Setting a trap");
        }
        else if (d[Crowded] > 0f) Note(half, ctr.y + 92f, "Too close to another trap");
        else Note(half, 966f, d[Sneaking] > 0f ? "Sneaking: no tracks" : d[LightOn] > 0f ? "" : "Flashlight off");

        float k = Fitting(half);
        if (d[Sprung] > 0f) Words("It's caught! Run!", new Vector2(ctr.x, 345f), 112f * k, true, Faint(Mathf.Clamp01(d[Sprung] * 2f)), jump: 0.05f, boils: true);
        else if (d[Rush] > 0.05f) Words("RUN!", new Vector2(half.x + half.width * 0.735f, 372f), 262f * k, true, Faint(Mathf.Clamp01(d[Rush] * 5f)), 6f, 0.07f, true);

        DrawPickup(d, half, carried);
        DrawHearts(half, hearts, d[Beat] * d[Near]);
        for (int i = 0; i < Survivor.MaxTraps; i++)
        {
            var c = new Vector2(half.xMax - 298f + i * 88f, 948f);
            if (i >= carried) UI.Circle(c, 5f, Faint(0.35f));
            else Shape(Icon(d[Kinds + i]), c, i == 0 ? 90f : 66f, Faint(i == 0 ? 1f : 0.6f)); // the first is the one you'd set now
        }
        if (carried > 0) Keys(Controls.Say("Hold [Click]", "Hold [RT]"), new Vector2(half.xMax - 298f, 868f), 32, White);
        Words(carried == 0 ? "Find a trap" : Called(d[Kinds]), new Vector2(half.xMax - (carried == 0 ? 210f : 298f), 1012f), 36, false, White);
    }

    static string Called(float kind) => kind == 0f ? "Bear trap" : "Tar";
    static Texture2D Icon(float kind) => kind == 0f ? Jaws : Drop;

    /// <summary>A sign over the nearest trap in view that says what it is and how to take it, and a note once you have.</summary>
    static void DrawPickup(float[] d, Rect half, int carried)
    {
        const float close = 5f, sees = 13f;
        float x = half.center.x;
        if (d[TookLeft] > 0f && d[Setting] <= 0f && d[Crowded] <= 0f)
        {
            float a = Mathf.Clamp01(d[TookLeft] * 5f), pop = 1f + 0.25f * Mathf.Clamp01(d[TookLeft] * 10f - 9f);
            Shape(Icon(d[Took] - 1f), new Vector2(x, 655f), 96f * pop, Faint(a));
            Words(d[Took] == 1f ? "You took a bear trap" : "You took a bucket of tar", new Vector2(x, 742f), 66f * pop, true, Faint(a), jump: 0.03f);
            Keys(Controls.Say("Hold [Click] to set it", "Hold [RT] to set it"), new Vector2(x, 812f), 40, Faint(a));
            return; // one thing at a time
        }
        bool full = carried >= Survivor.MaxTraps, near = d[LooseFar] < close;
        if (d[Loose] <= 0f || d[Rush] > 0.05f || d[Setting] > 0f || d[Crowded] > 0f || full && !near || !NightFilm.Spot(1 - (int)d[Monster], new Vector3(d[LooseX], 0.85f, d[LooseZ]), out var at)) return;
        float seen = Mathf.Clamp01((sees - d[LooseFar]) * 0.7f), size = near ? 1f : Mathf.Lerp(0.95f, 0.62f, (d[LooseFar] - close) / (sees - close)), bob = 6f * Mathf.Sin(Time.unscaledTime * 3.5f) * size;
        // Always on the picture, even when it's right at your feet, and never on the clock or the hearts.
        var c = new Vector2(Mathf.Clamp(half.x + at.x * half.width, half.x + 330f, half.xMax - 330f), Mathf.Clamp(at.y * half.height, 440f, 790f));
        UI.Fang(new Rect(c.x - 17f * size, c.y + 4f + bob, 34f * size, 20f * size), Faint(seen));
        if (near) Words(full ? "You can't carry more" : "Walk over it to take it", new Vector2(c.x, c.y - 26f), 40, false, Faint(full ? 0.75f : 1f));
        float up = near ? 78f : 34f * size;
        Words(Called(d[Loose] - 1f), new Vector2(c.x, c.y - up), 58f * size, true, Faint(seen * (full ? 0.6f : 1f)), jump: 0.03f);
        Shape(Icon(d[Loose] - 1f), new Vector2(c.x, c.y - up - 74f * size), 78f * size, Faint(seen * (full ? 0.6f : 1f)));
    }

    // ---------------------------------------------------------------- the monster

    static void DrawMonster(float[] d, Rect half)
    {
        var ctr = new Vector2(half.center.x, UI.H / 2f);
        if (d[Slash] != 0f) // the claws tear across the film
        {
            float t = Mathf.Abs(d[Slash]), side = Mathf.Sign(d[Slash]);
            Rake(ctr + new Vector2(side * (0.5f - t) * 260f, 20f), UI.H * 0.5f, Faint(0.7f * Mathf.Sin(t * Mathf.PI)), t * 2.2f);
        }
        for (int k = -1; k <= 1; k++) UI.Gash(new Rect(ctr.x + k * 10f - 5.5f, ctr.y - 15f + Mathf.Abs(k) * 3f, 11f, 30f), Faint(0.9f));
        UI.HitMarker(ctr, d[Hit], 0f);

        if (d[Held] > 0f)
        {
            // The trap's teeth close on the view, and let go as it works itself free.
            float deep = 128f * Mathf.Clamp01(d[Held] * 2.5f), wide = half.width / Mathf.Round(half.width / 120f);
            for (float x = half.x; x < half.xMax - 1f; x += wide)
            {
                UI.Fang(new Rect(x, 0, wide, deep), Black);
                UI.Triangle(new Rect(x, UI.H - deep, wide, deep), Black);
            }
            Words("Snared!", new Vector2(ctr.x, ctr.y + 110f), 118, true, White, jump: 0.05f, boils: true);
            Bar(new Vector2(ctr.x, ctr.y + 196f), 230f, d[Held]);
        }
        else if (d[Slowed] > 0f)
        {
            UI.Vignette(half, Dark(0.75f * Mathf.Clamp01(d[Slowed] * 3f)));
            Words("Slowed", new Vector2(ctr.x, ctr.y + 100f), 84, true, White, jump: 0.05f);
            Bar(new Vector2(ctr.x, ctr.y + 166f), 230f, d[Slowed]);
        }

        if (d[Near] > 0f) Words("You hear a heartbeat", new Vector2(ctr.x, 306f), 66f + 5f * d[Beat], true, White, jump: 0.05f);
        else Note(half, 306f, "Follow the footprints");
        DrawHearts(half, (int)d[Hearts], d[Beat] * d[Near]);
        Words("Your prey", new Vector2(half.x + 210f, 1012f), 36, false, White);

        // Three claws that come out as the pounce comes back.
        bool blocked = d[Held] > 0f || d[Slowed] > 0f, ready = d[Pounce] >= 1f && !blocked;
        for (int i = 0; i < 3; i++) Shape(Claw, new Vector2(half.xMax - 298f + i * 88f, 948f), 90f, Faint(blocked ? 0.25f : ready ? 1f : 0.25f + 0.6f * Mathf.Clamp01(d[Pounce] * 3f - i)));
        Keys(Controls.Say("[Space]", "[A]"), new Vector2(half.xMax - 210f, 868f), 32, Faint(ready ? 1f : 0.5f));
        Words(blocked ? "Can't pounce" : ready ? "Pounce ready" : "Pounce", new Vector2(half.xMax - 210f, 1012f), 36, false, Faint(ready ? 1f : 0.7f));
    }

    // ---------------------------------------------------------------- both

    /// <summary>The moon crosses to where the sun comes up, over what's left on the clock.</summary>
    static void DrawNight(Rect half, float night)
    {
        const float wide = 205f, high = 56f, y = 180f;
        float x = half.center.x;
        Vector2 At(float t) => new Vector2(x + (t * 2f - 1f) * wide, y - Mathf.Sin(t * Mathf.PI) * high);
        for (int i = 0; i < 25; i++) UI.Circle(At(i / 24f), i / 24f <= night ? 3.8f : 2.4f, Faint(i / 24f <= night ? 0.95f : 0.65f));
        UI.Circle(At(1f), 32f, Color.black);
        Shape(Sun, At(1f), 58f, White);
        UI.Circle(At(night), 32f, Color.black);
        if (night < 0.97f) Shape(Moon, At(night), 48f, White);
        int left = Mathf.CeilToInt((1f - night) * UntilSunrise.NightSeconds);
        bool last = left <= 10;
        Words($"{left / 60}:{left % 60:00}", new Vector2(x, y + 2f), last ? 72 : 56, false, White, jump: last ? 0.04f : 0f, boils: last, track: 2f);
    }

    /// <summary>What a round opens with: who you are, printed over the first few seconds.</summary>
    static void DrawCard(Rect half, float seconds, bool monster)
    {
        const float on = 0.1f, off = 2.6f;
        if (seconds <= on || seconds > off) return;
        float a = Mathf.Clamp01((off - seconds) * 2.5f), k = Fitting(half), x = half.center.x, wide = Mathf.Min(half.width - 120f, 1500f);
        UI.Fill(half, new Color(0f, 0f, 0f, a)); // nothing else is said meanwhile
        UI.Fill(half, Dark(0.6f * a));
        var r = new Rect(x - wide / 2f, 250f, wide, 610f);
        void Frame(float inset, float thick)
        {
            var q = new Rect(r.x + inset, r.y + inset, r.width - inset * 2f, r.height - inset * 2f);
            UI.Fill(new Rect(q.x, q.y, q.width, thick), Faint(a));
            UI.Fill(new Rect(q.x, q.yMax - thick, q.width, thick), Faint(a));
            UI.Fill(new Rect(q.x, q.y, thick, q.height), Faint(a));
            UI.Fill(new Rect(q.xMax - thick, q.y, thick, q.height), Faint(a));
        }
        Frame(0f, 8f);
        Frame(20f, 3f);
        for (int i = 0; i < 4; i++) Shape(Fan, new Vector2(i % 2 == 0 ? r.x + 114f * k + 23f : r.xMax - 114f * k - 23f, i < 2 ? r.y + 114f * k + 23f : r.yMax - 114f * k - 23f), 228f * k, Faint(a), i % 2 == 0 ? 1f : -1f, i < 2 ? 1f : -1f);
        Shape(Moon, new Vector2(x, 326f), 78f, Faint(a));
        Words("Until Sunrise", new Vector2(x, 466f), 190f * k, true, Faint(a), jump: 0.03f);
        Words(monster ? "You are the monster" : "You are the survivor", new Vector2(x, 650f), 86f * k, true, Faint(a), jump: 0.03f);
        Words(monster ? "Kill the survivor before sunrise" : "Stay alive until sunrise", new Vector2(x, 758f), 46f * k, false, Faint(a), track: 2f);
    }

    static void DrawEnd(float[] d, Rect half, bool monster)
    {
        bool sunrise = d[Outcome] == 1f;
        float k = Fitting(half), x = half.center.x;
        if (!sunrise) Rake(new Vector2(x, 760f), 560f, Dark(0.95f), (Time.unscaledTime - endedAt) * 3f);
        // Above the band that says who has won.
        Words("The End", new Vector2(x, 252f), 236f * k, true, White, -2f, 0.03f);
        Words(sunrise ? monster ? "The sun is up" : "You lived until sunrise" : monster ? "The hunt is over" : "It got you", new Vector2(x, 388f), 50f * k, false, White, track: 4f);
    }

    /// <summary>The survivor's hearts. `beat` from 0 to 1.</summary>
    static void DrawHearts(Rect half, int left, float beat)
    {
        for (int i = 0; i < Survivor.MaxHearts; i++)
        {
            var c = new Vector2(half.x + 122f + i * 88f, 948f);
            if (i < left) Shape(Heart, c, 74f * (1f + 0.16f * beat + (left == 1 ? 0.1f * UI.Pulse(9) : 0f)), White);
            else Shape(Broken, c, 74f, Faint(0.7f));
        }
    }

    /// <summary>Four cuts side by side, torn downwards as `down` goes from 0 to 1.</summary>
    static void Rake(Vector2 centre, float tall, Color c, float down)
    {
        for (int k = 0; k < 4; k++)
        {
            float h = tall * (k == 1 || k == 2 ? 1f : 0.78f), x = centre.x + (k - 1.5f) * tall * 0.3f, top = centre.y - h / 2f + (k - 1.5f) * tall * 0.05f;
            UI.Gash(new Rect(x - h * 0.13f, top, h * 0.26f, h * Mathf.Clamp01(down * 1.3f - k * 0.1f)), c);
        }
    }

    static void Bar(Vector2 centre, float wide, float t)
    {
        var r = new Rect(centre.x - wide / 2f, centre.y - 11f, wide, 22f);
        UI.Fill(r, White);
        UI.Fill(new Rect(r.x + 3f, r.y + 3f, r.width - 6f, r.height - 6f), Color.black);
        UI.Fill(new Rect(r.x + 6f, r.y + 6f, (r.width - 12f) * Mathf.Clamp01(t), r.height - 12f), White);
    }

    // ---------------------------------------------------------------- letters

    /// <summary>How much smaller wide words get on a narrow screen.</summary>
    static float Fitting(Rect half) => Mathf.Min(1f, half.width / 1500f);

    static void Note(Rect half, float y, string text)
    {
        if (text != "") Words(text, new Vector2(half.center.x, y), 38, false, White);
    }

    static readonly Dictionary<int, float> widths = new Dictionary<int, float>();

    static float Wide(char c, int size, bool big)
    {
        if (c == ' ') return size * 0.28f;
        int key = c * 2048 + size * 2 + (big ? 1 : 0);
        if (!widths.TryGetValue(key, out float w)) widths[key] = w = UI.MeasureFilm(new string(c, 2), size, big) - UI.MeasureFilm(c.ToString(), size, big); // without the room around it
        return w;
    }

    /// <summary>
    /// One line, painted by hand: every letter stands a little off (`jump`, in parts of its height), and if it `boils` it was painted anew
    /// for every other frame. big: the jagged lettering, for what shouts. turn: degrees, up to the right. track: pixels between letters.
    /// </summary>
    static void Words(string text, Vector2 centre, float tall, bool big, Color c, float turn = 0f, float jump = 0f, bool boils = false, float track = 0f)
    {
        // Unity makes no letters over 500 or so: bigger ones are blown up.
        const int most = 300;
        float blow = Mathf.Max(1f, tall / most);
        int size = Mathf.RoundToInt(tall / blow);
        float wide = -track;
        foreach (char l in text) wide += Wide(l, size, big) * blow + track;
        var was = GUI.matrix;
        var line = was * Matrix4x4.TRS(centre, Quaternion.Euler(0f, 0f, -turn), new Vector3(blow, blow, 1f));
        int roll = boils && NightFilm.Flicker ? NightFilm.Frame / 2 : 0;
        float x = -wide / 2f / blow;
        for (int i = 0; i < text.Length; i++)
        {
            float w = Wide(text[i], size, big);
            if (text[i] != ' ')
            {
                // Made up, but the same every time.
                float R(int k) => Mathf.Repeat(Mathf.Sin((i * 7 + text.Length * 3 + k + roll * 13) * 12.9898f) * 4375.85f, 1f) * 2f - 1f;
                GUI.matrix = jump <= 0f ? line : line * Matrix4x4.TRS(new Vector3(x + w / 2f, R(1) * jump * size, 0f), Quaternion.Euler(0f, 0f, R(2) * jump * 70f), Vector3.one);
                UI.Film(new Rect((jump <= 0f ? x + w / 2f : 0f) - size, -size, size * 2f, size * 2f), text[i].ToString(), size, c, big);
            }
            x += w + track / blow;
        }
        GUI.matrix = was;
    }

    /// <summary>A line with keys in it, in square brackets: each is drawn as a key.</summary>
    static void Keys(string text, Vector2 centre, int tall, Color c)
    {
        const float room = 16f;
        var parts = text.Split('[', ']'); // every other one is a key
        float Long(string t) { float w = 0f; foreach (char l in t) w += Wide(l, tall, false); return w; }
        float wide = 0f;
        for (int i = 0; i < parts.Length; i++) wide += Long(parts[i]) + (i % 2 == 1 ? room * 2f : 0f);
        float x = centre.x - wide / 2f;
        for (int i = 0; i < parts.Length; i++)
        {
            float w = Long(parts[i]) + (i % 2 == 1 ? room * 2f : 0f);
            if (i % 2 == 1)
            {
                var r = new Rect(x, centre.y - tall * 0.68f, w, tall * 1.36f);
                foreach (var side in new[] { new Rect(r.x + 3f, r.y, r.width - 6f, 4f), new Rect(r.x + 3f, r.yMax - 6f, r.width - 6f, 6f), new Rect(r.x, r.y + 3f, 4f, r.height - 6f), new Rect(r.xMax - 4f, r.y + 3f, 4f, r.height - 6f) }) UI.Fill(side, c);
            }
            if (parts[i] != "") Words(parts[i], new Vector2(x + w / 2f, centre.y), tall, false, c);
            x += w;
        }
    }

    // ---------------------------------------------------------------- pictures

    static Texture2D sun, moon, jaws, drop, claw, heart, broken, fan;
    static Texture2D Sun => sun != null ? sun : sun = Cut((x, y) => (Mathf.Lerp(0.4f, 0.96f, Mathf.Abs(Mathf.Repeat(Mathf.Atan2(y, x) / (Mathf.PI * 2f) * 12f, 1f) * 2f - 1f)) - Far(x, y)) * 0.5f);
    static Texture2D Moon => moon != null ? moon : moon = Cut((x, y) => Mathf.Min(0.9f - Far(x, y), Far(x - 0.45f, y - 0.25f) - 0.74f));
    static Texture2D Drop => drop != null ? drop : drop = Cut((x, y) => y < -0.25f ? 0.62f - Far(x, y + 0.25f) : 0.62f * Mathf.Pow(Mathf.Clamp01((0.95f - y) / 1.2f), 1.25f) - Mathf.Abs(x));
    static Texture2D Jaws => jaws != null ? jaws : jaws = Cut((x, y) =>
    {
        float r = Far(x, y), tooth = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(y, x) / (Mathf.PI * 2f) * 16f, 1f) * 2f - 1f);
        float ring = 0.09f - Mathf.Abs(r - 0.72f), teeth = Mathf.Min(0.72f - r, (r - Mathf.Lerp(0.3f, 1.1f, tooth)) * 0.25f), hub = 0.17f - r, pin = Mathf.Min(0.045f - Mathf.Abs(y), 0.98f - Mathf.Abs(x));
        return Mathf.Max(Mathf.Max(ring, teeth), Mathf.Max(hub, pin));
    });
    static Texture2D Claw => claw != null ? claw : claw = Cut((x, y) =>
    {
        float t = (y + 0.95f) / 1.9f; // from its point up
        return t <= 0f || t >= 1f ? -1f : 0.16f * Mathf.Pow(t, 0.7f) * Mathf.Pow(1f - t, 0.28f) * 1.5f - Mathf.Abs(x - 0.2f + 0.42f * (1f - t) * (1f - t));
    });
    /// <summary>How far a spot is inside a heart: two half circles on a square that stands on its corner.</summary>
    static float InHeart(float x, float y)
    {
        float px = Mathf.Abs(x) * 0.62f, py = (y + 0.92f) * 0.6f;
        if (px + py > 1f) return 0.3536f - Far(px - 0.25f, py - 0.75f);
        float k = Mathf.Max(px + py, 0f) * 0.5f;
        return Mathf.Min(Far(px, py - 1f), Far(px - k, py - k)) * Mathf.Sign(py - px);
    }
    static Texture2D Heart => heart != null ? heart : heart = Cut(InHeart);
    static Texture2D Broken => broken != null ? broken : broken = Cut((x, y) =>
    {
        float deep = InHeart(x, y), zig = Mathf.Abs(Mathf.Repeat(y * 1.9f, 1f) * 2f - 1f) * 0.36f - 0.18f;
        return Mathf.Min(deep + 0.02f, Mathf.Max(0.05f - deep, 0.04f - Mathf.Abs(x - zig) * 0.7f));
    });
    /// <summary>For the top left corner of the card.</summary>
    static Texture2D Fan => fan != null ? fan : fan = Cut((x, y) =>
    {
        float px = (x + 1f) / 2f, py = (1f - y) / 2f, r = Far(px, py), a = Mathf.Atan2(py, px) / (Mathf.PI / 2f), blade = Mathf.Abs(Mathf.Repeat(a * 5f, 1f) - 0.5f);
        return Mathf.Max(Mathf.Min((0.40f - blade) * 0.3f * r, Mathf.Min(0.97f - 0.12f * blade - r, r - 0.2f)), 0.14f - r) * 2f;
    });

    static float Far(float x, float y) => Mathf.Sqrt(x * x + y * y);

    static void Shape(Texture2D t, Vector2 centre, float size, Color c, float acrossX = 1f, float acrossY = 1f)
    {
        var was = GUI.matrix;
        if (acrossX < 0f || acrossY < 0f) GUI.matrix = was * Matrix4x4.TRS(centre, Quaternion.Euler(0f, 0f, acrossX < 0f && acrossY < 0f ? 180f : acrossX < 0f ? 90f : -90f), Vector3.one) * Matrix4x4.Translate(-centre);
        UI.Image(new Rect(centre.x - size / 2f, centre.y - size / 2f, size, size), t, c);
        GUI.matrix = was;
    }

    /// <summary>A shape cut out of white. `inside`: how far a spot is within its edge, with x and y from -1 to 1 and y up.</summary>
    static Texture2D Cut(System.Func<float, float, float> inside)
    {
        const int size = 256;
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++) px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f + inside((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f) * size * 0.5f));
        t.SetPixels32(px);
        t.Apply(true, true);
        return t;
    }
}
