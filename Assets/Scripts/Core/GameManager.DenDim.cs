using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The lamps in the living room and what shines in the bedroom. A left click turns one on or off, there and then, as bright as it was set. A right click opens a bar next to it that
/// says how bright that is, in steps, and another one closes it. On the gamepad that's A and LT, at whatever they stand at. The rules are in Den/Sim/Dimmer.cs and Den/Sim/BedLamps.cs.
///
/// While the bar is there, keys and mouse are for that, and through your own eyes there's a cursor.
/// </summary>
public partial class GameManager
{
    const int BedLamp = 100;  // a lamp here is a number: that of a Lamp, or this and a piece in the bedroom
    int dimming = -1;         // the one that has our bar, or -1
    int dimmed = -1;          // the one that had it until this very click
    bool dimDrags;            // the mouse has hold of the bar
    Rect dimBox, dimCells;    // where the bar is on the screen, and its steps

    static string HowToDim => Controls.OnPad ? "  ·  LT: dim" : "  ·  Right click: dim";

    static bool Shines(int piece) => piece >= 0 && Furniture.All[piece].Trick == Trick.Light;

    /// <summary>The lamp that the mouse is on, or -1.</summary>
    int LampUnder => pointed == Use.Lights ? pointedSeat : pointed == Use.None && Shines(pointedToy) ? BedLamp + pointedToy : -1;

    /// <summary>The one our guest stands at, or -1.</summary>
    int LampNear
    {
        get
        {
            var use = party.Guests[Me].Near(party, out int seat);
            if (use == Use.Lights) return seat;
            return use == Use.None && ToyNear(Me) is var toy && Shines(toy) ? BedLamp + toy : -1;
        }
    }

    /// <summary>On or off.</summary>
    void Flick(int lamp)
    {
        if (lamp >= BedLamp) { UseToy(Me, lamp - BedLamp); return; }
        dimmers[lamp].Flip(Me);
        KeepLamp(lamp);
    }

    void SetLamp(int lamp, int step)
    {
        if (lamp < BedLamp) { if (dimmers[lamp].Set(Me, step)) KeepLamp(lamp); return; }
        if (!profile.Lamps.Set(lamp - BedLamp, step)) return;
        profile.SaveNest();
        Sfx.PlayLocal(Sound.Click, 0.25f, 1f + 0.5f * profile.Lamps.Light(lamp - BedLamp));
    }

    void KeepLamp(int lamp) { if (!visiting) PlayerPrefs.SetFloat("denLamp" + (Lamp)lamp, dimmers[lamp].Level); }

    int StepOf(int lamp) => lamp < BedLamp ? Dimmer.Step(dimmers[lamp].Level) : LampsIn.Step(lamp - BedLamp);
    static int TopOf(int lamp) => lamp < BedLamp ? Dimmer.TopOf((Lamp)lamp) : BedLamps.Top(lamp - BedLamp);
    bool IsOn(int lamp) => lamp < BedLamp ? dimmers[lamp].On : LampsIn.On(lamp - BedLamp);

    static Vector3 ToyHandle(Put put) => new Vector3(put.At.x, put.Up + Mathf.Min(put.Of.High, 0.9f) * 0.6f, put.At.y);

    /// <summary>Where a lamp's switch is on UI's screen. False if it isn't in the picture.</summary>
    bool LampSpot(int lamp, out Vector2 at)
    {
        at = Vector2.zero;
        if (lamp < BedLamp)
        {
            Vector3 handle = Handle(Use.Lights, lamp);
            return den.Sees((Lamp)lamp, handle) && Spot(handle, out at);
        }
        int there = Bedroom.Where(lamp - BedLamp);
        return OurBedroom && there >= 0 && (den.AtBedroom || den.Own && Floor.InBedroom(party.Guests[Me].At)) && Spot(ToyHandle(Bedroom.All[there]), out at);
    }

    /// <summary>Where its bar goes: at the lamp, or by themselves if they stand at one that isn't in the picture.</summary>
    bool BarSpot(int lamp, out Vector2 at)
    {
        if (LampSpot(lamp, out at)) return true;
        if (lamp != LampNear) return false;
        at = DenRoom.Pane.center / UI.Scale;
        return den.Own || Spot(den.Kids[Me].Face, out at);
    }

    // ------------------------------------------------------------------ the bar

    void OpenDim(int lamp)
    {
        if (!BarSpot(lamp, out _)) return;
        dimming = lamp;
        dimDrags = false;
        dimBox = dimCells = default; // until it has been drawn
        clickFor = 0f;
        Sfx.PlayLocal(Sound.Click, 0.5f, 1.1f);
    }

