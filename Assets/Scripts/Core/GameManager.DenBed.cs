using System.Collections.Generic;
using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The bedroom of whoever's room this is: what they've bought for it, where they put it, and what it does when somebody presses a button at it. The rules are in
/// Den/Sim/Furniture.cs, what it looks like in Den/DenNest.cs. The slot-car races and the pets that have to be looked after are in GameManager.DenToys.cs.
///
/// It belongs to whoever plays at this machine. In somebody else's room you see theirs, and can't move a thing.
/// </summary>
public partial class GameManager
{
    Nest theirs;        // of the room we're visiting
    BedLamps theirLamps; // and how the lamps in there are set
    byte[] nestWas;     // how we last heard of it

    Nest Bedroom => visiting && theirs != null ? theirs : profile.Nest;
    BedLamps LampsIn => visiting && theirs != null ? theirLamps : profile.Lamps;
    /// <summary>Somebody who plays here may change it.</summary>
    bool OurBedroom => !visiting;

    /// <summary>Whether the first player has it.</summary>
    static bool Owns(int piece) => piece == Furniture.Closet || profile.Record.Has(Catalogue.Of(Furniture.All[piece].Name));

    /// <summary>What's kept in the basement, a bit for each piece: what's bought and not in use. Theirs, in somebody else's house.</summary>
    ulong Kept => visiting && theirs != null ? theirStock : Storeroom.Of(profile.Nest, Owns);
    ulong theirStock, stockWas;

    /// <summary>One frame, on the screen or not: nobody walks through the piles down there.</summary>
    void StepStock()
    {
        ulong now = Kept;
        if (now == stockWas) return;
        stockWas = now;
        Floor.Stow(now);
        foreach (var g in party.Guests) if (g.Here && g.Now == Doing.Free && Floor.InCellar(g.At)) g.At = Floor.Clear(g.At);
    }

    /// <summary>Everything where it belongs, for whoever sees it and whoever walks there.</summary>
    void Furnish()
    {
        Bedroom.Open();
        ShowNest();
    }

    void ShowNest()
    {
        if (den != null) den.Nest.Build(Bedroom, held != null ? carried : null, whyNot == null, LampsIn);
    }

    // ------------------------------------------------------------------ out of the parcel

    /// <summary>Something for the bedroom has come. It goes where there's a place for it, and if there's none it waits until somebody makes one. Null if it isn't furniture.</summary>
    string MoveIn(string name)
    {
        int piece = Furniture.Find(name);
        if (piece < 0) return null;
        var of = profile;
        // There's one of everything, and one bedroom: nobody else has to send off for it.
        if (profile.Record.Bought.Add(name)) profile.SaveRecord();
        string where;
        if (Furniture.All[piece].Goes == Goes.Work)
        {
            of.Nest.Build(name);
            where = name == Furniture.Wheels ? "Now the closet goes where you want it to" : "Down with the wall! There's more bedroom now";
        }
        else if (of.Nest.Where(piece) >= 0) where = "It's in the bedroom";
        else if (of.Nest.Fit(piece, out var put) && of.Nest.Place(put)) where = "It's in the bedroom. Move it wherever you like";
        else where = "There's no room for it, so it's in the basement. Make some, then get it back";
        if (Furniture.All[piece].Trick == Trick.Pet) MyPet(Breed(piece)); // it begins to live
        of.SaveNest();
        if (visiting) return "It's in your own bedroom, at home";
        Furnish();
        return where;
    }

    // ------------------------------------------------------------------ arranging it

    const float Shove = 0.05f;
    int arranger = -1;                            // who's at it
    readonly List<int> owned = new List<int>();   // all that they could put somewhere
    int chosen;                                   // which of those they point at
    List<Put> held;                               // what they've picked up, with what stood on it, the way it was
    readonly List<Put> carried = new List<Put>(); // the same where it would go
    bool fromStore;                               // it wasn't in the room before
    Vector2 heldAt;
    int heldTurn;
    string whyNot;                                // why it can't go there
    float shoveHold, arrangeSaid = -9f;
    string arrangeSays = "";
    Vector2 arrangeMouse;
    bool arrangeByMouse;

