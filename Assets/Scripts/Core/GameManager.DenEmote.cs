using Den.Sim;
using UnityEngine;

/// <summary>
/// Crouching and emotes in the living room. Holding the key for emotes opens a wheel round their head, the way they'd walk or the
/// mouse picks one, and letting go or a click does it: the last one again if they picked none. What there is on the wheel is in Den/Sim/Emotes.cs, what it looks
/// like in Den/Sim/Stance.Emote.cs.
/// </summary>
public partial class GameManager
{
    readonly bool[] wheel = new bool[Party.Most];       // they have it open
    readonly bool[] wheelLeft = new bool[Party.Most];   // it's closed, but they still push the way they picked: that isn't walking yet
    readonly bool[] duckWas = new bool[Party.Most];     // the key for crouching was down
    readonly Emote[] emotePick = new Emote[Party.Most], lastEmote = new Emote[Party.Most];
    bool wheelClicked;                                  // ours was closed with a click, and the key or the button is still down
    Vector2 wheelAt;                                    // the middle of ours, on the screen
    Vector2 point, pointWas;                            // ours, on the screen, and where it last picked something. Through their own eyes: from the middle of the wheel
    bool pointOwn;                                      // which of the two it is
    readonly float[] lastAct = new float[Party.Most];
    bool? gesturedBefore;

    /// <summary>Somebody here has found the emotes, so the line that tells about them can go.</summary>
    bool gestured
    {
        get => gesturedBefore ??= PlayerPrefs.GetInt("denGestured", 0) != 0;
        set { if (gestured == value) return; gesturedBefore = value; PlayerPrefs.SetInt("denGestured", value ? 1 : 0); }
    }

    /// <summary>The mouse is for their wheel, and for nothing else in the room.</summary>
    bool OnWheel(int p) => wheel[p] || p == Me && wheelClicked;

    /// <summary>What our mouse picks on our wheel. None as well if it lies still: then it's up to the keys.</summary>
    Emote MouseOnWheel(bool opened, out bool click)
    {
        click = false;
        if (!Controls.LocalPointer(out var pos, clicks)) return Emote.None;
        foreach (var e in clicks) click |= e.Down;
        bool own = LooksRound;
        if (own != pointOwn) opened = true;
        pointOwn = own;
        if (!own) point = new Vector2(pos.x * Screen.height + Screen.width * 0.5f, (0.5f - pos.y) * Screen.height) / UI.Scale;
        else point = opened ? Vector2.zero : Emotes.Within(point + Controls.LocalDrift() / UI.Scale); // there's no cursor, so the wheel has one of its own
        if (opened) { pointWas = point; return Emote.None; }
        if (!click && (point - pointWas).sqrMagnitude <= 4f) return Emote.None;
        pointWas = point;
        Vector2 from = own ? point : point - wheelAt;
        return Emotes.Under(new Vector2(from.x, -from.y));
    }

    /// <summary>One frame of a guest of ours. steered: their player's keys are for them, and not for a menu. Returns where they walk.</summary>
    Vector2 Gesturing(int p, Guest g, bool steered, Vector2 stick)
    {
        bool free = steered && g.Idle, down = Controls.LocalCrouch();
        g.Ducks = free && down && (g.Ducks || !duckWas[p]); // on a gamepad the same button puts the camera back: that alone doesn't make them crouch
        duckWas[p] = down;

        bool holds = Controls.LocalEmote();
        if (p == Me && !holds && !Controls.LocalPointerHeld()) wheelClicked = false;
        if (free && holds && !(p == Me && wheelClicked))
        {
            bool opened = !wheel[p], click = false;
            if (opened) { wheel[p] = true; emotePick[p] = Emote.None; if (p == Me) clickFor = 0f; }
            Vector2 way = Controls.LocalWalk();
            var under = p == Me ? MouseOnWheel(opened, out click) : Emote.None;
            var on = way.magnitude > 0.5f ? Emotes.At(way) : under != Emote.None ? under : emotePick[p];
            if (on != emotePick[p]) Sfx.PlayLocal(Sound.Click, 0.3f, 1.3f);
            emotePick[p] = on;
            if (!click || on == Emote.None) return Vector2.zero;
            wheelClicked = true;
        }
        if (wheel[p])
        {
            wheel[p] = false;
            wheelLeft[p] = true;
            if (free)
            {
                if (emotePick[p] != Emote.None) lastEmote[p] = emotePick[p];
                else if (lastEmote[p] == Emote.None) lastEmote[p] = Emote.Wave;
                g.Show(lastEmote[p]);
                gestured = true;
            }
        }
        if (!wheelLeft[p]) return stick;
        if (stick.magnitude > Guest.Pushed) return Vector2.zero;
        wheelLeft[p] = false;
        return stick;
    }

    void HeardEmote(int p, Guest g)
    {
        float was = lastAct[p];
        lastAct[p] = g.Act;
        if (!g.Here || !InDen || g.Emote != Emote.Clap || g.Shown < 0.6f || g.Act < was) return;
        if (Emotes.Claps(g.Act) != Emotes.Claps(was)) Sfx.PlayLocal(Sound.Clack, 0.35f, 1.25f + 0.1f * (Emotes.Claps(g.Act) % 2));
    }

    static string HowToGesture(bool padded) => padded ? "Press the left stick in to sprint  ·  Hold B to crouch  ·  Hold X for emotes" : "Hold Shift to sprint  ·  Hold C to crouch  ·  Hold T for emotes";

    /// <summary>Eight names in a ring, and the one they push towards or point at lit up.</summary>
    void DrawWheel(int p, float x, float y, float h)
    {
        const float wide = Emotes.Wide, high = Emotes.High, across = Emotes.Across, upright = Emotes.Upright;
        x = Mathf.Clamp(x, across + wide / 2f + 10f, UI.W - across - wide / 2f - 10f);
        y = Mathf.Clamp(y, upright + high / 2f + 90f, h - upright - high / 2f - 120f);
        if (p == Me) wheelAt = new Vector2(x, y);
        for (int i = 1; i <= Emotes.Count; i++)
        {
            var e = (Emote)i;
            Vector2 way = Emotes.Way(e);
            var r = new Rect(x + way.x * across - wide / 2f, y - way.y * upright - high / 2f, wide, high);
            bool on = emotePick[p] == e;
            if (on) Pixel.Box(Pixel.Grow(r, 5f), Pixel.Team[p], Color.white); else Pixel.Box(r);
            UI.Pixels(r, Emotes.Name(e), 28, on ? Color.white : Pixel.Mist);
        }
        UI.Pixels(new Rect(x - 90f, y - 20f, 180f, 40f), emotePick[p] != Emote.None ? "Let go" : "Pick one", 28, Color.white);
        if (p != Me || !LooksRound || !pointOwn || point == Vector2.zero) return;
        Vector2 dot = wheelAt + point;
        UI.Fill(new Rect(dot.x - 8f, dot.y - 8f, 16f, 16f), Pixel.Ink);
        UI.Fill(new Rect(dot.x - 5f, dot.y - 5f, 10f, 10f), Color.white);
    }
}
