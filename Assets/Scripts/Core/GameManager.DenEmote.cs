using Den.Sim;
using UnityEngine;

/// <summary>
/// Crouching and emotes in the living room. Holding the key for emotes opens a wheel round their head, the way they'd walk picks one,
/// and letting go does it: the last one again if they picked none. What there is on the wheel is in Den/Sim/Emotes.cs, what it looks
/// like in Den/Sim/Stance.Emote.cs.
/// </summary>
public partial class GameManager
{
    readonly bool[] wheel = new bool[Party.Most];       // they have it open
    readonly bool[] wheelLeft = new bool[Party.Most];   // it's closed, but they still push the way they picked: that isn't walking yet
    readonly bool[] duckWas = new bool[Party.Most];     // the key for crouching was down
    readonly Emote[] emotePick = new Emote[Party.Most], lastEmote = new Emote[Party.Most];
    readonly float[] lastAct = new float[Party.Most];
    bool? gesturedBefore;

    /// <summary>Somebody here has found the emotes, so the line that tells about them can go.</summary>
    bool gestured
    {
        get => gesturedBefore ??= PlayerPrefs.GetInt("denGestured", 0) != 0;
        set { if (gestured == value) return; gesturedBefore = value; PlayerPrefs.SetInt("denGestured", value ? 1 : 0); }
    }

    /// <summary>One frame of a guest of ours. steered: their player's keys are for them, and not for a menu. Returns where they walk.</summary>
    Vector2 Gesturing(int p, Guest g, bool steered, Vector2 stick)
    {
        int who = Devices(p);
        bool free = steered && g.Idle, down = Controls.LocalCrouch(who);
        g.Ducks = free && down && (g.Ducks || !duckWas[p]); // on a gamepad the same button puts the camera back: that alone doesn't make them crouch
        duckWas[p] = down;

        if (free && Controls.LocalEmote(who))
        {
            if (!wheel[p]) { wheel[p] = true; emotePick[p] = Emote.None; if (p == Me) clickFor = 0f; }
            Vector2 way = Controls.LocalWalk(who);
            var on = way.magnitude > 0.5f ? Emotes.At(way) : emotePick[p];
            if (on != emotePick[p]) Sfx.PlayLocal(Sound.Click, 0.3f, 1.3f);
            emotePick[p] = on;
            return Vector2.zero;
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

    /// <summary>Eight names in a ring, and the one they push towards lit up.</summary>
    void DrawWheel(int p, float x, float y, float h)
    {
        const float wide = 176f, high = 48f, across = 200f, upright = 132f;
        x = Mathf.Clamp(x, across + wide / 2f + 10f, UI.W - across - wide / 2f - 10f);
        y = Mathf.Clamp(y, upright + high / 2f + 90f, h - upright - high / 2f - 120f);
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
    }
}