    void OpenArrange(int p)
    {
        if (!OurBedroom) return;
        arranger = p;
        held = null; whyNot = null; arrangeByMouse = false;
        Stock();
        Show(Over.Arrange);
        Point(Mathf.Min(chosen, owned.Count - 1));
        Sfx.PlayLocal(Sound.Click, 0.5f, 0.9f);
    }

    void Stock()
    {
        owned.Clear();
        for (int i = 0; i < Furniture.All.Length; i++)
            if (Furniture.All[i].Goes != Goes.Work && Owns(i) && Bedroom.Moves(i)) owned.Add(i);
    }

    void Point(int at)
    {
        chosen = owned.Count > 0 ? (at % owned.Count + owned.Count) % owned.Count : 0;
        if (den != null) den.Nest.Chosen = owned.Count > 0 && held == null ? owned[chosen] : -1;
    }

    /// <summary>Every frame: whatever has taken them away from it, nothing stays in the air.</summary>
    void StepArrange()
    {
        if (arranger < 0 || over == Over.Arrange) return;
        if (held != null) PutBack();
        arranger = -1;
        if (den != null) den.Nest.Chosen = -1;
    }

    void CloseArrange()
    {
        Show(Over.None);
        StepArrange();
        Sfx.PlayLocal(Sound.Click, 0.5f, 0.7f);
    }

    void ArrangeSay(string what) { arrangeSays = what; arrangeSaid = Time.unscaledTime; }

    void ArrangeKeys(float dt)
    {
        var g = party.Guests[arranger];
        if (!OurBedroom || !g.Here || homeward[arranger] || g.Now != Doing.Free) { CloseArrange(); return; }
        int x = (Controls.LocalHeld(Controls.Right) ? 1 : 0) - (Controls.LocalHeld(Controls.Left) ? 1 : 0), y = (Controls.LocalHeld(Controls.Up) ? 1 : 0) - (Controls.LocalHeld(Controls.Down) ? 1 : 0);
        bool pressed = Controls.LocalPressed(Controls.Left) || Controls.LocalPressed(Controls.Right) || Controls.LocalPressed(Controls.Up) || Controls.LocalPressed(Controls.Down), step = pressed;
        if (pressed) { shoveHold = held != null ? 0.26f : 0.4f; arrangeByMouse = false; }
        else if ((x != 0 || y != 0) && (shoveHold -= dt) <= 0f) { shoveHold = held != null ? 0.035f : 0.14f; step = true; }

        if (Controls.LocalAway()) { if (held != null) PutBack(); else CloseArrange(); return; }
        if (held == null)
        {
            if (step && x != 0 && owned.Count > 0) { Point(chosen + x); Sfx.PlayLocal(Sound.Click, 0.3f, 1.3f); }
            if (Controls.LocalPressed(Controls.Action) && owned.Count > 0) PickUp(owned[chosen]);
            else if (Controls.InfoPressed()) CloseArrange();
            else if (Controls.ViewPressed() && owned.Count > 0 && Bedroom.Where(owned[chosen]) >= 0) { PickUp(owned[chosen]); Store(); }
        }
        else
        {
            if (step && (x != 0 || y != 0)) { heldAt += new Vector2(x, y) * Shove; Hover(); }
            if (Controls.LocalPressed(Controls.Action)) PutDown();
            else if (Controls.InfoPressed()) TurnIt();
            else if (Controls.ViewPressed()) Store();
        }
        if (over == Over.Arrange) ArrangeMouse();
    }

    /// <summary>Out of the room, or out of storage, and into their hands.</summary>
    void PickUp(int piece)
    {
        var nest = Bedroom;
        fromStore = nest.Where(piece) < 0;
        if (fromStore)
        {
            if (!nest.Fit(piece, out var put)) put = nest.Settle(piece, new Vector2((nest.Room.Left + Floor.BedRight) * 0.5f, nest.Room.Near + 1.2f), 0);
            held = new List<Put> { put };
        }
        else held = nest.Lift(piece);
        heldAt = held[0].At;
        heldTurn = held[0].Turn;
        chosen = Mathf.Max(0, owned.IndexOf(piece));
        den.Nest.Chosen = -1;
        Sfx.PlayLocal(Sound.Pickup, 0.45f, 0.8f);
        Hover();
    }