    /// <summary>It stays there for as long as they're in the room with nothing else to do, and see the lamp.</summary>
    bool MayDim => shot == DenRoom.Shot.Room && over == Over.None && phase != Phase.Connecting && !homeward[Me] && party.Guests[Me].Here && !InGame(party.Guests[Me]) && !Films(Me) && BarSpot(dimming, out _);

    /// <summary>One frame of our bar. True: the keys and the mouse were for it.</summary>
    bool DimKeys()
    {
        dimmed = -1;
        if (dimming < 0 || !BarSpot(dimming, out var at)) return false;
        int lamp = dimming;
        pointed = lamp < BedLamp ? Use.Lights : Use.None; pointedSeat = lamp; pointedToy = lamp < BedLamp ? -1 : lamp - BedLamp; // it keeps its golden line

        if (Controls.DimClicked()) { dimming = -1; dimmed = lamp; Sfx.PlayLocal(Sound.Click, 0.5f, 0.9f); return false; } // on another lamp it opens that one's: see Pointing
        if (Controls.DimPressed() || Controls.LocalAway() || Controls.LocalPressed(Controls.Up) || Controls.LocalPressed(Controls.Down)) { dimming = -1; return true; }
        if (Controls.LocalPressed(Controls.Action)) { Flick(lamp); return true; }
        int by = (Controls.LocalPressed(Controls.Right) ? 1 : 0) - (Controls.LocalPressed(Controls.Left) ? 1 : 0) + Controls.LocalNotch();
        if (by != 0) SetLamp(lamp, IsOn(lamp) ? StepOf(lamp) + by : StepOf(lamp)); // from dark, first as it was

        if (!Controls.LocalPointer(out var pos, clicks)) return true;
        var mouse = new Vector2(pos.x * Screen.height + Screen.width * 0.5f, (0.5f - pos.y) * Screen.height) / UI.Scale;
        bool click = false;
        foreach (var e in clicks) click |= e.Down;
        if (click)
        {
            dimDrags = Pixel.Grow(dimCells, 9f).Contains(mouse);
            if (!dimDrags && !dimBox.Contains(mouse))
            {
                if ((mouse - at).magnitude < 34f) Flick(lamp); // on the lamp itself
                else dimming = -1;
                return true;
            }
        }
        else if (!Controls.LocalPointerHeld()) dimDrags = false;
        if (dimDrags && dimCells.width > 0f) SetLamp(lamp, Mathf.FloorToInt((mouse.x - dimCells.x) / dimCells.width * TopOf(lamp)) + 1);
        return true;
    }

    /// <summary>How bright a lamp is, in as many steps as it has. open: it's our bar, to click on.</summary>
    void DrawDim(int lamp, Vector2 at, bool open, float alpha)
    {
        bool on = IsOn(lamp);
        int step = StepOf(lamp), top = TopOf(lamp);
        string name = lamp < BedLamp ? LampNames[lamp] : Furniture.All[lamp - BedLamp].Name, how = Controls.OnPad ? "Left / right: change  ·  LT: done" : "Click a step  ·  Right click: done";
        float wide = UI.MeasurePixels(name + " 100%", 28) + 40f, high = open ? 122f : 74f;
        if (open) wide = Mathf.Max(360f, wide, UI.MeasurePixels(how, 28) + 40f);
        var box = new Rect(at.x + 34f, at.y - high / 2f, wide, high);
        if (box.xMax > UI.W - 10f) box.x = at.x - 34f - wide;
        box.x = Mathf.Clamp(box.x, 10f, Mathf.Max(10f, UI.W - 10f - wide));
        box.y = Mathf.Clamp(box.y, 10f, Mathf.Max(10f, UI.H - 10f - high));
        var cells = new Rect(box.x + 18f, box.y + 42f, wide - 36f, open ? 36f : 18f);
        if (open) { dimBox = box; dimCells = cells; }
        Pixel.Box(box, alpha);
        UI.Pixels(new Rect(box.x, box.y + 7f, box.width, 32f), name + (on ? $" {step * 100 / Dimmer.Steps}%" : " off"), 28, UI.Alpha(Color.white, alpha));
        float each = cells.width / top;
        for (int i = 0; i < top; i++)
        {
            var cell = new Rect(cells.x + i * each + 2f, cells.y, each - 4f, cells.height);
            UI.Fill(cell, UI.Alpha(Color.white, alpha));
            UI.Fill(Pixel.Grow(cell, -3f), UI.Alpha(i >= step ? Pixel.Ink : on ? Pixel.Gold : Pixel.Mist, alpha)); // off: how bright it will be
        }
        if (open) UI.Pixels(new Rect(box.x, box.y + 84f, box.width, 30f), how, 28, Pixel.Mist);
    }
}