    /// <summary>Where it would go now, and whether it could.</summary>
    void Hover()
    {
        var nest = Bedroom;
        Vector2 half = new Vector2(0.1f, 0.1f);
        heldAt = new Vector2(Mathf.Clamp(heldAt.x, nest.Room.Left + half.x, Floor.BedRight - half.x), Mathf.Clamp(heldAt.y, nest.Room.Near + half.y, Floor.BedFar - half.y));
        var was = held[0];
        var now = nest.Settle(was.Piece, heldAt, heldTurn);
        // Something wide stops at the wall before their hand does: from there it should come back at once.
        if (now.Of.Goes != Goes.Wall && now.Of.Goes != Goes.Built) heldAt = now.At;
        if (now.Of.Goes == Goes.Built) heldAt.y = now.At.y;
        whyNot = nest.WhyNot(now);
        carried.Clear();
        carried.Add(now);
        for (int i = 1; i < held.Count; i++) carried.Add(Nest.Carried(held[i], was, now));
        ShowNest();
    }

    bool Turns => held != null && held[0].Of.Goes != Goes.Wall && held[0].Of.Goes != Goes.Built;

    void TurnIt()
    {
        if (!Turns) { ArrangeSay("That only goes one way."); Sfx.PlayLocal(Sound.Bump, 0.4f); return; }
        heldTurn = (heldTurn + 1) % 8;
        Sfx.PlayLocal(Sound.Empty, 0.4f, 1.4f);
        Hover();
    }

    void PutDown()
    {
        if (!Bedroom.Drop(held, heldAt, heldTurn)) { ArrangeSay(whyNot ?? "It doesn't fit there."); Sfx.PlayLocal(Sound.Bump, 0.5f); return; }
        Sfx.PlayLocal(Sound.Land, 0.5f, 0.75f);
        LetGo();
    }

    /// <summary>Back to where it was, wherever that was.</summary>
    void PutBack()
    {
        if (!fromStore) Bedroom.Drop(held, held[0].At, held[0].Turn);
        Sfx.PlayLocal(Sound.Land, 0.3f, 1f);
        LetGo();
    }

    /// <summary>Out of the way, and into a box in the basement. It stays theirs.</summary>
    void Store()
    {
        if (held[0].Piece == Furniture.Closet) { ArrangeSay("Where would you keep your pants?"); Sfx.PlayLocal(Sound.Bump, 0.5f); if (fromStore) LetGo(); return; }
        ArrangeSay(held.Count > 1 ? "Down to the basement, and all that was on it too." : "Down to the basement. You can always get it back.");
        Sfx.PlayLocal(Sound.Empty, 0.6f, 0.8f);
        LetGo();
    }

    void LetGo()
    {
        held = null; whyNot = null;
        profile.SaveNest();
        Furnish();
        // Nobody ends up inside of the bookcase.
        foreach (var g in party.Guests) if (g.Here && g.Now == Doing.Free && Floor.InBedroom(g.At)) g.At = Floor.Clear(g.At);
        Point(chosen);
    }

    /// <summary>The mouse: click on something to pick it up, and again to put it down.</summary>
    void ArrangeMouse()
    {
        if (!Controls.LocalPointer(out var pos, clicks)) return;
        var pixel = new Vector2(pos.x * Screen.height + Screen.width * 0.5f, (pos.y + 0.5f) * Screen.height);
        var top = new Vector2(pixel.x, Screen.height - pixel.y) / UI.Scale;
        bool moved = (pos - arrangeMouse).sqrMagnitude > 1e-5f, click = false;
        foreach (var e in clicks) click |= e.Down;
        if (moved) { arrangeMouse = pos; arrangeByMouse = true; }
        if (!arrangeByMouse && !click || top.y > ArrangeStrip.y - 6f || top.y < 96f) return; // the buttons are there, and what they own
        var ray = den.Through(pixel);
        if (held == null)
        {
            int under = den.Nest.Under(ray, i => owned.Contains(i));
            if (under < 0) return;
            if (moved || click) Point(owned.IndexOf(under));
            if (click) PickUp(under);
            return;
        }
        if ((moved || click) && Aimed(ray, out var at) && (at - heldAt).sqrMagnitude > 1e-4f)
        {
            at = new Vector2(Mathf.Round(at.x / 0.05f), Mathf.Round(at.y / 0.05f)) * 0.05f;
            if (at != heldAt) { heldAt = at; Hover(); }
        }
        if (click) PutDown();
    }

    /// <summary>What the mouse is on: a spot on the wall for what hangs there, the top of something for what stands on that, or the floor.</summary>
    bool Aimed(Ray ray, out Vector2 at)
    {
        var room = Bedroom.Room;
        var goes = held[0].Of.Goes;
        at = default;
        if (goes == Goes.Top)
        {
            int on = den.Nest.Under(ray, i => Furniture.All[i].Holds && Bedroom.Where(i) >= 0);
            if (on >= 0 && ray.direction.y < -0.01f)
            {
                Vector3 p = ray.GetPoint((ray.origin.y - Bedroom.All[Bedroom.Where(on)].Top) / -ray.direction.y);
                at = new Vector2(p.x, p.z);
                return true;
            }
        }
        float far = ray.direction.y < -0.01f ? ray.origin.y / -ray.direction.y : 99f;
        if (goes == Goes.Wall || goes == Goes.Built)
        {
            if (ray.direction.x < -1e-3f) far = Mathf.Min(far, (room.Left - ray.origin.x) / ray.direction.x);
            if (ray.direction.x > 1e-3f) far = Mathf.Min(far, (Floor.BedRight - ray.origin.x) / ray.direction.x);
            if (ray.direction.z > 1e-3f) far = Mathf.Min(far, (Floor.BedFar - ray.origin.z) / ray.direction.z);
        }
        if (far <= 0f || far > 50f) return false;
        Vector3 hit = ray.GetPoint(far);
        at = new Vector2(hit.x, hit.z);
        return true;
    }

    // ------------------------------------------------------------------ over the picture

    static Rect ArrangeStrip => new Rect(34f, 1080f - 246f, UI.W - 68f, 164f);

    void DrawArrange(float w, float h)
    {
        var nest = Bedroom;
        Pixel.Title(new Rect(34, 28, 700, 50), "MY ROOM", 45, TextAnchor.MiddleLeft);
        if (Pixel.Button(MenuButton, "DONE")) { if (held != null) PutBack(); CloseArrange(); return; }
        Pixel.Edge(MenuButton);

        // Whatever can be done with what's in their hands, for whoever has a mouse.
        bool padded = Controls.OnPad;
        string turn = padded ? "Y" : "Q", away = padded ? "B" : "Esc", store = padded ? "right stick" : "V";
        if (held != null)
        {
            var b = new Rect(w - 196f, 86f, 160f, 50f);
            if (Turns) { if (Pixel.Button(b, "TURN")) TurnIt(); Pixel.Edge(b); b.y += 60f; }
            if (held != null && held[0].Piece != Furniture.Closet) { if (Pixel.Button(b, "PUT AWAY", 30)) { Store(); return; } Pixel.Edge(b); }
        }

        var strip = ArrangeStrip;
        Pixel.Window(strip);
        const float tile = 124f, gap = 12f;
        if (owned.Count == 0) UI.Pixels(strip, "Nothing in here yet. There's furniture in the catalogue on the kitchen table!", 37, Color.white);
        int fits = Mathf.Max(1, (int)((strip.width - 40f) / (tile + gap))), first = Mathf.Clamp(chosen - fits / 2, 0, Mathf.Max(0, owned.Count - fits));
        for (int i = first; i < Mathf.Min(owned.Count, first + fits); i++)
        {
            int piece = owned[i];
            var r = new Rect(strip.x + 22f + (i - first) * (tile + gap), strip.y + 20f, tile, tile);
            bool on = i == chosen, there = nest.Where(piece) >= 0 || held != null && held[0].Piece == piece;
            UI.Fill(Pixel.Grow(r, on ? 6f : 3f), on ? held != null ? Pixel.Green : Pixel.Gold : Pixel.Ink);
            if (piece == Furniture.Closet) FurniturePhoto(r, Furniture.Find(Furniture.Wheels), 1f); else FurniturePhoto(r, piece, 1f);
            if (!there) { UI.Fill(r, new Color(0.04f, 0.04f, 0.14f, 0.55f)); UI.Pixels(new Rect(r.x, r.yMax - 32f, r.width, 28f), "BASEMENT", 25, Pixel.Mist); }
            if (held == null && UI.Hit(r, out _)) { Point(i); PickUp(piece); }
        }
        if (first > 0) Pixel.Arrow(new Vector2(strip.x + 4f, strip.center.y), 22f, 3, Pixel.Gold);
        if (first + fits < owned.Count) Pixel.Arrow(new Vector2(strip.xMax - 4f, strip.center.y), 22f, 1, Pixel.Gold);

        if (owned.Count > 0)
        {
            var piece = Furniture.All[owned[chosen]];
            bool saying = Time.unscaledTime - arrangeSaid < 2.6f;
            string line = held != null && whyNot != null ? UI.Colored(whyNot, Pixel.TeamInk[0]) : saying ? UI.Colored(arrangeSays, Pixel.Gold) : piece.Name;
            float wide = UI.MeasurePixels(UI.StripTags(line), 37) + 44f;
            var note = new Rect(w / 2f - wide / 2f, strip.y - 66f, wide, 54f);
            Pixel.Box(note);
            UI.Pixels(note, line, 37, Color.white);
        }
        string keys = owned.Count == 0 ? $"{away}: back" : held != null
            ? $"{(padded ? "Stick" : "WASD or mouse")}: move it  ·  {(Turns ? turn + ": turn it  ·  " : "")}{ActKey}: put it down  ·  {store}: down to the basement  ·  {away}: leave it where it was"
            : $"{(padded ? "Stick" : "A and D")}: which one  ·  {ActKey}{(padded ? "" : " or click")}: pick it up  ·  {store}: down to the basement  ·  {away}: done";
        Pixel.Say(new Rect(34, h - 60, w - 68, 40), keys, 34, Color.white);
    }

    static Texture2D furnitureSheet, arcadeAd;

    /// <summary>The page about the arcade cabinet, or a part of it.</summary>
    static void ArcadeAd(Rect r, Rect part, float alpha)
    {
        if (arcadeAd == null) arcadeAd = Resources.Load<Texture2D>("Den/ArcadeAd");
        if (arcadeAd == null) return;
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha * old.a);
        GUI.DrawTextureWithTexCoords(r, arcadeAd, part);
        GUI.color = old;
    }

    /// <summary>The photo of a piece out of the catalogue: Furniture.png, 340 pixels each, six in a row.</summary>
    static void FurniturePhoto(Rect r, int piece, float alpha)
    {
        if (piece >= 0 && Furniture.All[piece].Model == Furniture.Cabinet)
        {
            // There was no room for it on the sheet: it has an ad to itself, and this is the middle of that.
            ArcadeAd(r, new Rect(0.14f, 0.27f, 0.72f, 0.72f * 1064f / 1480f), alpha);
            return;
        }
        if (furnitureSheet == null) furnitureSheet = Resources.Load<Texture2D>("Den/Furniture");
        if (furnitureSheet == null) return;
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha * old.a);
        GUI.DrawTextureWithTexCoords(r, furnitureSheet, new Rect((piece % 6 * 340f + 1.5f) / 2048f, 1f - (piece / 6 * 340f + 338.5f) / 2048f, 337f / 2048f, 337f / 2048f));
        GUI.color = old;
    }

    // ------------------------------------------------------------------ on the line

    /// <summary>What the bedroom, the attic and the basement look like, for whoever visits: as long whatever is in them.</summary>
    static int NestSize => Nest.Size + BedLamps.Size + sizeof(ulong) + Trophies.Size;

    void TellNest(System.IO.BinaryWriter w)
    {
        profile.Nest.Write(w);
        profile.Lamps.Write(w);
        w.Write(Storeroom.Of(profile.Nest, Owns));
        profile.Trophies.Won = profile.Record.Online;
        profile.Trophies.Write(w);
    }

    void HearNest(System.IO.BinaryReader r)
    {
        var now = r.ReadBytes(NestSize);
        if (nestWas != null && theirs != null && System.Linq.Enumerable.SequenceEqual(now, nestWas)) return;
        nestWas = now;
        var body = new System.IO.BinaryReader(new System.IO.MemoryStream(now));
        theirs = Nest.Read(body);
        theirLamps = BedLamps.Read(body);
        theirStock = body.ReadUInt64();
        theirTrophies = Trophies.Read(body);
        if (visiting) Furnish();
    }
}
